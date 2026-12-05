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
    public async Task AdminMvp_monitoring_queries_execute_in_PostgreSQL_and_exclude_secrets()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var customer = await Read<UserResponse>(await x.Customer.GetAsync("/api/v1/auth/me"));
            var product = await Read<CustomerProductDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/products/{x.VariantId}"));
            foreach (var path in new[] { "/capabilities", "/dashboard", "/sellers", $"/sellers/{x.SellerId}", "/customers", $"/customers/{customer.Id}", "/products", $"/products/{product.Product.ProductId}",
                "/groups", $"/groups/{offer.Id}", "/orders", "/inventory", $"/inventory/{x.VariantId}/movements", "/payments", "/refunds", "/settlements", "/pickups", "/instant-pickups", "/support/Customer", "/support/Seller", "/configuration", "/reports/sellers", "/reports/products" })
            {
                var response = await x.Admin.GetAsync("/api/v1/admin-mvp" + path); var body = await response.Content.ReadAsStringAsync();
                Assert.True(response.IsSuccessStatusCode, path + ": " + response.StatusCode + " " + body);
                Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
                foreach (var secret in new[] { "tokenHash", "backupCodeHash", "accessTokenCiphertext", "privateCostCiphertext", "verificationCiphertext", "securityStamp", "passwordHash", "checkoutUrl" }) Assert.DoesNotContain(secret, body, StringComparison.OrdinalIgnoreCase);
            }
            Assert.Equal(HttpStatusCode.BadRequest, (await x.Admin.GetAsync("/api/v1/admin-mvp/orders?pageSize=101")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await x.Admin.GetAsync("/api/v1/admin-mvp/dashboard?fromUtc=2026-12-01T00:00:00Z")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await x.Admin.GetAsync("/api/v1/admin-mvp/orders?fromUtc=2026-12-01T00:00:00%2B05:30&untilUtc=2026-12-02T00:00:00%2B05:30")).StatusCode);
            Assert.Empty((await Read<PageResponse<AdminMvpSellerView>>(await x.Admin.GetAsync("/api/v1/admin-mvp/sellers?search=absent-synthetic-name"))).Items);
        } finally { await DisposeSellerMvp(x); }
    }
    [Theory]
    [InlineData("/dashboard")] [InlineData("/payments")] [InlineData("/support/Customer")] [InlineData("/configuration")]
    public async Task AdminMvp_access_rejects_anonymous_customer_and_seller(string path)
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            using var anonymous = x.Factory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/admin-mvp" + path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await x.Customer.GetAsync("/api/v1/admin-mvp" + path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await x.Seller.GetAsync("/api/v1/admin-mvp" + path)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await x.Admin.GetAsync("/api/v1/admin-mvp/capabilities")).StatusCode);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_financial_dashboard_separates_direct_synthetic_and_free_entitlements_without_double_counting()
    {
        var (x, clock, offer) = await CustomerMvpSetup(); try
        {
            var online = await CustomerMvpBuy(x.Customer, offer.Id, 2);
            await Read<SellerCounterReceiptView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases", new SellerCounterRequest("admin-direct-group", x.VariantId, 4, CounterEvidence.SellerRecordedCash, true, offer.Id)));
            await Read<SellerCounterReceiptView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases", new SellerCounterRequest("admin-direct-offline", x.VariantId, 2, CounterEvidence.SellerRecordedUpi, true, PaymentReference: "SYNTHETIC-UPI-ADMIN", OfflineUnitPriceMinor: 3500)));
            var from = clock.GetUtcNow().AddHours(-1).ToString("O"); var until = clock.GetUtcNow().AddHours(1).ToString("O"); var period = "?fromUtc=" + Uri.EscapeDataString(from) + "&untilUtc=" + Uri.EscapeDataString(until);
            var dashboard = await Read<JsonElement>(await x.Admin.GetAsync("/api/v1/admin-mvp/dashboard" + period)); var money = dashboard.GetProperty("financial");
            Assert.Equal(10000, money.GetProperty("sellerRecordedCashMinor").GetInt64()); Assert.Equal(7000, money.GetProperty("sellerRecordedUpiMinor").GetInt64());
            Assert.Equal(5000, money.GetProperty("syntheticProductCollectionsMinor").GetInt64()); Assert.Equal(17000, money.GetProperty("recordedProductGmvMinor").GetInt64());
            Assert.Equal(0, money.GetProperty("verifiedCustomerCollectionsMinor").GetInt64()); Assert.Equal(0, money.GetProperty("activationRevenueMinor").GetInt64());
            Assert.Equal(3, dashboard.GetProperty("orders").GetProperty("total").GetInt32()); Assert.Equal(1, dashboard.GetProperty("orders").GetProperty("walkInGroups").GetInt32());
            var orders = await Read<PageResponse<AdminMvpOrderView>>(await x.Admin.GetAsync("/api/v1/admin-mvp/orders")); Assert.Equal(3, orders.Total); Assert.Equal(3, orders.Items.Select(o => o.Order.Id).Distinct().Count());
            Assert.Contains(orders.Items, o => o.Order.Source == SellerMvpOrderSource.OfflineSale); Assert.Equal(2, orders.Items.Count(o => o.Order.Source == SellerMvpOrderSource.GroupBuy));
            var group = await Read<JsonElement>(await x.Admin.GetAsync($"/api/v1/admin-mvp/groups/{offer.Id}"));
            Assert.Equal(6, group.GetProperty("group").GetProperty("committedQuantity").GetDecimal()); Assert.Equal(1, group.GetProperty("group").GetProperty("onlineParticipants").GetInt32()); Assert.Equal(1, group.GetProperty("group").GetProperty("walkInParticipants").GetInt32());
            var settlement = Assert.Single((await Read<PageResponse<AdminMvpSettlementView>>(await x.Admin.GetAsync("/api/v1/admin-mvp/settlements"))).Items);
            Assert.Equal(17000, settlement.SellerDirectCollectionsMinor); Assert.Equal(5000, settlement.SyntheticCollectionsMinor); Assert.Equal(0, settlement.VerifiedProductCollectionsMinor); Assert.Equal(0, settlement.FulfilledProductEntitlementEstimateMinor); Assert.False(settlement.PayoutExecutionEnabled); Assert.False(settlement.CompletedSettlementLedgerAvailable);
            var payment = await Read<JsonElement>(await x.Admin.GetAsync($"/api/v1/admin-mvp/payments/{online.Id}")); Assert.True(payment.GetProperty("payment").GetProperty("synthetic").GetBoolean()); Assert.False(payment.GetProperty("manualVerificationAvailable").GetBoolean());
            Assert.Equal(HttpStatusCode.OK, (await x.Admin.GetAsync($"/api/v1/admin-mvp/orders/GroupBuy/{online.Id}")).StatusCode);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_product_block_is_durable_replay_safe_and_preserves_paid_history()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var order = await CustomerMvpBuy(x.Customer, offer.Id, 2);
            var product = (await Read<CustomerProductDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/products/{x.VariantId}"))).Product.ProductId;
            var request = new AdminProductModerationRequest("admin-product-pause", 0, true, "Synthetic applicable product review");
            var result = await Read<AdminMvpProductView>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/products/{product}/moderation", request)); Assert.True(result.SaleBlocked); Assert.Equal(1, result.ModerationVersion);
            var replay = await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/products/{product}/moderation", request); Assert.Equal(HttpStatusCode.OK, replay.StatusCode); Assert.Equal("true", Assert.Single(replay.Headers.GetValues("Idempotency-Replayed")));
            Assert.Equal(HttpStatusCode.BadRequest, (await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/products/{product}/moderation", new { idempotencyKey = "admin-missing-decision", expectedVersion = 1, reason = "Synthetic missing explicit decision" })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/products/{product}/moderation", request with { IdempotencyKey = "admin-stale-product" })).StatusCode);
            await Read<ProductResponse>(await x.Seller.PutAsJsonAsync($"/api/v1/seller/products/{product}/status", new ProductStatusRequest(ResourceStatus.Active)));
            Assert.Empty((await Read<PageResponse<CustomerProductView>>(await x.Customer.GetAsync("/api/v1/customer-mvp/products"))).Items);
            Assert.False((await Read<SellerFixedGroupView>(await x.Customer.GetAsync($"/api/v1/seller-mvp/shops/{x.SellerId}/groups/{offer.Id}"))).AcceptingParticipants);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{offer.Id}/quote", new CheckoutQuoteRequest(1, OrderFulfillmentMode.SellerPickup))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{order.Id}")).StatusCode);
            var restored = await Read<AdminMvpProductView>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/products/{product}/moderation", request with { IdempotencyKey = "admin-product-restore", ExpectedVersion = 1, Blocked = false })); Assert.False(restored.SaleBlocked);
            var audit = await Read<PageResponse<AdminAuditResponse>>(await x.Admin.GetAsync($"/api/v1/admin/audit-logs?entityId={product}&action=AdminProductModerated")); Assert.Equal(2, audit.Total); Assert.All(audit.Items, a => { Assert.NotNull(a.ActorUserId); Assert.Contains("previous", a.SafeMetadata.Keys); Assert.Contains("current", a.SafeMetadata.Keys); });
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_product_moderation_concurrency_allows_one_version_winner()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            var product = (await Read<CustomerProductDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/products/{x.VariantId}"))).Product.ProductId;
            var results = await Task.WhenAll(x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/products/{product}/moderation", new AdminProductModerationRequest("admin-product-race-a", 0, true, "Synthetic review A")), x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/products/{product}/moderation", new AdminProductModerationRequest("admin-product-race-b", 0, true, "Synthetic review B")));
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK); Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
            await using var scope = x.Factory.Services.CreateAsyncScope(); Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<MarketplaceDb>().AuditLogs.CountAsync(a => a.EntityId == product && a.Action == "AdminProductModerated"));
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_category_visibility_is_versioned_and_blocks_new_sales_only()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var product = (await Read<CustomerProductDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/products/{x.VariantId}"))).Product;
            var request = new AdminCategoryVisibilityRequest("admin-hide-category", 0, false, "Synthetic supported-category policy");
            var hidden = await Read<AdminCategoryResponse>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/categories/{product.CategoryId}/visibility", request)); Assert.Equal(1, hidden.Version); Assert.False(hidden.IsActive);
            Assert.Empty((await Read<PageResponse<CustomerProductView>>(await x.Customer.GetAsync("/api/v1/customer-mvp/products"))).Items);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Customer.PostAsJsonAsync($"/api/v1/customer-mvp/me/groups/{offer.Id}/quote", new CheckoutQuoteRequest(1, OrderFulfillmentMode.SellerPickup))).StatusCode);
            await Read<AdminCategoryResponse>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/categories/{product.CategoryId}/visibility", request with { IdempotencyKey = "admin-show-category", ExpectedVersion = 1, Active = true }));
            Assert.Equal(HttpStatusCode.Conflict, (await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/categories/{product.CategoryId}/visibility", request with { IdempotencyKey = "admin-old-category" })).StatusCode);
        } finally { await DisposeSellerMvp(x); }
    }
}
