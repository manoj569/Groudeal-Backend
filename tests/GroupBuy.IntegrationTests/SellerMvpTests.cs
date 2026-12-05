using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    private sealed record SellerMvpFixture(ApiFactory Factory,HttpClient Admin,HttpClient Seller,HttpClient Customer,Guid SellerId,Guid VariantId,Guid LocationId,DatabaseFixture Database);
    private async Task<SellerMvpFixture> SellerMvpSetup(decimal free=30,CommercialClock? clock=null,SellerTradeType tradeType=SellerTradeType.Retailer)
    {
        var database=await fixture.CreateScenarioAsync();
        var x=await new BackendTests(database).Setup(2,tier:true,configureServices:clock==null?null:services=>services.AddSingleton<TimeProvider>(clock));await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var campaign=await db.Campaigns.SingleAsync(c=>c.Id==x.Campaign);var variant=await db.Variants.SingleAsync(v=>v.Id==campaign.ProductVariantId);variant.InstantUnitPrice=100;
        var stock=await db.Inventories.SingleAsync(i=>i.ProductVariantId==variant.Id);stock.AvailableQuantity+=free;stock.Version++;await db.SaveChangesAsync();
        x.Factory.Services.GetRequiredService<IConfiguration>()["SellerMvp:Enabled"]="true";
        var shop=await Read<SellerShopView>(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/me/shop",new SellerShopDraftRequest("fixture-shop-draft",0,"Test Shop","Synthetic seller fixture","Grocery",ShopMobility.Fixed,TradeType:tradeType)));
        shop=await Read<SellerShopView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/shop/submit",new SellerShopSubmitRequest("fixture-shop-submit",shop.Version,"fixture-terms-v1",JsonSerializer.SerializeToElement(new{identity="synthetic-reviewed-reference",fssai="synthetic-reference"}))));
        shop=await Read<SellerShopView>(await x.Admin.PostAsJsonAsync($"/api/v1/seller-mvp/admin/shops/{shop.SellerId}/review",new SellerShopReviewRequest("fixture-shop-review",shop.Version,ShopPublication.Approved,"synthetic-review","Synthetic applicable verification reviewed")));
        await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",new SellerActivationRequest("fixture-trial-activation",SellerActivationSource.Trial)));
        var now=DateTimeOffset.UtcNow;await Read<SellerShopView>(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/open",new SellerShopOpenRequest("fixture-shop-open",shop.Version,true,now.AddMinutes(-1),now.AddHours(20))));
        await Read<SellerVariantPolicyView>(await x.Seller.PutAsJsonAsync($"/api/v1/seller-mvp/me/variants/{variant.Id}/policy",new SellerVariantPolicyRequest("fixture-publish-policy",0,SellerProductPublication.Published,1,1,5000)));
        return new(x.Factory,x.Admin,x.Seller,x.Customer,campaign.SellerId,variant.Id,campaign.SellerLocationId,database);
    }
    private static async Task DisposeSellerMvp(SellerMvpFixture x){x.Customer.Dispose();x.Seller.Dispose();x.Admin.Dispose();await x.Factory.DisposeAsync();await x.Database.DisposeAsync();}
    private async Task<SellerFixedGroupView> MvpGroup(SellerMvpFixture x,decimal minimum=6)
        =>await Read<SellerFixedGroupView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/groups",new SellerFixedGroupRequest(Guid.NewGuid().ToString("N"),x.VariantId,x.LocationId,minimum,8000,DateTimeOffset.UtcNow.AddHours(1),"",DateTimeOffset.UtcNow.AddDays(2))));
    private async Task<SellerCounterReceiptView> MvpCounter(SellerMvpFixture x,decimal quantity,Guid? group=null,CounterEvidence evidence=CounterEvidence.SellerRecordedCash,string? key=null)
        =>await Read<SellerCounterReceiptView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest(key??Guid.NewGuid().ToString("N"),x.VariantId,quantity,evidence,evidence!=CounterEvidence.Tentative,group,OfflineUnitPriceMinor:group==null?10000:null)));

    [Theory]
    [InlineData(1,5)] [InlineData(4,5)] [InlineData(0,6)] [InlineData(0,10)]
    public async Task SellerMvp_fixed_group_threshold_is_not_a_cap(decimal first,decimal second)
    {
        var x=await SellerMvpSetup();try{
            var group=await MvpGroup(x);if(first>0)await MvpCounter(x,first,group.Id);var receipt=await MvpCounter(x,second,group.Id);
            var groups=await Read<PageResponse<SellerFixedGroupView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/groups"));var actual=groups.Items.Single(g=>g.Id==group.Id);
            Assert.Equal("Successful",actual.Status);Assert.Equal(first+second,actual.CommittedQuantity);Assert.Equal(0,actual.QuantityStillRequired);Assert.False(actual.AcceptingParticipants);Assert.False(receipt.IsGatewayVerified);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest(Guid.NewGuid().ToString("N"),x.VariantId,1,CounterEvidence.SellerRecordedCash,true,group.Id))).StatusCode);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(first+second,(await db.Campaigns.SingleAsync(c=>c.Id==group.Id)).CommittedQuantity);Assert.Equal(first>0?2:1,await db.OrderFulfillments.CountAsync(f=>db.PaymentOrders.Any(o=>o.Id==f.PaymentOrderId && o.CampaignId==group.Id)));
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_tentative_does_not_hold_and_replays_do_not_duplicate_stock_debits()
    {
        var x=await SellerMvpSetup();try{
            var group=await MvpGroup(x);await MvpCounter(x,10,group.Id,CounterEvidence.Tentative);
            var one=await MvpCounter(x,3,key:"one-offline-sale-intent");var replay=await MvpCounter(x,3,key:"one-offline-sale-intent");Assert.Equal(one.Id,replay.Id);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(0,(await db.Campaigns.SingleAsync(c=>c.Id==group.Id)).ReservedQuantity);
            Assert.Equal(29,(await db.Inventories.SingleAsync(i=>i.ProductVariantId==x.VariantId)).AvailableQuantity);
            Assert.Equal(1,await db.InventoryMovements.CountAsync(m=>m.ReferenceId==one.Id && m.Kind=="OfflineSale"));
            Assert.Equal(0,await db.PaymentOrders.CountAsync(o=>o.CampaignId==group.Id));
            var balances=await Read<JsonElement>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/stock-balances"));Assert.Equal(27,balances.GetProperty("availableStock").GetDecimal());Assert.Equal(3,balances.GetProperty("fulfilledQuantity").GetDecimal());
            var pg=await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"UPDATE inventory_movements SET \"Kind\"='forged' WHERE \"ReferenceId\"={one.Id}"));Assert.Equal("23514",pg.SqlState);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_counter_race_cannot_oversell_shared_stock()
    {
        var x=await SellerMvpSetup(5);try{
            var requests=Enumerable.Range(0,2).Select(_=>x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest(Guid.NewGuid().ToString("N"),x.VariantId,4,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000)));
            var responses=await Task.WhenAll(requests);Assert.Single(responses,r=>r.IsSuccessStatusCode);Assert.Single(responses,r=>r.StatusCode==HttpStatusCode.Conflict);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();Assert.Equal(3,(await db.Inventories.SingleAsync(i=>i.ProductVariantId==x.VariantId)).AvailableQuantity);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_private_cost_guest_bearer_and_owner_boundaries()
    {
        var x=await SellerMvpSetup();try{
            var receipt=await MvpCounter(x,1);using var guest=x.Factory.CreateClient();
            Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync($"/api/v1/seller-mvp/guest-receipts/{receipt.Id}")).StatusCode);
            guest.DefaultRequestHeaders.Add("X-Receipt-Token",receipt.GuestReceiptToken);var safe=await Read<SellerCounterReceiptView>(await guest.GetAsync($"/api/v1/seller-mvp/guest-receipts/{receipt.Id}"));Assert.Null(safe.GuestReceiptToken);
            Assert.Equal(HttpStatusCode.NotFound,(await x.Customer.GetAsync($"/api/v1/seller-mvp/me/counter-purchases/{receipt.Id}")).StatusCode);
            var raw=await guest.GetStringAsync($"/api/v1/seller-mvp/shops/{x.SellerId}");Assert.DoesNotContain("private",raw,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("5000",raw);
            Assert.Equal(HttpStatusCode.Forbidden,(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/admin/configuration",new SellerActivationSettingsRequest("forbidden-settings",0,100,5,5,"not authorized"))).StatusCode);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_activation_default_duration_trial_reuse_and_disabled_advanced_flags()
    {
        var x=await SellerMvpSetup();try{
            var history=await Read<PageResponse<SellerActivationView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/activations"));var trial=Assert.Single(history.Items);Assert.Equal(1440,trial.DurationMinutes);Assert.Equal(TimeSpan.FromHours(24),trial.EndsAtUtc-trial.StartsAtUtc);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",new SellerActivationRequest("overlapping-trial",SellerActivationSource.Trial))).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",new{})).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await x.Customer.PostAsJsonAsync("/API/V1/ME/COMMERCIAL-DEMANDS",new{})).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await x.Customer.GetAsync("/api/v1/commercial/products")).StatusCode);
            var shop=await Read<SellerShopView>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/shop"));await Read<SellerShopView>(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/open",new SellerShopOpenRequest("close-shop-intent",shop.Version,false,null,null)));
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("closed-shop-sale",x.VariantId,1,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000))).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await x.Seller.GetAsync("/api/v1/seller-mvp/me/activations")).StatusCode);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_two_plus_two_plus_two_and_mixed_online_counter_orders()
    {
        var x=await SellerMvpSetup();try{
            var group=await MvpGroup(x);await MvpCounter(x,2,group.Id);await MvpCounter(x,2,group.Id);await MvpCounter(x,2,group.Id);
            var mixed=await MvpGroup(x);var detail=await Read<GroupDealDetail>(await x.Customer.GetAsync($"/api/v1/group-buys/{mixed.Id}/deal"));Assert.True(detail.CanJoin);
            var online=await Read<PaymentOrderResponse>(await x.Customer.PostAsJsonAsync("/api/v1/mvp/customer/orders",Checkout(mixed.Id,3)));
            online=await Read<PaymentOrderResponse>(await x.Customer.PostAsJsonAsync($"/api/v1/mvp/customer/orders/{online.Id}/sandbox?success=true",new{}));Assert.NotNull(online.ReservationId);
            await MvpCounter(x,2,mixed.Id);await MvpCounter(x,1,mixed.Id);
            var groups=await Read<PageResponse<SellerFixedGroupView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/groups"));var result=groups.Items.Single(g=>g.Id==mixed.Id);
            Assert.Equal("Successful",result.Status);Assert.Equal(6,result.CommittedQuantity);Assert.Equal(1,result.OnlineParticipants);Assert.Equal(2,result.CounterParticipants);
            online=await Read<PaymentOrderResponse>(await x.Customer.GetAsync($"/api/v1/mvp/customer/orders/{online.Id}"));Assert.Equal(24000,online.FinalAmountMinor);Assert.NotNull(online.FulfillmentId);
        }finally{await DisposeSellerMvp(x);}
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task SellerMvp_guest_pickup_reuses_secure_one_time_pass_after_activation_expires(bool disableMode)
    {
        var clock=new CommercialClock();var x=await SellerMvpSetup(clock:clock,tradeType:SellerTradeType.Wholesaler);try{
            var group=await MvpGroup(x);var receipt=await MvpCounter(x,6,group.Id);Guid fulfillment;
            await using(var scope=x.Factory.Services.CreateAsyncScope())fulfillment=await scope.ServiceProvider.GetRequiredService<MarketplaceDb>().OrderFulfillments.Where(f=>f.PaymentOrderId==receipt.PaymentOrderId).Select(f=>f.Id).SingleAsync();
            foreach(var state in new[]{FulfillmentState.Preparing,FulfillmentState.ReadyForCollection})await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/status",new FulfillmentAction(state,null)));
            clock.Offset=TimeSpan.FromHours(25);using var guest=x.Factory.CreateClient();
            if(disableMode)x.Factory.Services.GetRequiredService<IConfiguration>()["SellerMvp:Enabled"]="false";
            var pass=await Read<FulfillmentPass>(await guest.PostAsJsonAsync($"/api/v1/seller-mvp/guest-receipts/{receipt.Id}/pickup-pass",new SecretRequest(receipt.GuestReceiptToken!)));
            Assert.Equal(64,pass.OpaqueToken.Length);Assert.Equal(6,pass.BackupCode.Length);
            await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/handover",new SecretRequest(pass.BackupCode)));
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/handover",new SecretRequest(pass.OpaqueToken))).StatusCode);
            Assert.Equal(disableMode?HttpStatusCode.ServiceUnavailable:HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("expired-activation-sale",x.VariantId,1,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000))).StatusCode);
            await using var verify=x.Factory.Services.CreateAsyncScope();var db=verify.ServiceProvider.GetRequiredService<MarketplaceDb>();Assert.Equal(26,(await db.Inventories.SingleAsync(i=>i.ProductVariantId==x.VariantId)).AvailableQuantity);Assert.Equal(1,await db.InventoryMovements.CountAsync(m=>m.ReferenceId==receipt.PaymentOrderId && m.Kind=="GroupFulfillment"));
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_failed_counter_group_releases_stock_and_requires_actual_manual_return()
    {
        var clock=new CommercialClock();var x=await SellerMvpSetup(clock:clock);try{
            var group=await MvpGroup(x);var receipt=await MvpCounter(x,2,group.Id);clock.Offset=TimeSpan.FromHours(2);
            await using(var scope=x.Factory.Services.CreateAsyncScope())await scope.ServiceProvider.GetRequiredService<IPhaseOne>().Process(default);
            Guid refundId;await using(var scope=x.Factory.Services.CreateAsyncScope()){
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var refund=await db.PaymentRefunds.SingleAsync(r=>r.PaymentOrderId==receipt.PaymentOrderId);refundId=refund.Id;Assert.Equal(RefundState.ManualRequired,refund.State);Assert.Equal(16000,refund.AmountMinor);Assert.Equal(0,(await db.Campaigns.SingleAsync(c=>c.Id==group.Id)).CommittedQuantity);
            }
            Assert.Equal(HttpStatusCode.BadRequest,(await x.Seller.PostAsJsonAsync($"/api/v1/seller-mvp/me/refunds/{refundId}/record-return",new SellerManualRefundRequest("refund-no-attestation",false,"synthetic-cash-return"))).StatusCode);
            await Read<JsonElement>(await x.Seller.PostAsJsonAsync($"/api/v1/seller-mvp/me/refunds/{refundId}/record-return",new SellerManualRefundRequest("refund-return-intent",true,"synthetic-cash-return")));
            await Read<JsonElement>(await x.Seller.PostAsJsonAsync($"/api/v1/seller-mvp/me/refunds/{refundId}/record-return",new SellerManualRefundRequest("refund-return-intent",true,"synthetic-cash-return")));
            await using var check=x.Factory.Services.CreateAsyncScope();var order=await check.ServiceProvider.GetRequiredService<MarketplaceDb>().PaymentOrders.SingleAsync(o=>o.Id==receipt.PaymentOrderId);Assert.Equal(PaymentState.Refunded,order.State);Assert.Equal(16000,order.RefundedMinor);
        }finally{await DisposeSellerMvp(x);}
    }
}
