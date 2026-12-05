using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task SellerMvp_mobile_draft_contact_location_and_review_require_no_prior_seller_role_or_payment()
    {
        var x=await SellerMvpSetup();try{
            using var client=x.Factory.CreateClient();var user=await Register(client,"mobile-shop");await Login(client,user);
            var shop=await Read<SellerShopView>(await client.PutAsJsonAsync("/api/v1/seller-mvp/me/shop",new SellerShopDraftRequest("mobile-draft-intent",0,"Mobile fixture shop","Synthetic fixture","Mobile retailer",ShopMobility.Mobile,SellerType:SellerType.Other)));
            Assert.False(shop.CanReceiveNewPurchases);Assert.Equal(ShopPublication.Draft,shop.RegistrationStatus);
            Assert.Equal(HttpStatusCode.Forbidden,(await client.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",new SellerActivationRequest("unverified-trial-intent",SellerActivationSource.Trial))).StatusCode);
            shop=await Read<SellerShopView>(await client.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/contact",new SellerShopContactRequest("mobile-contact-intent",shop.Version,"+919876543210")));
            var contact=await Read<SellerShopContactView>(await client.GetAsync("/api/v1/seller-mvp/me/shop/contact"));Assert.Equal("+919876543210",contact.ContactPhone);
            Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync("/api/v1/seller/profile",SellerRequest("Legacy edit must not replace current-stop commitments"))).StatusCode);
            var actualFixtureLocation=SellerRequest("Synthetic fixture").Location;
            shop=await Read<SellerShopView>(await client.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/location",new SellerShopLocationRequest("mobile-location-intent",shop.Version,actualFixtureLocation,false,"Initial synthetic fixture location")));
            shop=await Read<SellerShopView>(await client.PostAsJsonAsync("/api/v1/seller-mvp/me/shop/submit",new SellerShopSubmitRequest("mobile-submit-intent",shop.Version,"synthetic-terms",JsonSerializer.SerializeToElement(new{identity="synthetic-review-reference"}))));
            await Read<JsonElement>(await x.Admin.GetAsync($"/api/v1/seller-mvp/admin/shops/{shop.SellerId}/verification"));
            shop=await Read<SellerShopView>(await x.Admin.PostAsJsonAsync($"/api/v1/seller-mvp/admin/shops/{shop.SellerId}/review",new SellerShopReviewRequest("mobile-review-intent",shop.Version,ShopPublication.Approved,"synthetic-review-reference","Synthetic manual verification reviewed")));
            Assert.Equal(ShopMobility.Mobile,shop.Mobility);Assert.False(shop.CanReceiveNewPurchases);
            var activation=await Read<SellerActivationView>(await client.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",new SellerActivationRequest("mobile-trial-intent",SellerActivationSource.Trial)));Assert.Equal(0,activation.AmountMinor);Assert.True(activation.CurrentlyActive);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_publication_stock_versions_upi_dedup_and_cross_seller_isolation()
    {
        var x=await SellerMvpSetup();try{
            var policy=await Read<SellerVariantPolicyView>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/policy"));
            var paused=new SellerVariantPolicyRequest("pause-variant-intent",policy.Version,SellerProductPublication.Paused,1,1,5000);
            policy=await Read<SellerVariantPolicyView>(await x.Seller.PutAsJsonAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/policy",paused));
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("paused-sale-intent",x.VariantId,1,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000))).StatusCode);
            policy=await Read<SellerVariantPolicyView>(await x.Seller.PutAsJsonAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/policy",paused with{IdempotencyKey="republish-variant-intent",ExpectedVersion=policy.Version,Publication=SellerProductPublication.Published}));
            var request=new SellerCounterRequest("upi-collection-intent",x.VariantId,1,CounterEvidence.SellerRecordedUpi,true,PaymentReference:"SYNTHETIC-UPI-REFERENCE",OfflineUnitPriceMinor:10000);
            var receipt=await Read<SellerCounterReceiptView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",request));Assert.False(receipt.IsGatewayVerified);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",request with{IdempotencyKey="duplicate-upi-intent"})).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",request with{IdempotencyKey="forged-gateway-intent",Evidence=CounterEvidence.GatewayVerified})).StatusCode);
            foreach(var quantity in new[]{-1m,0m,1000001m,.0001m})Assert.Equal(HttpStatusCode.BadRequest,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",request with{IdempotencyKey=Guid.NewGuid().ToString("N"),Quantity=quantity})).StatusCode);
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var version=await db.Inventories.Where(i=>i.ProductVariantId==x.VariantId).Select(i=>i.Version).SingleAsync();
            var stock=await Read<InventoryResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/stock-movements",new SellerStockChangeRequest("restock-variant-intent",version,"Restock",5,"Synthetic replenishment")));
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/stock-movements",new SellerStockChangeRequest("stale-stock-intent",version,"Damage",1,"Synthetic stale attempt"))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await x.Seller.PostAsJsonAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/stock-movements",new SellerStockChangeRequest("negative-stock-intent",stock.Version,"Adjustment",-1,"Synthetic negative attempt"))).StatusCode);
            var branch=new SellerLocation{SellerId=x.SellerId,AddressLine1="Second synthetic fixture branch",Area="Fixture",City="Fixture",State="Fixture",PostalCode="900001",IsActive=true,IsPickupEnabled=true};db.Locations.Add(branch);await db.SaveChangesAsync();
            var branchSale=new SellerCounterRequest("ambiguous-location-intent",x.VariantId,1,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",branchSale)).StatusCode);
            var atBranch=await Read<SellerCounterReceiptView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",branchSale with{IdempotencyKey="explicit-location-intent",LocationId=branch.Id}));Assert.Equal(branch.Id,atBranch.Pickup.Id);
            using var other=x.Factory.CreateClient();var user=await Register(other,"other-seller");await Login(other,user);await Read<SellerShopView>(await other.PutAsJsonAsync("/api/v1/seller-mvp/me/shop",new SellerShopDraftRequest("other-draft-intent",0,"Other fixture","Synthetic","Other",ShopMobility.Fixed)));
            Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/policy")).StatusCode);Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync($"/api/v1/seller-mvp/me/counter-purchases/{receipt.Id}")).StatusCode);
            await Read<SellerVariantPolicyView>(await x.Seller.PutAsJsonAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/policy",paused with{IdempotencyKey="archive-variant-intent",ExpectedVersion=policy.Version,Publication=SellerProductPublication.Archived}));
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_offline_sale_and_online_hold_compete_for_one_balance_and_cancel_releases_hold()
    {
        var x=await SellerMvpSetup(5);try{
            var group=await MvpGroup(x,3);
            var results=await Task.WhenAll(x.Customer.PostAsJsonAsync("/api/v1/mvp/customer/orders",Checkout(group.Id,4)),x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("racing-offline-intent",x.VariantId,4,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000)));
            Assert.Single(results,r=>r.IsSuccessStatusCode);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
            if(results[0].IsSuccessStatusCode){var order=await Read<PaymentOrderResponse>(results[0]);Assert.Null(order.ReservationId);
                Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("reserved-stock-sale",x.VariantId,2,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000))).StatusCode);
                Assert.True((await x.Customer.PostAsync($"/api/v1/mvp/customer/orders/{order.Id}/cancel",null)).IsSuccessStatusCode);await MvpCounter(x,4);
            }
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();Assert.Equal(3,(await db.Inventories.SingleAsync(i=>i.ProductVariantId==x.VariantId)).AvailableQuantity);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_advanced_commercial_features_reenable_in_isolation_and_preserve_disabled_history()
    {
        var x=await SellerMvpSetup();try{
            x.Factory.Services.GetRequiredService<IConfiguration>()["CommercialDemand:Enabled"]="true";
            await Read<JsonElement>(await x.Admin.PutAsJsonAsync("/api/v1/seller-mvp/admin/features/CommercialQuotes",new SellerFeatureRequest("reenable-commercial-intent",0,true,"Synthetic isolated future-feature verification")));
            Assert.Equal(HttpStatusCode.OK,(await x.Customer.GetAsync("/api/v1/commercial/products")).StatusCode);
            var request=new CommercialDraftRequest(CategorySeed.All[1].Id,"Synthetic future demand",2,UnitOfMeasure.Kilogram,1,"reenabled-demand-intent",Location:new(0,0),ServiceArea:"synthetic-area",RadiusKm:1,RequiredAtUtc:DateTimeOffset.UtcNow.AddHours(1),FulfillmentPreference:OrderFulfillmentMode.SellerPickup);
            var demand=await Read<CommercialDemandView>(await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",request));
            await Read<JsonElement>(await x.Admin.PutAsJsonAsync("/api/v1/seller-mvp/admin/features/CommercialQuotes",new SellerFeatureRequest("disable-commercial-intent",1,false,"Restore synthetic Seller MVP scope")));
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await x.Customer.PostAsJsonAsync("/api/v1/me/commercial-demands",request with{IdempotencyKey="blocked-new-demand-intent"})).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await x.Customer.GetAsync($"/api/v1/me/commercial-demands/{demand.Id}")).StatusCode);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_daily_summary_does_not_double_count_walkin_and_support_is_private()
    {
        var x=await SellerMvpSetup();try{
            var offline=await MvpCounter(x,2);var group=await MvpGroup(x);await MvpCounter(x,6,group.Id);
            var summary=await Read<JsonElement>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/summary"));Assert.Equal(68000,summary.GetProperty("grossProductSalesMinor").GetInt64());Assert.Equal(68000,summary.GetProperty("receivedPaymentsMinor").GetInt64());Assert.Equal(1,summary.GetProperty("offlineSales").GetInt32());Assert.Equal(1,summary.GetProperty("walkInCollections").GetInt32());
            var quantity=Assert.Single(summary.GetProperty("quantities").EnumerateArray());Assert.Equal(6,quantity.GetProperty("confirmedQuantity").GetDecimal());Assert.Equal(2,quantity.GetProperty("fulfilledQuantity").GetDecimal());
            var issue=await Read<JsonElement>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/support-issues",new SellerIssueRequest("private-support-intent","Inventory","PRIVATE_SYNTHETIC_ISSUE",offline.Id)));var id=issue.GetProperty("id").GetGuid();
            var mine=await x.Seller.GetStringAsync("/api/v1/seller-mvp/me/support-issues");Assert.Contains("PRIVATE_SYNTHETIC_ISSUE",mine);
            Assert.DoesNotContain("PRIVATE_SYNTHETIC_ISSUE",await x.Customer.GetStringAsync($"/api/v1/seller-mvp/shops/{x.SellerId}"));
            await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/seller-mvp/admin/support-issues/{id}/review",new SellerIssueStateRequest("review-support-intent","Open","Closed","Synthetic issue reviewed and closed")));
            Assert.Equal(HttpStatusCode.Conflict,(await x.Admin.PostAsJsonAsync($"/api/v1/seller-mvp/admin/support-issues/{id}/review",new SellerIssueStateRequest("stale-support-intent","Open","Reviewed","Synthetic stale review"))).StatusCode);
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_permanent_shop_qr_and_old_group_link_survive_activation_expiry()
    {
        var clock=new CommercialClock();var x=await SellerMvpSetup(clock:clock);try{
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await x.Seller.GetAsync("/api/v1/seller-mvp/me/shop/qr.png")).StatusCode);
            x.Factory.Services.GetRequiredService<IConfiguration>()["SellerMvp:PublicFrontendOrigin"]="https://shop.example.invalid";
            var group=await MvpGroup(x);var before=await x.Seller.GetByteArrayAsync("/api/v1/seller-mvp/me/shop/qr.png");Assert.Equal(new byte[]{137,80,78,71,13,10,26,10},before.Take(8));
            var share=await Read<JsonElement>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/share?groupId={group.Id}"));Assert.Equal("https://shop.example.invalid/store/"+x.SellerId.ToString("D"),share.GetProperty("qrPayload").GetString());Assert.Contains(group.Id.ToString("D"),share.GetProperty("shareUrl").GetString());
            clock.Offset=TimeSpan.FromHours(25);var after=await x.Seller.GetByteArrayAsync("/api/v1/seller-mvp/me/shop/qr.png");Assert.Equal(before,after);
            var status=await Read<SellerFixedGroupView>(await x.Customer.GetAsync($"/api/v1/seller-mvp/shops/{x.SellerId}/groups/{group.Id}"));Assert.False(status.AcceptingParticipants);Assert.Equal("ExpiredAwaitingFinalization",status.Status);
            var publicShop=await Read<JsonElement>(await x.Customer.GetAsync($"/api/v1/seller-mvp/shops/{x.SellerId}"));Assert.False(publicShop.GetProperty("shop").GetProperty("canReceiveNewPurchases").GetBoolean());Assert.Empty(publicShop.GetProperty("products").EnumerateArray());
            var path=Environment.GetEnvironmentVariable("GROUPBUY_TEST_LIFECYCLE_LOG");if(path!=null){await File.WriteAllBytesAsync(Path.Combine(Path.GetDirectoryName(path)!,"synthetic-shop-qr-"+x.SellerId.ToString("N")+".png"),before);}
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_admin_policy_snapshots_and_authorized_zero_fee_reactivation_restore_discovery()
    {
        var clock=new CommercialClock();var x=await SellerMvpSetup(clock:clock);try{
            clock.Offset=TimeSpan.FromHours(25);
            var unavailable=await Read<JsonElement>(await x.Customer.GetAsync($"/api/v1/seller-mvp/shops/{x.SellerId}"));Assert.Empty(unavailable.GetProperty("products").EnumerateArray());
            await Read<JsonElement>(await x.Admin.PutAsJsonAsync("/api/v1/seller-mvp/admin/configuration",new SellerActivationSettingsRequest("configure-fee-intent",0,10000,60,30,"Synthetic MFA-reviewed activation policy")));
            var paid=await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",new SellerActivationRequest("snapshot-paid-intent",SellerActivationSource.Paid)));Assert.Equal(60,paid.DurationMinutes);Assert.Equal(10000,paid.AmountMinor);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Admin.PostAsJsonAsync($"/api/v1/seller-mvp/admin/shops/{x.SellerId}/activations",new SellerActivationGrantRequest("overlap-promotion-intent",SellerActivationSource.Promotion,60,"synthetic-review","Synthetic pending payment conflict"))).StatusCode);
            await Read<JsonElement>(await x.Admin.PutAsJsonAsync("/api/v1/seller-mvp/admin/configuration",new SellerActivationSettingsRequest("configure-free-intent",1,0,120,30,"Synthetic authorized zero-fee promotion policy")));
            var unchanged=await Read<SellerActivationView>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/activations/{paid.Id}"));Assert.Equal(paid.AmountMinor,unchanged.AmountMinor);Assert.Equal(paid.DurationMinutes,unchanged.DurationMinutes);
            clock.Offset+=TimeSpan.FromMinutes(11);var expired=await Read<SellerActivationView>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/activations/{paid.Id}"));Assert.Equal("PaymentExpired",expired.EffectiveStatus);
            var promotion=await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",new SellerActivationRequest("authorized-free-intent",SellerActivationSource.Paid)));Assert.Equal(SellerActivationSource.Promotion,promotion.Source);Assert.Equal(0,promotion.AmountMinor);Assert.Equal(120,promotion.DurationMinutes);
            var shop=await Read<SellerShopView>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/shop"));var now=clock.GetUtcNow();await Read<SellerShopView>(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/open",new SellerShopOpenRequest("reactivated-open-intent",shop.Version,true,now,now.AddHours(1))));
            var restored=await Read<JsonElement>(await x.Customer.GetAsync($"/api/v1/seller-mvp/shops/{x.SellerId}"));Assert.True(restored.GetProperty("shop").GetProperty("canReceiveNewPurchases").GetBoolean());Assert.NotEmpty(restored.GetProperty("products").EnumerateArray());
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_location_change_preserves_paid_pickup_and_blocks_new_commitments_at_retired_stop()
    {
        var x=await SellerMvpSetup();try{
            var group=await MvpGroup(x);var forming=await MvpGroup(x);var receipt=await MvpCounter(x,6,group.Id);
            var shop=await Read<SellerShopView>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/shop"));
            var next=SellerRequest("Synthetic location").Location with{AddressLine1="Moved synthetic fixture stop"};
            var move=new SellerShopLocationRequest("move-shop-intent",shop.Version,next,false,"Synthetic current-stop change with existing commitments");
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/location",move)).StatusCode);
            var moved=await Read<SellerShopView>(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/location",move with{AcknowledgeExistingCommitments=true}));Assert.NotEqual(x.LocationId,Assert.Single(moved.PickupLocations).Id);
            var unchanged=await Read<SellerCounterReceiptView>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/counter-purchases/{receipt.Id}"));Assert.Equal(x.LocationId,unchanged.Pickup.Id);
            Assert.Equal(HttpStatusCode.Conflict,(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("retired-stop-sale-intent",x.VariantId,1,CounterEvidence.SellerRecordedCash,true,forming.Id))).StatusCode);
            var fulfillment=unchanged.FulfillmentId!.Value;foreach(var state in new[]{FulfillmentState.Preparing,FulfillmentState.ReadyForCollection})await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/status",new FulfillmentAction(state,null)));
            using var guest=x.Factory.CreateClient();var pass=await Read<FulfillmentPass>(await guest.PostAsJsonAsync($"/api/v1/seller-mvp/guest-receipts/{receipt.Id}/pickup-pass",new SecretRequest(receipt.GuestReceiptToken!)));
            await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/handover",new SecretRequest(pass.OpaqueToken)));
            await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();Assert.False((await db.Locations.SingleAsync(l=>l.Id==x.LocationId)).IsActive);Assert.Equal(x.LocationId,(await db.Campaigns.SingleAsync(c=>c.Id==group.Id)).SellerLocationId);Assert.Equal(1,await db.SellerIssues.CountAsync(i=>i.SellerId==x.SellerId && i.Type=="LocationChange"));
        }finally{await DisposeSellerMvp(x);}
    }
    [Fact]
    public async Task SellerMvp_delivery_flags_cannot_bypass_missing_partner_area_and_slot_integration()
    {
        var x=await SellerMvpSetup();try{
            // Actual syntactically valid synthetic fixture data, confined to this disposable host.
            x.Factory.Services.GetRequiredService<IConfiguration>()["Pilot:ServiceAreas:0:PostalCodes:0"]="900001";
            foreach(var key in new[]{"SellerDelivery","GroudealDelivery"})await Read<JsonElement>(await x.Admin.PutAsJsonAsync($"/api/v1/seller-mvp/admin/features/{key}",new SellerFeatureRequest("test-enable-"+key,0,true,"Synthetic fail-closed delivery verification")));
            var capabilities=await Read<JsonElement>(await x.Customer.GetAsync("/api/v1/seller-mvp/capabilities"));Assert.False(capabilities.GetProperty("sellerDeliveryOperational").GetBoolean());Assert.False(capabilities.GetProperty("groudealDeliveryOperational").GetBoolean());
            var group=await Read<SellerFixedGroupView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/groups",new SellerFixedGroupRequest("delivery-fixture-group",x.VariantId,x.LocationId,6,8000,DateTimeOffset.UtcNow.AddHours(1),"synthetic-area",DateTimeOffset.UtcNow.AddDays(2))));
            var response=await x.Customer.PostAsJsonAsync($"/api/v1/group-buys/{group.Id}/checkout/quote",new CheckoutQuoteRequest(1,OrderFulfillmentMode.FounderDelivery,new("Synthetic recipient","+919876543210","Synthetic fixture address",null,"synthetic-area","900001")));
            Assert.Equal(HttpStatusCode.ServiceUnavailable,response.StatusCode);Assert.Contains("delivery_not_operational",await response.Content.ReadAsStringAsync());
            var detail=await Read<GroupDealDetail>(await x.Customer.GetAsync($"/api/v1/group-buys/{group.Id}/deal"));Assert.DoesNotContain(OrderFulfillmentMode.FounderDelivery,detail.FulfillmentOptions);
            await using(var scope=x.Factory.Services.CreateAsyncScope()){
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                (await db.Locations.SingleAsync(l=>l.Id==x.LocationId)).PostalCode="900001";
                await db.SaveChangesAsync();
            }
            await MvpCounter(x,2,group.Id);await MvpCounter(x,2,group.Id);
            var feed=await Read<PageResponse<DealCard>>(await x.Customer.GetAsync("/api/v1/discovery/deals/new?serviceArea=synthetic-area"));
            var card=Assert.Single(feed.Items,c=>c.Id==group.Id);
            Assert.Equal(4,card.PaidQuantity);Assert.Equal(4,card.CommittedQuantity);
            Assert.Equal(66.67m,card.ProgressPercent);
        }finally{await DisposeSellerMvp(x);}
    }
}
