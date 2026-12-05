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
    private async Task<(SellerMvpFixture Shop, CommercialClock Clock, SellerFixedGroupView Offer)> CustomerMvpSetup(decimal stock = 30)
    {
        var clock = new CommercialClock(); var x = await SellerMvpSetup(stock, clock);
        await Read<JsonElement>(await x.Seller.PutAsJsonAsync($"/api/v1/seller/variants/{x.VariantId}/instant-price", new { unitPrice = 35m }));
        var offer = await Read<SellerFixedGroupView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/groups",
            new SellerFixedGroupRequest("customer-fixture-offer", x.VariantId, x.LocationId, 6, 2500, DateTimeOffset.UtcNow.AddHours(1), "", DateTimeOffset.UtcNow.AddDays(2))));
        var config = x.Factory.Services.GetRequiredService<IConfiguration>(); config["CustomerMvp:Enabled"] = "true";
        return (x, clock, offer);
    }
    private static async Task<PaymentOrderResponse> CustomerMvpBuy(HttpClient customer, Guid group, decimal quantity, bool? pay = true)
    {
        var quote = await Read<CustomerGroupCheckout>(await customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{group}/quote", new CheckoutQuoteRequest(quantity, OrderFulfillmentMode.SellerPickup)));
        Assert.Equal(0, quote.PlatformFeeMinor); Assert.Equal(0, quote.PickupFeeMinor);
        var order = await Read<CheckoutStatusResponse>(await customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{group}/confirm", new CheckoutConfirmRequest(quote.Quote.QuoteId)));
        var replay = await Read<CheckoutStatusResponse>(await customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{group}/confirm", new CheckoutConfirmRequest(quote.Quote.QuoteId)));
        Assert.Equal(order.Order.Id, replay.Order.Id);
        return pay == null ? order.Order : await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync($"/api/v1/mvp/customer/orders/{order.Order.Id}/sandbox?success={pay.Value.ToString().ToLowerInvariant()}", new { }));
    }
    [Fact]
    public async Task CustomerMvp_public_discovery_uses_actual_pickup_data_without_delivery_area_configuration()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            await using (var scope = x.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var variant = await db.Variants.SingleAsync(v => v.Id == x.VariantId);
                variant.AttributesJson = "{\"brand\":\"Synthetic public brand\",\"purchaseCost\":\"private-metadata\"}";
                await db.SaveChangesAsync();
            }
            using var anonymous = x.Factory.CreateClient();
            var products = await Read<PageResponse<CustomerProductView>>(await anonymous.GetAsync("/api/v1/customer-mvp/products?pageSize=1&query=wheat"));
            var card = Assert.Single(products.Items); Assert.Equal(3500, card.InstantUnitPriceMinor); Assert.Equal(2500, card.GroupUnitPriceMinor); Assert.Equal(1000, card.SavingsPerUnitMinor);
            Assert.Equal("Synthetic public brand", card.Brand);
            var detail = await Read<CustomerProductDetail>(await anonymous.GetAsync($"/api/v1/customer-mvp/products/{x.VariantId}"));
            Assert.Equal(card.Brand, detail.Product.Brand);
            Assert.Contains("?variantId=", detail.ProductPath); Assert.Equal(x.LocationId, Assert.Single(detail.Product.PickupLocations).Address.Id);
            var raw = await anonymous.GetStringAsync($"/api/v1/customer-mvp/products/{x.VariantId}"); Assert.DoesNotContain("privateCost", raw, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("purchaseCost", raw, StringComparison.OrdinalIgnoreCase);
            var home = await Read<CustomerHomeView>(await anonymous.GetAsync("/api/v1/customer-mvp/home")); Assert.NotEmpty(home.Categories); Assert.Equal(x.SellerId, Assert.Single(home.Shops.Items).SellerId);
            var shops = await Read<PageResponse<SellerShopView>>(await anonymous.GetAsync("/api/v1/customer-mvp/shops")); Assert.Equal(x.SellerId, Assert.Single(shops.Items).SellerId);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/customer-mvp/products?pageSize=101")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/customer-mvp/products?latitude=0")).StatusCode);
            Assert.Empty((await Read<PageResponse<CustomerProductView>>(await anonymous.GetAsync("/api/v1/customer-mvp/products?query=%27%3Bselect"))).Items);
            var group = await Read<CustomerGroupView>(await anonymous.GetAsync($"/api/v1/customer-mvp/groups/{offer.Id}")); Assert.Equal(0, group.ParticipantCount); Assert.Equal(0, group.CommittedQuantity);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_distance_filter_executes_before_pagination_and_does_not_require_gps_for_browsing()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            await using (var scope = x.Factory.Services.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>(); var l = await db.Locations.SingleAsync(l => l.Id == x.LocationId); l.Latitude = 0; l.Longitude = 0; await db.SaveChangesAsync(); }
            using var client = x.Factory.CreateClient();
            Assert.Single((await Read<PageResponse<CustomerProductView>>(await client.GetAsync("/api/v1/customer-mvp/products?latitude=0&longitude=0&radiusKm=1&sort=distance"))).Items);
            Assert.Empty((await Read<PageResponse<CustomerProductView>>(await client.GetAsync("/api/v1/customer-mvp/products?latitude=0&longitude=1&radiusKm=1&sort=distance"))).Items);
            Assert.Single((await Read<PageResponse<CustomerProductView>>(await client.GetAsync("/api/v1/customer-mvp/products"))).Items);
        } finally { await DisposeSellerMvp(x); }
    }
    [Theory]
    [InlineData("1,5", 6)] [InlineData("2,2,2", 6)] [InlineData("6", 6)] [InlineData("8", 8)] [InlineData("4,5", 9)]
    public async Task CustomerMvp_registered_group_buy_confirms_fixed_threshold_not_capacity(string quantities, decimal expected)
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var list = quantities.Split(',').Select(decimal.Parse).ToArray(); var customers = new List<HttpClient>();
            try
            {
                // Reuse the already authenticated fixture customer. Only the
                // three-person case needs another login window after setup;
                // preserve the real production authentication quota.
                if (list.Length > 2) await Task.Delay(TimeSpan.FromSeconds(61));
                for (var index = 0; index < list.Length; index++)
                {
                    var client = x.Customer;
                    if (index > 0)
                    {
                        client = x.Factory.CreateClient(); customers.Add(client);
                        var user = await Register(client, "customer-group"); await Login(client, user);
                    }
                    var order = await CustomerMvpBuy(client, offer.Id, list[index]); Assert.NotNull(order.ReservationId);
                }
                var group = await Read<CustomerGroupView>(await x.Customer.GetAsync($"/api/v1/customer-mvp/groups/{offer.Id}"));
                Assert.Equal("Successful", group.Status); Assert.Equal(expected, group.CommittedQuantity); Assert.Equal(list.Length, group.ParticipantCount); Assert.False(group.CanJoin);
                Assert.Equal(HttpStatusCode.Conflict, (await x.Customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{offer.Id}/quote", new CheckoutQuoteRequest(1, OrderFulfillmentMode.SellerPickup))).StatusCode);
                await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                Assert.Equal(expected * 2500, await db.PaymentOrders.Where(o => o.CampaignId == offer.Id).SumAsync(o => o.FinalAmountMinor ?? 0));
            } finally { foreach (var client in customers) client.Dispose(); }
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_customer_group_copies_seller_terms_and_replays_without_fabricating_participants()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var request = new CustomerCreateGroupRequest("customer-create-group", offer.Id);
            var group = await Read<CustomerGroupView>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/groups", request));
            var replay = await Read<CustomerGroupView>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/groups", request));
            Assert.Equal(group.Id, replay.Id); Assert.NotEqual(offer.Id, group.Id); Assert.Equal(offer.Id, group.OfferId); Assert.Equal(2500, group.UnitPriceMinor); Assert.Equal(0, group.ParticipantCount);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/groups", request with { IdempotencyKey = "another-create-intent" })).StatusCode);
            await CustomerMvpBuy(x.Customer, group.Id, 6);
            var another = await Read<CustomerGroupView>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/groups", request with { IdempotencyKey = "after-success-intent" }));
            Assert.NotEqual(group.Id, another.Id); Assert.Equal(0, another.ParticipantCount);
            await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var clone = await db.Campaigns.AsNoTracking().SingleAsync(c => c.Id == group.Id); Assert.NotNull(clone.CustomerCreatedByUserId);
            var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE group_buy_campaigns SET \"SellerMvpOfferId\"=NULL,\"CustomerCreatedByUserId\"=NULL WHERE \"Id\"={group.Id}")); Assert.Equal("23514", error.SqlState);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_mixed_walkin_and_online_counts_collected_guest_progress_only()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            await MvpCounter(x, 9, offer.Id, CounterEvidence.Tentative);
            await CustomerMvpBuy(x.Customer, offer.Id, 3);
            await MvpCounter(x, 2, offer.Id);
            var forming = await Read<CustomerGroupView>(await x.Customer.GetAsync($"/api/v1/customer-mvp/groups/{offer.Id}?quantity=1"));
            Assert.Equal(5, forming.CommittedQuantity); Assert.Equal(2, forming.ParticipantCount); Assert.True(forming.Recommended);
            await MvpCounter(x, 1, offer.Id);
            var final = await Read<CustomerGroupView>(await x.Customer.GetAsync($"/api/v1/customer-mvp/groups/{offer.Id}")); Assert.Equal(6, final.CommittedQuantity); Assert.Equal(3, final.ParticipantCount); Assert.Equal("Successful", final.Status);
            var sellerOrders = await Read<PageResponse<SellerMvpOrderView>>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/orders")); Assert.Contains(sellerOrders.Items, o => o.GroupId == offer.Id && !o.IsGuest);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_preferences_are_private_and_cross_locality_does_not_change_pickup_commitment()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var request = new CustomerPreferenceRequest("customer-locality-save", 0, "kn", new("Other synthetic city", "Other fixture locality", "900099"));
            var saved = await Read<CustomerPreferenceView>(await x.Customer.PutAsJsonAsync("/api/v1/customer-mvp/me/preferences", request));
            Assert.Equal(saved, await Read<CustomerPreferenceView>(await x.Customer.PutAsJsonAsync("/api/v1/customer-mvp/me/preferences", request)));
            Assert.Equal(0, (await Read<CustomerPreferenceView>(await x.Seller.GetAsync("/api/v1/customer-mvp/me/preferences"))).Version);
            var purchase = await CustomerMvpBuy(x.Customer, offer.Id, 6);
            var detail = await Read<CustomerOrderDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{purchase.Id}")); Assert.Equal(x.LocationId, detail.Order.Pickup.Id);
            await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>(); var row = await db.CustomerPreferences.SingleAsync(); Assert.DoesNotContain("fixture locality", row.LocationCiphertext);
        } finally { await DisposeSellerMvp(x); }
    }
}
