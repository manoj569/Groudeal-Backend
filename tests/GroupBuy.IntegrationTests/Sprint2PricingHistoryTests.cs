using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task Sprint2_pricing_history_is_immutable_paginated_and_seller_owned()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);
        var x=await owner.CommercialSetup();CommercialFixture? other=null;try
        {
            var route=$"/api/v1/seller/commercial/pricing-rules/{x.RuleId}";
            var original=await Read<CommercialPricingView>(await x.Seller.GetAsync(route));
            var updated=await Read<CommercialPricingView>(await x.Seller.PostAsJsonAsync(route+"/revisions",
                new CommercialPricingRevisionRequest(original.Version,"history-second-revision",[new(1,null,9900)],DateTimeOffset.UtcNow.AddMinutes(-1),null,true,20)));
            var history=await Read<PageResponse<CommercialPricingRevisionView>>(await x.Seller.GetAsync(route+"/revisions"));
            Assert.Equal(2,history.Total);Assert.Equal(2,history.Items.Count);
            var newest=history.Items[0];var previous=history.Items[1];
            Assert.Equal(updated.CurrentRevisionId,newest.Id);Assert.True(newest.IsCurrent);Assert.Equal(2,newest.RevisionNumber);Assert.Equal(9900,Assert.Single(newest.Slabs).UnitPriceMinor);
            Assert.Equal(original.CurrentRevisionId,previous.Id);Assert.False(previous.IsCurrent);Assert.Equal(1,previous.RevisionNumber);Assert.Equal(10000,previous.Slabs[0].UnitPriceMinor);Assert.Equal(30,previous.QuoteTtlMinutes);
            var page=await Read<PageResponse<CommercialPricingRevisionView>>(await x.Seller.GetAsync(route+"/revisions?page=2&pageSize=1"));Assert.Equal(2,page.Total);Assert.Equal(previous.Id,Assert.Single(page.Items).Id);
            var paused=await Read<CommercialPricingView>(await x.Seller.PostAsJsonAsync(route+"/state",new CommercialStateRequest(updated.Version,"pause-history-rule",false,"Synthetic history check")));Assert.False(paused.Active);
            Assert.Equal(2,(await Read<PageResponse<CommercialPricingRevisionView>>(await x.Seller.GetAsync(route+"/revisions"))).Total);
            using var guest=x.Factory.CreateClient();Assert.Equal(HttpStatusCode.Unauthorized,(await guest.GetAsync(route+"/revisions")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await x.Customer.GetAsync(route+"/revisions")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await x.Seller.GetAsync(route+"/revisions?page=0")).StatusCode);
            other=await owner.CommercialSetup();Assert.Equal(HttpStatusCode.NotFound,(await other.Seller.GetAsync(route+"/revisions")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await x.Seller.GetAsync($"/api/v1/seller/commercial/pricing-rules/{Guid.NewGuid()}/revisions")).StatusCode);
        }finally{if(other!=null)DisposeCommercial(other);DisposeCommercial(x);}
    }
}
