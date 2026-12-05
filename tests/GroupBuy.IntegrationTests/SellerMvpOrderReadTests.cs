using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task SellerMvp_scheduled_fixed_group_uses_existing_opening_worker_and_rejects_early_purchase()
    {
        var clock=new CommercialClock();var x=await SellerMvpSetup(clock:clock);try{
            var now=clock.GetUtcNow();var group=await Read<SellerFixedGroupView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/groups",new SellerFixedGroupRequest("scheduled-group-intent",x.VariantId,x.LocationId,6,8000,now.AddHours(1),"",now.AddDays(2),now.AddMinutes(10))));
            Assert.Equal("Scheduled",group.Status);Assert.False(group.AcceptingParticipants);Assert.True(group.StartsAtUtc>now);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("early-scheduled-purchase",x.VariantId,6,CounterEvidence.SellerRecordedCash,true,group.Id))).StatusCode);
            clock.Offset=TimeSpan.FromMinutes(15);await using(var scope=x.Factory.Services.CreateAsyncScope())await scope.ServiceProvider.GetRequiredService<IPhaseOne>().Process(default);
            var groups=await Read<PageResponse<SellerFixedGroupView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/groups"));var opened=groups.Items.Single(g=>g.Id==group.Id);Assert.Equal("Open",opened.Status);Assert.True(opened.AcceptingParticipants);
            await MvpCounter(x,6,group.Id);var confirmed=await Read<SellerFixedGroupView>(await x.Customer.GetAsync($"/api/v1/seller-mvp/shops/{x.SellerId}/groups/{group.Id}"));Assert.Equal("Successful",confirmed.Status);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_common_owned_order_read_filters_sources_and_never_duplicates_linked_counter_receipts()
    {
        var x=await SellerMvpSetup();try{
            var configuration=x.Factory.Services.GetRequiredService<IConfiguration>();configuration["Commerce:InstantCheckoutEnabled"]="true";
            var offline=await MvpCounter(x,1);var group=await MvpGroup(x);var online=await Read<PaymentOrderResponse>(await x.Customer.PostAsJsonAsync("/api/v1/mvp/customer/orders",Checkout(group.Id,2)));
            online=await Read<PaymentOrderResponse>(await x.Customer.PostAsJsonAsync($"/api/v1/mvp/customer/orders/{online.Id}/sandbox?success=true",new{}));
            var guest=await MvpCounter(x,2,group.Id);await MvpCounter(x,1,group.Id,CounterEvidence.Tentative);
            var instant=await Read<InstantOrderResponse>(await x.Customer.PostAsJsonAsync("/api/v1/instant-orders",new CreateInstantOrderRequest(x.VariantId,x.LocationId,1,"common-read-instant-intent")));
            // Exercise genuine preserved non-financial history through the existing APIs.
            configuration["SellerMvp:Enabled"]="false";configuration["Pilot:Enabled"]="false";
            var now=DateTimeOffset.UtcNow;var legacy=await Read<CampaignResponse>(await x.Seller.PostAsJsonAsync("/api/v1/seller/group-buys",new CampaignRequest(x.VariantId,x.LocationId,"Legacy fixture group","Synthetic legacy flow",100,80,2,1,2,now.AddMinutes(-1),now.AddHours(1))));
            Assert.True((await x.Seller.PostAsync($"/api/v1/seller/group-buys/{legacy.Id}/submit",null)).IsSuccessStatusCode);
            await Read<CampaignResponse>(await x.Admin.PostAsJsonAsync($"/api/v1/admin/group-buys/{legacy.Id}/approve",new ReviewRequest(null)));
            await Read<ReservationResponse>(await x.Customer.PostAsJsonAsync($"/api/v1/group-buys/{legacy.Id}/reservations",new ReservationRequest(1,"common-read-legacy-intent")));
            configuration["SellerMvp:Enabled"]="true";configuration["Pilot:Enabled"]="true";
            var all=await Read<PageResponse<SellerMvpOrderView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/orders?pageSize=100"));Assert.Equal(6,all.Total);
            Assert.Single(all.Items,o=>o.CounterReceiptId==guest.Id);Assert.Single(all.Items,o=>o.Id==online.Id);Assert.Single(all.Items,o=>o.Id==offline.Id);Assert.Single(all.Items,o=>o.Id==instant.Id);
            var legacyView=Assert.Single(all.Items,o=>o.Source==SellerMvpOrderSource.LegacyReservation);Assert.Equal("NotTracked",legacyView.PaymentStatus);Assert.False(legacyView.IsGatewayVerified);
            var groupRows=await Read<PageResponse<SellerMvpOrderView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/orders?source=GroupBuy"));Assert.Equal(2,groupRows.Total);Assert.All(groupRows.Items,o=>Assert.Equal("GroupForming",o.Status));
            var counterRow=Assert.Single(groupRows.Items,o=>o.IsGuest);Assert.Equal("SellerRecordedCash",counterRow.PaymentEvidence);Assert.False(counterRow.IsGatewayVerified);
            var held=await Read<PageResponse<SellerMvpOrderView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/orders?status=PendingPayment"));Assert.Equal(instant.Id,Assert.Single(held.Items).Id);
            await Read<SellerMvpOrderView>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/orders/GroupBuy/{online.Id}"));
            using var outsider=x.Factory.CreateClient();var user=await Register(outsider,"other-order-seller");await Login(outsider,user);
            await Read<SellerShopView>(await outsider.PutAsJsonAsync("/api/v1/seller-mvp/me/shop",new SellerShopDraftRequest("other-order-shop-intent",0,"Other shop","Synthetic fixture","Other",ShopMobility.Fixed)));
            Assert.Equal(HttpStatusCode.NotFound,(await outsider.GetAsync($"/api/v1/seller-mvp/me/orders/GroupBuy/{online.Id}")).StatusCode);
        }finally{await DisposeSellerMvp(x);}
    }
}
