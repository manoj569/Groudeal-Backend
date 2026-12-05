using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    private async Task<CommercialQuoteView> OneCommercialQuote(CommercialFixture x, CommercialDemandView d)
    {
        await ProcessCommercial(x);
        var comparison=await Read<CommercialComparison>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{d.Id}/quotations"));
        Assert.True(comparison.Quotations.Items.Count==1,JsonSerializer.Serialize(comparison));
        return Assert.Single(comparison.Quotations.Items);
    }
    private static Task<HttpResponseMessage> SelectCommercial(CommercialFixture x, CommercialDemandView d, CommercialQuoteView quote, string? key=null) =>
        x.Customer.PostAsJsonAsync($"/api/v1/me/commercial-demands/{d.Id}/quotations/{quote.QuotationId}/select",
            new CommercialSelectRequest(quote.DemandVersion,quote.HeaderVersion,quote.QuotationRevisionId,quote.TermsDigest,key??Guid.NewGuid().ToString("N")));

    [Theory]
    [InlineData("stock")] [InlineData("activation")] [InlineData("coordinates")] [InlineData("capacity")]
    [InlineData("expired")] [InlineData("edit")] [InlineData("withdraw")] [InlineData("service")]
    public async Task Sprint2_changed_eligibility_never_creates_partial_conversion(string scenario)
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);
        var clock=new CommercialClock();var x=await owner.CommercialSetup(clock);try
        {
            var d=await owner.CommercialPublished(x);var quote=await owner.OneCommercialQuote(x,d);
            await using(var scope=x.Factory.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                if(scenario=="stock") await db.Inventories.Where(i=>i.ProductVariantId==x.VariantId).ExecuteUpdateAsync(s=>s.SetProperty(i=>i.AvailableQuantity,100));
                if(scenario=="activation") await db.Sellers.Where(s=>s.Id==x.SellerId).ExecuteUpdateAsync(s=>s.SetProperty(v=>v.CommercialEnabled,false));
                if(scenario=="coordinates") await db.Locations.Where(l=>l.Id==x.LocationId).ExecuteUpdateAsync(s=>s.SetProperty(l=>l.Latitude,1m));
                if(scenario=="capacity") await db.CommercialWindows.Where(w=>w.Id==x.WindowId).ExecuteUpdateAsync(s=>s.SetProperty(w=>w.CapacityQuantity,0));
                if(scenario=="service") await db.Products.Where(p=>db.Variants.Any(v=>v.Id==x.VariantId && v.ProductId==p.Id)).ExecuteUpdateAsync(s=>s.SetProperty(p=>p.ProductType,ProductType.Service));
            }
            if(scenario=="expired") clock.Offset=TimeSpan.FromMinutes(31);
            if(scenario=="edit") await Read<CommercialDemandView>(await x.Customer.PatchAsJsonAsync($"/api/v1/me/commercial-demands/{d.Id}",d.Requirements with {IdempotencyKey="edit-radius-intent",ExpectedVersion=d.Version,RadiusKm=2}));
            if(scenario=="withdraw") await Read<CommercialQuoteView>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/quotations/{quote.QuotationId}/withdraw",new CommercialCommand(quote.HeaderVersion,"withdraw-before-select")));
            Assert.Equal(HttpStatusCode.Conflict,(await SelectCommercial(x,d,quote)).StatusCode);
            await using var check=x.Factory.Services.CreateAsyncScope();var verify=check.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.False(await verify.InstantOrders.AnyAsync(o=>o.CommercialDemandId==d.Id));
            Assert.False(await verify.CommercialSelections.AnyAsync(s=>s.DemandId==d.Id));
            Assert.False(await verify.CommercialReceipts.AnyAsync(r=>r.ActorUserId==x.CustomerId && r.Operation=="select_quotation"));
        }finally{DisposeCommercial(x);}
    }

    [Theory]
    [InlineData("outside_radius","NoEligibleNearbySeller")]
    [InlineData("no_slab","NoAuthorizedPricingSlab")]
    [InlineData("closed","SellerClosed")]
    [InlineData("stale","AvailabilityStale")]
    [InlineData("deadline","FulfillmentDeadlineUnavailable")]
    [InlineData("delivery","DeliveryUnavailable")]
    public async Task Sprint2_matching_reports_real_unavailable_reason(string scenario,string reason)
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            var d=await owner.CommercialPublished(x,scenario=="no_slab"?0.5m:2);
            await using(var scope=x.Factory.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                if(scenario=="outside_radius")
                {
                    // Change the customer's private point through the real owner mutation.
                    d=await Read<CommercialDemandView>(await x.Customer.PatchAsJsonAsync($"/api/v1/me/commercial-demands/{d.Id}",d.Requirements with {Location=new(0,0.02m),ExpectedVersion=d.Version,IdempotencyKey="outside-radius-edit"}));
                }
                if(scenario=="closed") await db.CommercialWindows.Where(w=>w.Id==x.WindowId).ExecuteUpdateAsync(s=>s.SetProperty(w=>w.AcceptFromUtc,DateTimeOffset.UtcNow.AddMinutes(10)));
                if(scenario=="stale") await db.CommercialWindows.Where(w=>w.Id==x.WindowId).ExecuteUpdateAsync(s=>s.SetProperty(w=>w.AttestedAtUtc,DateTimeOffset.UtcNow.AddDays(-2)));
                if(scenario=="deadline") await db.CommercialWindows.Where(w=>w.Id==x.WindowId).ExecuteUpdateAsync(s=>s.SetProperty(w=>w.PreparationMinutes,120));
                if(scenario=="delivery") d=await Read<CommercialDemandView>(await x.Customer.PatchAsJsonAsync($"/api/v1/me/commercial-demands/{d.Id}",d.Requirements with {FulfillmentPreference=OrderFulfillmentMode.FounderDelivery,ExpectedVersion=d.Version,IdempotencyKey="delivery-only-edit"}));
            }
            await ProcessCommercial(x);
            var comparison=await Read<CommercialComparison>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{d.Id}/quotations"));
            Assert.Empty(comparison.Quotations.Items);Assert.Contains(reason,comparison.ReasonCodes);Assert.True(comparison.Complete);
        }finally{DisposeCommercial(x);}
    }

    [Fact]
    public async Task Sprint2_direct_and_group_stock_compete_once_and_distinct_selection_keys_cannot_oversell()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            await using(var initial=x.Factory.Services.CreateAsyncScope())
            {
                var initialDb=initial.ServiceProvider.GetRequiredService<MarketplaceDb>();
                await initialDb.Variants.Where(v=>v.Id==x.VariantId).ExecuteUpdateAsync(s=>s.SetProperty(v=>v.InstantUnitPrice,100m));
            }
            await Read<InstantOrderResponse>(await x.Customer.PostAsJsonAsync("/api/v1/instant-orders",new CreateInstantOrderRequest(x.VariantId,x.LocationId,30,"instant-shared-stock")));
            var d=await owner.CommercialPublished(x,60);var quote=await owner.OneCommercialQuote(x,d);
            var second=await owner.CommercialPublished(x,60);var secondQuote=await owner.OneCommercialQuote(x,second);
            var results=await Task.WhenAll(SelectCommercial(x,d,quote),SelectCommercial(x,second,secondQuote));
            Assert.Single(results,r=>r.StatusCode==HttpStatusCode.OK);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
            var winner=await Read<CommercialSelectionResult>(results.Single(r=>r.StatusCode==HttpStatusCode.OK));
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(60,await db.InstantOrders.Where(o=>o.SourceKind==DirectOrderSource.Demand).SumAsync(o=>o.Quantity));
            var inventory=await Read<PageResponse<InventoryResponse>>(await x.Seller.GetAsync("/api/v1/seller/inventory"));
            var stock=inventory.Items.Single(i=>i.VariantId==x.VariantId);Assert.Equal(190,stock.CommittedQuantity);Assert.Equal(10,stock.UncommittedQuantity);
            var cancelled=await Read<InstantOrderResponse>(await x.Customer.PostAsync($"/api/v1/me/instant-orders/{winner.OrderRef.Id}/cancel",null));Assert.Equal(InstantOrderStatus.Cancelled,cancelled.Status);
            await Read<InstantOrderResponse>(await x.Customer.PostAsync($"/api/v1/me/instant-orders/{winner.OrderRef.Id}/cancel",null));
            var after=await Read<PageResponse<InventoryResponse>>(await x.Seller.GetAsync("/api/v1/seller/inventory"));Assert.Equal(70,after.Items.Single(i=>i.VariantId==x.VariantId).UncommittedQuantity);
        }finally{DisposeCommercial(x);}
    }
}
