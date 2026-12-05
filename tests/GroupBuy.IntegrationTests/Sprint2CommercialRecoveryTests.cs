using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task Sprint2_abandoned_generation_lease_exhausts_and_only_admin_retry_resumes_matching()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            var demand=await owner.CommercialPublished(x);
            Guid jobId;
            await using(var scope=x.Factory.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var job=await db.PilotJobs.SingleAsync(j=>j.Stage=="commercial_quote_generation" && j.ItemId==demand.CurrentRevisionId);
                jobId=job.Id;job.State=PilotJobState.Running;job.CycleAttempts=10;job.Attempts=10;job.LeaseId=Guid.NewGuid();job.NextAttemptAtUtc=DateTimeOffset.UtcNow.AddMinutes(-1);await db.SaveChangesAsync();
                await scope.ServiceProvider.GetRequiredService<IPhaseOne>().Process(default);
            }
            await ProcessCommercial(x);
            await using(var scope=x.Factory.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var job=await db.PilotJobs.SingleAsync(j=>j.Id==jobId);
                Assert.Equal(PilotJobState.Exhausted,job.State);Assert.Null(job.LeaseId);Assert.False(await db.CommercialQuotes.AnyAsync(q=>q.DemandRevisionId==demand.CurrentRevisionId));
            }
            Assert.Equal(HttpStatusCode.Forbidden,(await x.Seller.PostAsync($"/api/v1/mvp/admin/jobs/{jobId}/retry?expectedRetryCount=0",null)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent,(await x.Admin.PostAsync($"/api/v1/mvp/admin/jobs/{jobId}/retry?expectedRetryCount=0",null)).StatusCode);
            await owner.OneCommercialQuote(x,demand);
            await using var check=x.Factory.Services.CreateAsyncScope();var final=check.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var done=await final.PilotJobs.SingleAsync(j=>j.Id==jobId);Assert.Equal(PilotJobState.Succeeded,done.State);Assert.Equal(1,done.RetryCount);
        }finally{DisposeCommercial(x);}
    }
    [Fact]
    public async Task Sprint2_notification_failure_rolls_back_entire_selection_and_retry_recovers_once()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            var demand=await owner.CommercialPublished(x);var quote=await owner.OneCommercialQuote(x,demand);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION sprint2_fail_notice() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='synthetic_notice_failure'; END $$;
                CREATE TRIGGER sprint2_fail_notice BEFORE INSERT ON internal_notifications FOR EACH ROW EXECUTE FUNCTION sprint2_fail_notice();
                """);
            Assert.False((await SelectCommercial(x,demand,quote,"rollback-retry-key")).IsSuccessStatusCode);
            Assert.False(await db.InstantOrders.AnyAsync(o=>o.CommercialDemandId==demand.Id));Assert.False(await db.CommercialSelections.AnyAsync(s=>s.DemandId==demand.Id));
            Assert.False(await db.CommercialReceipts.AnyAsync(r=>r.Operation=="select_quotation"));
            Assert.Equal(CommercialDemandState.Open,await db.CommercialDemands.Where(d=>d.Id==demand.Id).Select(d=>d.State).SingleAsync());
            Assert.Equal(CommercialQuoteState.Available,await db.CommercialQuotes.Where(q=>q.Id==quote.QuotationId).Select(q=>q.State).SingleAsync());
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER sprint2_fail_notice ON internal_notifications; DROP FUNCTION sprint2_fail_notice();");
            var selected=await Read<CommercialSelectionResult>(await SelectCommercial(x,demand,quote,"rollback-retry-key"));Assert.False(selected.Replayed);
            Assert.True((await Read<CommercialSelectionResult>(await SelectCommercial(x,demand,quote,"rollback-retry-key"))).Replayed);
            Assert.Equal(1,await db.Notifications.CountAsync(n=>n.EntityId==selected.OrderRef.Id && n.Type==NotificationType.CommercialSelected));
        }finally{DisposeCommercial(x);}
    }

    [Fact]
    public async Task Sprint2_generation_replay_expiry_and_manual_no_response_are_distinct_and_deduplicated()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var clock=new CommercialClock();var x=await owner.CommercialSetup(clock);try
        {
            var demand=await owner.CommercialPublished(x,0.5m);await ProcessCommercial(x);await ProcessCommercial(x);
            var manual=await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync($"/api/v1/me/commercial-demands/{demand.Id}/request-quotes",new CommercialQuoteRequest(demand.Version,"no-response-request","Manual")));
            clock.Offset=TimeSpan.FromMinutes(16);
            var comparison=await Read<CommercialComparison>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{demand.Id}/quotations"));Assert.Contains("NoSellerResponse",comparison.ReasonCodes);Assert.Equal("NoAvailableOffers",comparison.OverallOutcome);
            clock.Offset=TimeSpan.FromMinutes(61);await ProcessCommercial(x);await ProcessCommercial(x);
            var expired=await Read<CommercialDemandView>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{demand.Id}"));Assert.Equal(CommercialDemandState.Expired,expired.State);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(1,await db.Notifications.CountAsync(n=>n.EntityId==manual.CurrentRevisionId && n.Type==NotificationType.CommercialDemandExpired));
            Assert.Equal(1,await db.Notifications.CountAsync(n=>n.EntityId==manual.CurrentRevisionId && n.Type==NotificationType.CommercialNoQuotes));
            Assert.False(await db.InstantOrders.AnyAsync(o=>o.CommercialDemandId==demand.Id));
        }finally{DisposeCommercial(x);}
    }

    [Fact]
    public async Task Sprint2_additive_upgrade_preserves_legacy_direct_order_money_status_and_identity()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            Guid orderId;
            await using(var scope=x.Factory.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                await db.Variants.Where(v=>v.Id==x.VariantId).ExecuteUpdateAsync(s=>s.SetProperty(v=>v.InstantUnitPrice,123.45m));
                var order=await scope.ServiceProvider.GetRequiredService<Marketplace>().CreateInstantOrder(new(x.CustomerId,false,"synthetic-migration"),new(x.VariantId,x.LocationId,2,"legacy-migration-order"),default);
                orderId=order.Id;
            }
            // Start a second disposable database at the actual pre-commercial schema.
            // Seller MVP financial/history migrations deliberately prohibit destructive Down.
            // Copy only compatible synthetic seed columns; retain the original upgrade assertions.
            await using var legacyDatabase=await fixture.CreateScenarioAsync("20261130155328_AddInstantPickupPass");
            await CopyCompatibleMigrationSeed(isolated.Connection,legacyDatabase.Connection);
            await using var db2=new MarketplaceDb(new DbContextOptionsBuilder<MarketplaceDb>().UseNpgsql(legacyDatabase.Connection).Options);
            var before=await db2.Database.SqlQueryRaw<string>("SELECT md5(string_agg(jsonb_build_array(\"Id\",\"CustomerId\",\"SellerId\",\"Quantity\",\"UnitPriceSnapshot\",\"TotalAmount\",\"Status\",\"ExpiresAtUtc\")::text, ',' ORDER BY \"Id\")) AS \"Value\" FROM instant_orders").SingleAsync();
            await db2.GetService<IMigrator>().MigrateAsync();
            var after=await db2.Database.SqlQueryRaw<string>("SELECT md5(string_agg(jsonb_build_array(\"Id\",\"CustomerId\",\"SellerId\",\"Quantity\",\"UnitPriceSnapshot\",\"TotalAmount\",\"Status\",\"ExpiresAtUtc\")::text, ',' ORDER BY \"Id\")) AS \"Value\" FROM instant_orders").SingleAsync();
            Assert.Equal(before,after);var legacy=await db2.InstantOrders.SingleAsync(o=>o.Id==orderId);
            Assert.Equal(246.90m,legacy.TotalAmount);Assert.Equal(DirectOrderSource.InstantBuy,legacy.SourceKind);Assert.Equal(InstantOrderStatus.PendingPayment,legacy.Status);
            Assert.False(db2.Database.HasPendingModelChanges());Assert.Empty(await db2.CommercialSelections.ToArrayAsync());
        }finally{DisposeCommercial(x);}
    }
}
