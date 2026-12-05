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
    public async Task CustomerMvp_instant_price_acceptance_rejects_stale_terms_and_replays_one_hold()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            var config = x.Factory.Services.GetRequiredService<IConfiguration>(); config["Commerce:InstantCheckoutEnabled"] = "true"; config["PhonePe:Enabled"] = "true"; config["PhonePe:CheckoutEnabled"] = "true";
            var preview = await Read<CustomerInstantPreview>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/instant-checkout/preview", new CustomerInstantPreviewRequest(x.VariantId, x.LocationId, 2)));
            Assert.Equal(7000, preview.TotalMinor); Assert.Equal(0, preview.PlatformFeeMinor); Assert.Equal(0, preview.PickupFeeMinor);
            var request = new CreateInstantOrderRequest(x.VariantId, x.LocationId, 2, "customer-instant-price", preview.UnitPriceMinor, preview.PolicyVersion);
            await Read<JsonElement>(await x.Seller.PutAsJsonAsync($"/api/v1/seller/variants/{x.VariantId}/instant-price", new { unitPrice = 36m }));
            var stale = await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/instant-orders", request); Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode); Assert.Contains("stale_price", await stale.Content.ReadAsStringAsync());
            var current = request with { ExpectedUnitPriceMinor = 3600 };
            var held = await Read<InstantOrderResponse>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/instant-orders", current));
            Assert.Equal(held.Id, (await Read<InstantOrderResponse>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/instant-orders", current))).Id);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Customer.PostAsJsonAsync("/api/v1/instant-orders", new CreateInstantOrderRequest(x.VariantId, x.LocationId, 1, "raw-no-price-acceptance"))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/instant-orders", current with { Quantity = 0.5m, IdempotencyKey = "invalid-increment-intent" })).StatusCode);
            var detail = await Read<CustomerOrderDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/InstantBuy/{held.Id}")); Assert.Contains("cancel", detail.AllowedActions);
            Assert.Equal(HttpStatusCode.NotFound, (await x.Seller.GetAsync($"/api/v1/customer-mvp/me/orders/InstantBuy/{held.Id}")).StatusCode);
            await Read<InstantOrderResponse>(await x.Customer.PostAsync($"/api/v1/me/instant-orders/{held.Id}/cancel", null));
            await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>(); Assert.Equal(1, await db.InstantOrders.CountAsync());
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_online_hold_and_offline_sale_compete_for_the_same_inventory()
    {
        var (x, _, _) = await CustomerMvpSetup(7); try
        {
            var config = x.Factory.Services.GetRequiredService<IConfiguration>(); config["Commerce:InstantCheckoutEnabled"] = "true"; config["PhonePe:Enabled"] = "true"; config["PhonePe:CheckoutEnabled"] = "true";
            var preview = await Read<CustomerInstantPreview>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/instant-checkout/preview", new CustomerInstantPreviewRequest(x.VariantId, x.LocationId, 5)));
            var results = await Task.WhenAll(x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/instant-orders", new CreateInstantOrderRequest(x.VariantId, x.LocationId, 5, "race-online-intent", preview.UnitPriceMinor, preview.PolicyVersion)),
                x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases", new SellerCounterRequest("race-offline-intent", x.VariantId, 5, CounterEvidence.SellerRecordedCash, true, OfflineUnitPriceMinor:3500)));
            Assert.Single(results, r => r.IsSuccessStatusCode); Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
            var balance = await Read<JsonElement>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/stock-balances")); Assert.Equal(2, balance.GetProperty("availableStock").GetDecimal());
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_group_quote_rejects_changed_terms_direct_bypass_and_disabled_features()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var quote = await Read<CustomerGroupCheckout>(await x.Customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{offer.Id}/quote", new CheckoutQuoteRequest(2, OrderFulfillmentMode.SellerPickup)));
            var policy = await Read<SellerVariantPolicyView>(await x.Seller.GetAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/policy"));
            await Read<SellerVariantPolicyView>(await x.Seller.PutAsJsonAsync($"/api/v1/seller-mvp/me/variants/{x.VariantId}/policy", new SellerVariantPolicyRequest("change-customer-quality", policy.Version, SellerProductPublication.Published, 1, 1, 5000, Quality:"Updated actual quality terms")));
            Assert.Equal(HttpStatusCode.Conflict, (await x.Customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{offer.Id}/confirm", new CheckoutConfirmRequest(quote.Quote.QuoteId))).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Customer.PostAsJsonAsync("/api/v1/mvp/customer/orders", new PaymentOrderRequest(offer.Id, 1, "raw-customer-bypass", OrderFulfillmentMode.SellerPickup, null))).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await x.Customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{offer.Id}/quote", new CheckoutQuoteRequest(1, OrderFulfillmentMode.FounderDelivery))).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await x.Customer.PostAsJsonAsync("/api/v1/discovery/demands", new CreateDemandRequest("Synthetic request", "synthetic-area", CategorySeed.All[1].Id))).StatusCode);
            await Read<JsonElement>(await x.Admin.PutAsJsonAsync("/api/v1/seller-mvp/admin/features/Groups", new SellerFeatureRequest("disable-customer-groups", 0, false, "Synthetic feature enforcement")));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await x.Customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{offer.Id}/quote", new CheckoutQuoteRequest(1, OrderFulfillmentMode.SellerPickup))).StatusCode);
            await using var scope = x.Factory.Services.CreateAsyncScope(); Assert.Empty(await scope.ServiceProvider.GetRequiredService<MarketplaceDb>().PaymentOrders.ToArrayAsync());
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_payment_failure_expiry_refunds_and_notifications_preserve_history()
    {
        var (x, clock, offer) = await CustomerMvpSetup(); try
        {
            var failed = await CustomerMvpBuy(x.Customer, offer.Id, 1, false); Assert.Null(failed.ReservationId);
            var paid = await CustomerMvpBuy(x.Customer, offer.Id, 2);
            clock.Offset = TimeSpan.FromHours(2);
            await using (var scope = x.Factory.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<IPhaseOne>().Process(default);
            await using (var scope = x.Factory.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<IPhaseOne>().Process(default);
            var notifications = await Read<PageResponse<CustomerNotificationView>>(await x.Customer.GetAsync("/api/v1/customer-mvp/me/notifications"));
            Assert.Single(notifications.Items, n => n.Notification.Type == NotificationType.CustomerRefundInitiated);
            Assert.All(notifications.Items, n => Assert.DoesNotContain("demand", n.Path!, StringComparison.OrdinalIgnoreCase));
            var orders = await Read<PageResponse<CustomerOrderView>>(await x.Customer.GetAsync("/api/v1/customer-mvp/me/orders")); Assert.Equal(2, orders.Total);
            var historical = await Read<CustomerOrderDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{paid.Id}")); Assert.NotEmpty(historical.GroupOrder!.Refunds);
            await using var check = x.Factory.Services.CreateAsyncScope(); var db = check.ServiceProvider.GetRequiredService<MarketplaceDb>(); Assert.Equal(1, await db.PaymentRefunds.CountAsync(r => r.PaymentOrderId == paid.Id)); Assert.Equal(0, (await db.Campaigns.SingleAsync(c => c.Id == offer.Id)).ReservedQuantity);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_paid_pickup_survives_mobile_move_activation_expiry_and_acquisition_disable()
    {
        var (x, clock, offer) = await CustomerMvpSetup(); try
        {
            var paid = await CustomerMvpBuy(x.Customer, offer.Id, 6); var fulfillment = paid.FulfillmentId!.Value;
            var shop = await Read<SellerShopView>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/shop"));
            var moved = await Read<SellerShopView>(await x.Seller.PutAsJsonAsync("/api/v1/seller-mvp/me/shop/location", new SellerShopLocationRequest("customer-paid-location", shop.Version,
                SellerRequest("Fixture relocated").Location with { AddressLine1 = "Moved synthetic stop" }, true, "Preserve the original customer collection")));
            Assert.NotEqual(x.LocationId, Assert.Single(moved.PickupLocations).Id);
            var awaiting = await Read<CustomerOrderDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{paid.Id}")); Assert.Contains("confirm_fulfillment_choice", awaiting.AllowedActions);
            await Read<FulfillmentResponse>(await x.Customer.PostAsync($"/api/v1/mvp/customer/fulfillments/{fulfillment}/confirm-choice", null));
            foreach (var state in new[] { FulfillmentState.Preparing, FulfillmentState.ReadyForCollection }) await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/status", new FulfillmentAction(state, null)));
            clock.Offset = TimeSpan.FromHours(25);
            var pass = await Read<FulfillmentPass>(await x.Customer.PostAsync($"/api/v1/mvp/customer/fulfillments/{fulfillment}/pass", null)); Assert.Equal(6, pass.BackupCode.Length);
            var detail = await Read<CustomerOrderDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{paid.Id}")); Assert.Equal(x.LocationId, detail.Order.Pickup.Id);
            Assert.Equal(HttpStatusCode.NotFound, (await x.Seller.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{paid.Id}")).StatusCode);
            await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/handover", new SecretRequest(pass.BackupCode)));
            Assert.Equal(HttpStatusCode.Conflict, (await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/handover", new SecretRequest(pass.BackupCode))).StatusCode);
            var config = x.Factory.Services.GetRequiredService<IConfiguration>(); config["CustomerMvp:Enabled"] = "false";
            var complete = await Read<CustomerOrderDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{paid.Id}")); Assert.Equal("Completed", complete.Order.Order.Status);
        } finally { await DisposeSellerMvp(x); }
    }
}
