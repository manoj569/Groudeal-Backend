using System.Net;
using System.Net.Http.Json;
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
    public async Task Sprint2_all_three_acquisition_models_compete_under_the_same_inventory_lock()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            await using(var setup=x.Factory.Services.CreateAsyncScope())
            {
                var store=setup.ServiceProvider.GetRequiredService<MarketplaceDb>();
                await store.Variants.Where(v=>v.Id==x.VariantId).ExecuteUpdateAsync(s=>s.SetProperty(v=>v.InstantUnitPrice,100m));
            }
            var demand=await owner.CommercialPublished(x,60);var quote=await owner.OneCommercialQuote(x,demand);
            var draft=await Read<CampaignResponse>(await x.Seller.PostAsJsonAsync("/api/v1/seller/group-buys",new CampaignRequest(x.VariantId,x.LocationId,"Synthetic competing allocation","",100,80,60,1,60,DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddHours(1))));
            var results=await Task.WhenAll(SelectCommercial(x,demand,quote),
                x.Customer.PostAsJsonAsync("/api/v1/instant-orders",new CreateInstantOrderRequest(x.VariantId,x.LocationId,60,"instant-concurrent-stock")),
                x.Seller.PostAsync($"/api/v1/seller/group-buys/{draft.Id}/submit",null));
            Assert.Single(results,r=>r.StatusCode==HttpStatusCode.OK);Assert.Equal(2,results.Count(r=>r.StatusCode==HttpStatusCode.Conflict));
            var inventory=await Read<PageResponse<InventoryResponse>>(await x.Seller.GetAsync("/api/v1/seller/inventory"));
            var stock=Assert.Single(inventory.Items);Assert.Equal(200,stock.AvailableQuantity);Assert.Equal(160,stock.CommittedQuantity);Assert.Equal(40,stock.UncommittedQuantity);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(results[0].IsSuccessStatusCode?1:0,await db.CommercialSelections.CountAsync(s=>s.DemandId==demand.Id));
        }finally{DisposeCommercial(x);}
    }
    [Fact]
    public async Task Sprint2_two_seller_choices_convert_one_order_and_competitor_rules_remain_private()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);
        var x=await owner.CommercialSetup();CommercialFixture? y=null;try
        {
            y=await owner.CommercialSetup();var now=DateTimeOffset.UtcNow;
            await Read<CommercialPricingView>(await y.Seller.PutAsJsonAsync($"/api/v1/seller/commercial/pricing-rules/{Guid.NewGuid()}",new CommercialPricingRequest(0,"second-seller-definition",y.VariantId,y.LocationId,x.DefinitionId,new(0,"second-seller-price",[new(1,null,11000)],now.AddMinutes(-1),now.AddHours(1),true))));
            Assert.Equal(HttpStatusCode.NotFound,(await y.Seller.GetAsync($"/api/v1/seller/commercial/pricing-rules/{x.RuleId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await y.Seller.PutAsJsonAsync($"/api/v1/seller/commercial/pricing-rules/{x.RuleId}",new CommercialPricingRequest(0,"foreign-rule-create",y.VariantId,y.LocationId,x.DefinitionId,new(0,"foreign-rule-terms",[new(1,null,10000)],now,null,true)))).StatusCode);
            await using(var check=x.Factory.Services.CreateAsyncScope())
            {
                var db=check.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var forged=await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"UPDATE commercial_pricing_rules SET \"SellerId\"={y.SellerId} WHERE \"Id\"={x.RuleId}"));Assert.Equal("23503",forged.SqlState);
            }
            var d=await owner.CommercialPublished(x);await ProcessCommercial(x);
            var comparison=await Read<CommercialComparison>(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{d.Id}/quotations"));Assert.Equal(2,comparison.Quotations.Items.Count);
            var choices=comparison.Quotations.Items.ToArray();
            Assert.Equal(HttpStatusCode.NotFound,(await y.Seller.GetAsync($"/api/v1/seller/commercial/quotations/{choices.Single(q=>q.Seller.Id==x.SellerId).QuotationId}")).StatusCode);
            var results=await Task.WhenAll(SelectCommercial(x,d,choices[0],"seller-choice-one"),SelectCommercial(x,d,choices[1],"seller-choice-two"));
            Assert.Single(results,r=>r.StatusCode==HttpStatusCode.OK);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
            await using var scope=x.Factory.Services.CreateAsyncScope();var verify=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(1,await verify.InstantOrders.CountAsync(o=>o.CommercialDemandId==d.Id));Assert.Equal(1,await verify.CommercialSelections.CountAsync(s=>s.DemandId==d.Id));
        }finally{if(y!=null)DisposeCommercial(y);DisposeCommercial(x);}
    }

    [Fact]
    public async Task Sprint2_withdrawal_and_selection_have_one_authoritative_lock_winner()
    {
        await using var isolated=await fixture.CreateScenarioAsync();var owner=new BackendTests(isolated);var x=await owner.CommercialSetup();try
        {
            var d=await owner.CommercialPublished(x);var q=await owner.OneCommercialQuote(x,d);
            var results=await Task.WhenAll(SelectCommercial(x,d,q),x.Seller.PostAsJsonAsync($"/api/v1/seller/commercial/quotations/{q.QuotationId}/withdraw",new CommercialCommand(q.HeaderVersion,"withdraw-race-intent")));
            Assert.Single(results,r=>r.StatusCode==HttpStatusCode.OK);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var state=await db.CommercialQuotes.Where(h=>h.Id==q.QuotationId).Select(h=>h.State).SingleAsync();
            Assert.Equal(results[0].IsSuccessStatusCode?CommercialQuoteState.ConvertedToOrder:CommercialQuoteState.Withdrawn,state);
            Assert.Equal(results[0].IsSuccessStatusCode?1:0,await db.InstantOrders.CountAsync(o=>o.CommercialDemandId==d.Id));
        }finally{DisposeCommercial(x);}
    }
}
