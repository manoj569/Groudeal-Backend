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
    private sealed record CommercialFixture(ApiFactory Factory, HttpClient Admin, HttpClient Seller, HttpClient Customer,
        Guid CustomerId, Guid SellerId, Guid VariantId, Guid LocationId, Guid DefinitionId, Guid WindowId, Guid RuleId);
    private sealed class CommercialClock : TimeProvider
    {
        internal TimeSpan Offset { get; set; }
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow + Offset;
    }
    private async Task<CommercialFixture> CommercialSetup(CommercialClock? clock=null)
    {
        var x=await Setup(100,sellerPostalCode:"900001",setupOverrides:new Dictionary<string,string?> {
            ["CommercialDemand:Enabled"]="true", ["Commerce:InstantCheckoutEnabled"]="true", ["Pilot:ServiceAreas:0:Id"]="synthetic-area",
            ["Pilot:ServiceAreas:0:Name"]="Synthetic fixture only", ["Pilot:ServiceAreas:0:PostalCodes:0"]="900001" },configureServices:clock==null?null:services=>services.AddSingleton<TimeProvider>(clock));
        await using var scope=x.Factory.Services.CreateAsyncScope(); var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var campaign=await db.Campaigns.SingleAsync(c=>c.Id==x.Campaign);
        // Setup allocated its entire initial stock to the approved Group Buy.
        // Add an explicit separate 100-unit free balance; do not bypass shared allocation.
        var inventory=await db.Inventories.SingleAsync(i=>i.ProductVariantId==campaign.ProductVariantId);
        inventory.AvailableQuantity+=100;inventory.Version++;
        var location=await db.Locations.SingleAsync(l=>l.Id==campaign.SellerLocationId);
        // Synthetic coordinates are confined to this disposable test scenario.
        location.Latitude=0;location.Longitude=0;await db.SaveChangesAsync();
        var configuration=await Read<JsonElement>(await x.Admin.GetAsync($"/api/v1/admin/commercial/configuration?sellerId={campaign.SellerId}"));
        var locationConfig=configuration.GetProperty("locations").EnumerateArray().Single(l=>l.GetProperty("id").GetGuid()==location.Id);
        await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin/commercial/sellers/{campaign.SellerId}/activation",new CommercialActivationRequest(0,"fixture-activation",true,"synthetic-review-reference","Synthetic fixture review")));
        await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin/commercial/locations/{location.Id}/verification",new CommercialVerificationRequest(0,"fixture-coordinate-review",locationConfig.GetProperty("currentLocationDigest").GetString()!,"synthetic-coordinate-reference","Synthetic coordinate review")));
        var definition=Guid.NewGuid(); var variant=await db.Variants.SingleAsync(v=>v.Id==campaign.ProductVariantId);
        var product=await db.Products.SingleAsync(p=>p.Id==variant.ProductId);
        await Read<CommercialProductView>(await x.Admin.PutAsJsonAsync($"/api/v1/admin/commercial/products/{definition}",new CommercialDefinitionRequest(0,"fixture-definition",product.CategoryId,"Synthetic wheat",UnitOfMeasure.Kilogram,1,JsonSerializer.SerializeToElement(new { grade="standard" }))));
        var now=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromMinutes(330));var window=Guid.NewGuid();var rule=Guid.NewGuid();
        await Read<CommercialWindowView>(await x.Seller.PutAsJsonAsync($"/api/v1/seller/commercial/availability/{window}",new CommercialWindowRequest(0,"fixture-window",location.Id,variant.Id,now.AddMinutes(-1),now.AddHours(2),now,now.AddHours(3),5,100,now.AddSeconds(-1),now.AddHours(2))));
        await Read<CommercialPricingView>(await x.Seller.PutAsJsonAsync($"/api/v1/seller/commercial/pricing-rules/{rule}",new CommercialPricingRequest(0,"fixture-pricing",variant.Id,location.Id,definition,new(0,"fixture-pricing-terms",[new(1,10,10000),new(10,null,8000)],now.AddMinutes(-1),now.AddHours(2),true))));
        return new(x.Factory,x.Admin,x.Seller,x.Customer,x.CustomerId,campaign.SellerId,variant.Id,location.Id,definition,window,rule);
    }
    private async Task<CommercialDemandView> CommercialPublished(CommercialFixture x, decimal quantity=2, long expectedBudgetMinor=123456)
    {
        await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var definition=await db.CommercialProducts.SingleAsync(p=>p.Id==x.DefinitionId);
        var draft=await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",new CommercialDraftRequest(definition.CategoryId,"Synthetic wheat requirement",quantity,UnitOfMeasure.Kilogram,1,Guid.NewGuid().ToString("N"),DefinitionId:x.DefinitionId,Location:new(0,0),ServiceArea:"synthetic-area",RadiusKm:1,RequiredAtUtc:DateTimeOffset.UtcNow.AddHours(1),FulfillmentPreference:OrderFulfillmentMode.SellerPickup,ExpectedBudgetMinor:expectedBudgetMinor,PrivateInstructions:"PRIVATE_FIXTURE_INSTRUCTIONS")));
        return await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync($"/api/v1/me/commercial-demands/{draft.Id}/publish",new CommercialCommand(draft.Version,Guid.NewGuid().ToString("N"))));
    }
    private static async Task ProcessCommercial(CommercialFixture x)
    { await using var scope=x.Factory.Services.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<Marketplace>().ProcessCommercialDue(default); }
    private static void DisposeCommercial(CommercialFixture x)
    { x.Customer.Dispose();x.Seller.Dispose();x.Admin.Dispose();x.Factory.Dispose(); }

    [Fact]
    public async Task Sprint2_automatic_quote_atomic_selection_replay_and_stock_binding()
    {
        var x=await CommercialSetup();try
        {
            var demand=await CommercialPublished(x,10);await ProcessCommercial(x);
            await ProcessCommercial(x);
            var comparison=await Read<CommercialComparison>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{demand.Id}/quotations"));
            Assert.True(comparison.Quotations.Items.Count==1,JsonSerializer.Serialize(comparison));
            var quote=Assert.Single(comparison.Quotations.Items);Assert.Equal(8000,quote.Price.UnitPriceGrossMinor);Assert.Equal(80000,quote.Price.TotalMinor);
            Assert.Null(quote.Price.TaxMinor);Assert.Equal(0,quote.Price.PlatformFeeMinor);Assert.True(quote.SelectionEligibility.CanSelect);
            var request=new CommercialSelectRequest(quote.DemandVersion,quote.HeaderVersion,quote.QuotationRevisionId,quote.TermsDigest,"select-same-intent");
            var url=$"/api/v1/me/commercial-demands/{demand.Id}/quotations/{quote.QuotationId}/select";
            var responses=await Task.WhenAll(x.Customer.PostAsJsonAsync(url,request),x.Customer.PostAsJsonAsync(url,request));
            var a=await Read<CommercialSelectionResult>(responses[0]);var b=await Read<CommercialSelectionResult>(responses[1]);
            Assert.Equal(a.OrderRef.Id,b.OrderRef.Id);Assert.True(a.Replayed!=b.Replayed);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Customer.PostAsJsonAsync(url,request with {TermsDigest="different"})).StatusCode);
            var order=await Read<CommercialOrderView>(await x.Customer.GetAsync($"/api/v1/me/commercial-orders/{a.OrderRef.Id}"));
            Assert.Equal(DirectOrderSource.Demand,order.Order.SourceKind);Assert.Equal(800m,order.Order.TotalAmount);Assert.Equal("SellerPickup",order.Order.FulfillmentMethod);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(1,await db.CommercialSelections.CountAsync(s=>s.DemandId==demand.Id));
            Assert.Equal(1,await db.InstantOrders.CountAsync(o=>o.CommercialDemandId==demand.Id));
            var original=await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(r=>r.Id==demand.CurrentRevisionId);
            Assert.DoesNotContain("PRIVATE_FIXTURE",original.PrivateCiphertext);
            var revision=await db.CommercialQuoteRevisions.AsNoTracking().SingleAsync(r=>r.Id==quote.QuotationRevisionId);
            Assert.DoesNotContain("PRIVATE_FIXTURE",revision.TermsJson);Assert.DoesNotContain("123456",revision.TermsJson);
            var pg=await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"UPDATE commercial_quotation_revisions SET \"TotalMinor\"=1 WHERE \"Id\"={revision.Id}"));Assert.Equal("23514",pg.SqlState);
            var mutated=await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"UPDATE instant_orders SET \"SourceKind\"=0, \"CommercialDemandId\"=NULL, \"QuotationRevisionId\"=NULL, \"AvailabilityWindowId\"=NULL WHERE \"Id\"={a.OrderRef.Id}"));Assert.Equal("23514",mutated.SqlState);
        }finally{DisposeCommercial(x);}
    }

    [Fact]
    public async Task Sprint2_manual_revision_withdrawal_privacy_and_owner_guards()
    {
        var x=await CommercialSetup();try
        {
            var d=await CommercialPublished(x);await ProcessCommercial(x);
            var manual=await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync($"/api/v1/me/commercial-demands/{d.Id}/request-quotes",new CommercialQuoteRequest(d.Version,"manual-request-intent","Manual")));
            var opportunities=await x.Seller.GetAsync("/api/v1/seller/commercial/opportunities");var raw=await opportunities.Content.ReadAsStringAsync();Assert.Equal(HttpStatusCode.OK,opportunities.StatusCode);
            Assert.DoesNotContain("PRIVATE_FIXTURE",raw);Assert.DoesNotContain("123456",raw);Assert.DoesNotContain(x.CustomerId.ToString(),raw);
            var comparison=await Read<CommercialComparison>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{d.Id}/quotations"));Assert.True(comparison.Quotations.Items.Count==1,JsonSerializer.Serialize(comparison));var automatic=Assert.Single(comparison.Quotations.Items);
            var input=new CommercialManualRequest(manual.Version,"manual-revision-intent",x.VariantId,x.LocationId,x.WindowId,2,UnitOfMeasure.Kilogram,1,90,9500,true,5,30,JsonSerializer.SerializeToElement(new{grade="standard"}),ExpectedQuotationVersion:automatic.HeaderVersion);
            var revised=await Read<CommercialQuoteView>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/opportunities/{d.Id}/quotations/{automatic.QuotationId}/revisions",input));
            Assert.Equal(CommercialQuoteSource.Manual,revised.Source);Assert.NotEqual(automatic.QuotationRevisionId,revised.QuotationRevisionId);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Customer.PostAsJsonAsync($"/api/v1/me/commercial-demands/{d.Id}/quotations/{automatic.QuotationId}/select",new CommercialSelectRequest(manual.Version,automatic.HeaderVersion,automatic.QuotationRevisionId,automatic.TermsDigest,"stale-select-intent"))).StatusCode);
            var withdrawn=await Read<CommercialQuoteView>(await x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/quotations/{revised.QuotationId}/withdraw",new CommercialCommand(revised.HeaderVersion,"withdraw-intent-key","Synthetic withdrawal")));
            Assert.False(withdrawn.SelectionEligibility.CanSelect);
            using var outsider=x.Factory.CreateClient();var other=await Register(outsider,"commercial-outsider");await Login(outsider,other);
            Assert.Equal(HttpStatusCode.NotFound,(await outsider.GetAsync($"/api/v1/me/commercial-demands/{d.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await outsider.GetAsync($"/api/v1/me/commercial-quotation-revisions/{revised.QuotationRevisionId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await x.Customer.GetAsync("/api/v1/seller/commercial/quotations")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await x.Seller.GetAsync("/api/v1/admin/commercial/configuration")).StatusCode);
        }finally{DisposeCommercial(x);}
    }
}
