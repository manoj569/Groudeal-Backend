using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task Sprint2_missing_slab_supports_explicit_manual_fallback_without_inventing_a_price()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            var d=await owner.CommercialPublished(x,0.5m);await ProcessCommercial(x);
            var empty=await Read<CommercialComparison>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{d.Id}/quotations"));Assert.Empty(empty.Quotations.Items);Assert.Contains("NoAuthorizedPricingSlab",empty.ReasonCodes);
            var request=await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync($"/api/v1/me/commercial-demands/{d.Id}/request-quotes",new CommercialQuoteRequest(d.Version,"manual-fallback-request","Manual")));
            var input=new CommercialManualRequest(request.Version,"manual-fallback-quote",x.VariantId,x.LocationId,x.WindowId,0.5m,UnitOfMeasure.Kilogram,1,90,10000,true,5,30,JsonSerializer.SerializeToElement(new {grade="standard"}));
            var quote=await Read<CommercialQuoteView>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/opportunities/{d.Id}/quotations",input));
            Assert.Equal(CommercialQuoteSource.Manual,quote.Source);Assert.Equal(5000,quote.Price.TotalMinor);
            await ProcessCommercial(x);var replay=await Read<CommercialQuoteView>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/opportunities/{d.Id}/quotations",input));Assert.Equal(quote.QuotationRevisionId,replay.QuotationRevisionId);
            var selected=await Read<CommercialSelectionResult>(await SelectCommercial(x,request,quote));Assert.Equal(5000,selected.AcceptedSnapshot.Price.TotalMinor);
        }finally{DisposeCommercial(x);}
    }
    [Fact]
    public async Task Sprint2_unconfigured_service_area_fails_closed_without_inventing_coverage()
    {
        await using var isolated=await fixture.CreateScenarioAsync();
        using var f=new ApiFactory(isolated.Connection,overrides:new() { ["CommercialDemand:Enabled"]="true" });
        using var client=f.CreateClient();var customer=await Register(client,"unconfigured-commercial");await Login(client,customer);
        var capabilities=await Read<JsonElement>(await client.GetAsync("/api/v1/commercial/capabilities"));
        Assert.False(capabilities.GetProperty("pickupAvailable").GetBoolean());Assert.False(capabilities.GetProperty("deliveryAvailable").GetBoolean());
        var draft=await Read<CommercialDemandView>(await client.PostAsJsonAsync("/api/v1/me/commercial-demands",new CommercialDraftRequest(CategorySeed.All[1].Id,"Synthetic requirement",1,UnitOfMeasure.Kilogram,1,"unconfigured-draft",Location:new(0,0),ServiceArea:"not-configured",RadiusKm:1,RequiredAtUtc:DateTimeOffset.UtcNow.AddHours(1),FulfillmentPreference:OrderFulfillmentMode.SellerPickup)));
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.PostAsJsonAsync($"/api/v1/me/commercial-demands/{draft.Id}/publish",new CommercialCommand(draft.Version,"unconfigured-publish"))).StatusCode);
        await using var scope=f.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        Assert.False(await db.InstantOrders.AnyAsync());Assert.False(await db.CommercialSelections.AnyAsync());
    }
    [Fact]
    public async Task Sprint2_contract_replays_drafts_validates_slabs_and_keeps_price_authorization_firm()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            var demand=await owner.CommercialPublished(x,2,1);var quote=await owner.OneCommercialQuote(x,demand);
            Assert.True(quote.AboveExpectedBudget);Assert.True(quote.SelectionEligibility.CanSelect);
            var sellerView=await Read<CommercialQuoteView>(await x.Seller.GetAsync($"/api/v1/seller/commercial/quotations/{quote.QuotationId}"));Assert.Null(sellerView.AboveExpectedBudget);
            var draftInput=demand.Requirements with { IdempotencyKey="draft-repeat-intent",ExpectedVersion=null };
            var a=await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",draftInput));
            var replay=await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",draftInput);
            Assert.Equal("true",Assert.Single(replay.Headers.GetValues("Idempotency-Replayed")));
            var b=await Read<CommercialDemandView>(replay);Assert.Equal(a.Id,b.Id);Assert.True(b.Replayed);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",draftInput with {Quantity=3})).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",draftInput with {IdempotencyKey="invalid-zero-quantity",Quantity=0})).StatusCode);
            var rule=await Read<CommercialPricingView>(await x.Seller.GetAsync($"/api/v1/seller/commercial/pricing-rules/{x.RuleId}"));
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/pricing-rules/{x.RuleId}/revisions",new CommercialPricingRevisionRequest(rule.Version,"overlapping-prices",[new(1,10,10000),new(9,null,9000)],DateTimeOffset.UtcNow.AddMinutes(-1),null,true))).StatusCode);
            await Read<CommercialPricingView>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/pricing-rules/{x.RuleId}/revisions",new CommercialPricingRevisionRequest(rule.Version,"new-price-revision",[new(1,null,15000)],DateTimeOffset.UtcNow.AddMinutes(-1),null,true)));
            var selected=await Read<CommercialSelectionResult>(await SelectCommercial(x,demand,quote));Assert.Equal(quote.Price.TotalMinor,selected.AcceptedSnapshot.Price.TotalMinor);
            Assert.Null(selected.AcceptedSnapshot.Price.PaymentChargeMinor);
            var legacy=await Read<PageResponse<InstantOrderResponse>>(await x.Customer.GetAsync("/api/v1/me/instant-orders"));Assert.DoesNotContain(legacy.Items,o=>o.Id==selected.OrderRef.Id);
            var own=await Read<PageResponse<CommercialOrderView>>(await x.Customer.GetAsync("/api/v1/me/commercial-orders"));Assert.Contains(own.Items,o=>o.OrderRef.Id==selected.OrderRef.Id);
            var admin=await x.Admin.GetAsync("/api/v1/admin/commercial/monitoring");Assert.Equal(HttpStatusCode.OK,admin.StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await x.Admin.GetAsync("/api/v1/admin/commercial/demands")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await x.Admin.GetAsync($"/api/v1/admin/commercial/demands/{demand.Id}/activity")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await x.Admin.GetAsync("/api/v1/admin/commercial/unfulfilled-reasons")).StatusCode);
            using var stranger=x.Factory.CreateClient();Assert.Equal(HttpStatusCode.Unauthorized,(await stranger.GetAsync("/api/v1/me/commercial-demands")).StatusCode);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var sellerUser=await db.Sellers.Where(s=>s.Id==x.SellerId).Select(s=>s.OwnerUserId).SingleAsync();
            var badJson="[{\"minimumInclusive\":1,\"maximumExclusive\":10,\"unitPriceMinor\":100},{\"minimumInclusive\":5,\"maximumExclusive\":null,\"unitPriceMinor\":90}]";
            var error=await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO commercial_pricing_revisions (\"Id\",\"RuleId\",\"Number\",\"SlabsJson\",\"EffectiveFromUtc\",\"QuoteTtlMinutes\",\"PricesIncludeApplicableTaxes\",\"AuthorizedByUserId\",\"CreatedAtUtc\") VALUES ({Guid.NewGuid()},{x.RuleId},3,{badJson}::jsonb,now(),30,true,{sellerUser},now())"));Assert.Equal("23514",error.SqlState);
        }finally{DisposeCommercial(x);}
    }
}
