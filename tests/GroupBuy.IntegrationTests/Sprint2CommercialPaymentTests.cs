using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Theory]
    [InlineData("success")] [InlineData("expired")] [InlineData("cancelled")]
    [InlineData("deactivated")] [InlineData("failed")] [InlineData("definition")] [InlineData("race")]
    public async Task Sprint2_verified_payment_uses_existing_monotonic_capture_and_secure_pickup(string scenario)
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);
        var clock=new CommercialClock();var x=await owner.CommercialSetup(clock);try
        {
            var demand=await owner.CommercialPublished(x);var quote=await owner.OneCommercialQuote(x,demand);
            var selected=await Read<CommercialSelectionResult>(await SelectCommercial(x,demand,quote));var id=selected.OrderRef.Id;
            var options=Options.Create(new PhonePeOptions {Enabled=true,Environment="UAT",ClientId="SYNTHETIC-TEST-CLIENT",ClientSecret="SYNTHETIC-TEST-SECRET",ClientVersion=1});
            var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["PhonePe:MerchantAccountId"]="SYNTHETIC-TEST-MERCHANT" }).Build();
            var merchant="GD-I-"+id.ToString("N");var provider="TEST-"+Guid.NewGuid().ToString("N");
            await using(var scope=x.Factory.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                db.PhonePePaymentLinks.Add(new() {InstantOrderId=id,Environment="UAT",MerchantAccountId="SYNTHETIC-TEST-MERCHANT",MerchantOrderId=merchant,ProviderOrderId=provider,ExpectedAmountMinor=quote.Price.TotalMinor,Currency="INR",CreatedAtUtc=clock.GetUtcNow(),ProviderOrderCreatedAtUtc=clock.GetUtcNow()});
                await db.SaveChangesAsync();
                if(scenario=="deactivated") await db.Sellers.Where(s=>s.Id==x.SellerId).ExecuteUpdateAsync(s=>s.SetProperty(v=>v.CommercialEnabled,false));
                if(scenario=="definition") await db.CommercialProducts.Where(p=>p.Id==x.DefinitionId).ExecuteUpdateAsync(s=>s.SetProperty(p=>p.IsActive,false));
            }
            if(scenario=="expired") clock.Offset=TimeSpan.FromMinutes(11);
            if(scenario=="cancelled") await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync($"/api/v1/me/commercial-demands/{demand.Id}/cancel",new CommercialCommand(selected.DemandVersion,"cancel-before-payment")));
            PhonePeWebhookVerificationResult verification;
            await using(var scope=x.Factory.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var inbox=new PhonePeWebhookInboxService(db,clock);
                var enqueued=await inbox.EnqueueAsync(new PhonePeWebhookPayload { Event=scenario=="failed"?PhonePeWebhookEvents.OrderFailed:PhonePeWebhookEvents.OrderCompleted,
                    Payload=new PhonePeWebhookEventData {MerchantOrderId=merchant,OrderId=provider,Amount=quote.Price.TotalMinor,State=scenario=="failed"?"FAILED":"COMPLETED"} });
                var lease=await new PhonePeWebhookLeaseService(db,clock).AcquireAsync();Assert.NotNull(lease);Assert.Equal(enqueued.InboxId,lease.InboxId);
                verification=new(lease.InboxId,lease.LeaseToken,false,merchant,provider,quote.Price.TotalMinor,scenario=="failed"?PhonePeVerificationState.Failed:PhonePeVerificationState.Completed,scenario=="failed"?"FAILED":"COMPLETED");
            }
            async Task<bool> Capture()
            {
                await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                return await scope.ServiceProvider.GetRequiredService<Marketplace>().ReconcilePhonePeInstantPaymentAsync(verification,
                    new PhonePeReconciliationTransaction(db,clock,options),new PhonePePaymentLinkService(db,clock,config,options));
            }
            HttpResponseMessage? raceCancellation=null;
            if(scenario=="race")
            {
                var capture=Capture();var cancellation=x.Customer.PostAsync($"/api/v1/me/instant-orders/{id}/cancel",null);
                await Task.WhenAll(capture,cancellation);Assert.True(await capture);raceCancellation=await cancellation;
                Assert.Contains(raceCancellation.StatusCode,new[]{HttpStatusCode.OK,HttpStatusCode.Conflict});
            }
            else Assert.True(await Capture());
            Assert.False(await Capture());
            var current=await Read<CommercialOrderView>(await x.Customer.GetAsync($"/api/v1/me/commercial-orders/{id}"));
            var expected=scenario=="success" || scenario=="race" && raceCancellation!.StatusCode==HttpStatusCode.Conflict ? InstantOrderStatus.Paid : scenario=="failed"?InstantOrderStatus.Cancelled:InstantOrderStatus.RefundPending;
            Assert.Equal(expected,current.Order.Status);
            if(expected==InstantOrderStatus.Paid)
            {
                Assert.Equal(HttpStatusCode.Conflict,(await x.Customer.PostAsync($"/api/v1/me/instant-orders/{id}/cancel",null)).StatusCode);
                await Read<CommercialOrderView>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/orders/{id}/prepare",new CommercialPrepareRequest("prepare-paid-order")));
                await Read<InstantOrderResponse>(await x.Seller.PostAsync($"/api/v1/seller/instant-orders/{id}/ready",null));
                var pass=await Read<FulfillmentPass>(await x.Customer.PostAsync($"/api/v1/me/instant-orders/{id}/pickup-pass",null));Assert.Equal(6,pass.BackupCode.Length);Assert.Equal(64,pass.OpaqueToken.Length);
                Assert.Equal(HttpStatusCode.Forbidden,(await x.Customer.PostAsJsonAsync($"/api/v1/seller/instant-orders/{id}/redeem",new SecretRequest(pass.BackupCode))).StatusCode);
                var complete=await Read<InstantOrderResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/instant-orders/{id}/redeem",new SecretRequest(pass.BackupCode)));Assert.Equal(InstantOrderStatus.Completed,complete.Status);
                Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync($"/api/v1/seller/instant-orders/{id}/redeem",new SecretRequest(pass.OpaqueToken))).StatusCode);
                await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var row=await db.InstantOrders.SingleAsync(o=>o.Id==id);Assert.Null(row.PickupCodeHash);Assert.Null(row.PickupTokenHash);
                Assert.Equal(198,await db.Inventories.Where(i=>i.ProductVariantId==x.VariantId).Select(i=>i.AvailableQuantity).SingleAsync());
                Assert.Equal(1,await db.Notifications.CountAsync(n=>n.EntityId==id && n.Type==NotificationType.CommercialSellerPaid));
            }
            else Assert.Equal(HttpStatusCode.Conflict,(await x.Customer.PostAsync($"/api/v1/me/instant-orders/{id}/pickup-pass",null)).StatusCode);
        }finally{DisposeCommercial(x);}
    }
}
