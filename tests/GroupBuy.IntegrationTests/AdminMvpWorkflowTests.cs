using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task AdminMvp_audit_metadata_is_allowlisted_and_malformed_history_cannot_expose_private_values()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            var id = Guid.NewGuid();
            await using (var scope = x.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                db.AuditLogs.Add(new AuditLog { Action = "SellerActivationPolicyChanged", EntityType = "SellerMvpSettings", EntityId = id, CorrelationId = "synthetic-audit-contract",
                    SafeMetadataJson = "{\"reason\":\"Synthetic review reason\",\"previous\":{\"DailyFeeMinor\":\"synthetic-private-value\",\"password\":\"synthetic-private-password\"},\"current\":{\"DailyFeeMinor\":10000,\"secret\":\"synthetic-private-secret\"}}" });
                await db.SaveChangesAsync();
            }
            var response = await x.Admin.GetStringAsync($"/api/v1/admin/audit-logs?entityId={id}");
            Assert.Contains("Synthetic review reason", response); Assert.Contains("10000", response);
            Assert.DoesNotContain("synthetic-private", response); Assert.DoesNotContain("password", response); Assert.DoesNotContain("secret", response);
        } finally { await DisposeSellerMvp(x); }
    }

    [Fact]
    public async Task AdminMvp_quantity_and_deadline_configuration_applies_only_to_future_acceptance()
    {
        var (x, clock, offer) = await CustomerMvpSetup();

        try
        {
            var paid = await CustomerMvpBuy(
                x.Customer, offer.Id, 2);

            // Capture the exact persisted deadline before
            // changing marketplace configuration.
            var originalDeadline = offer.EndsAtUtc;

            await using (var beforeScope =
                x.Factory.Services.CreateAsyncScope())
            {
                var beforeDb = beforeScope.ServiceProvider
                    .GetRequiredService<MarketplaceDb>();

                var originalCampaign = await beforeDb.Campaigns
                    .AsNoTracking()
                    .SingleAsync(c => c.Id == offer.Id);

                originalDeadline = originalCampaign.ExpiresAtUtc;

                Assert.Equal(6, originalCampaign.TargetQuantity);
            }

            var policy = new SellerActivationSettingsRequest(
                "admin-quantity-deadline-limits",
                0,
                10000,
                1440,
                1440,
                "Synthetic future purchase safety limits",
                3,
                30,
                24);

            await Read<JsonElement>(
                await x.Admin.PutAsJsonAsync(
                    "/api/v1/admin-mvp/configuration",
                    policy));

            Assert.Equal(
                HttpStatusCode.BadRequest,
                (await x.Seller.PostAsJsonAsync(
                    "/api/v1/seller-mvp/me/counter-purchases",
                    new SellerCounterRequest(
                        "admin-over-quantity-limit",
                        x.VariantId,
                        4,
                        CounterEvidence.SellerRecordedCash,
                        true,
                        offer.Id))).StatusCode);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                (await x.Seller.PostAsJsonAsync(
                    "/api/v1/seller-mvp/me/groups",
                    new SellerFixedGroupRequest(
                        "admin-over-group-deadline",
                        x.VariantId,
                        x.LocationId,
                        2,
                        2500,
                        clock.GetUtcNow().AddHours(1),
                        "",
                        clock.GetUtcNow().AddHours(2))))
                    .StatusCode);

            Assert.Equal(
                HttpStatusCode.OK,
                (await x.Customer.GetAsync(
                    $"/api/v1/customer-mvp/me/orders/GroupBuy/{paid.Id}"))
                    .StatusCode);

            await using var scope =
                x.Factory.Services.CreateAsyncScope();

            var stored = await scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>()
                .Campaigns
                .AsNoTracking()
                .SingleAsync(c => c.Id == offer.Id);

            // Compare persisted values at the same precision.
            Assert.Equal(originalDeadline, stored.ExpiresAtUtc);
            Assert.Equal(6, stored.TargetQuantity);

            var caps = await Read<JsonElement>(
                await x.Customer.GetAsync(
                    "/api/v1/seller-mvp/capabilities"));

            Assert.Equal(
                3,
                caps.GetProperty("purchaseLimits")
                    .GetProperty("maximumPurchaseQuantity")
                    .GetDecimal());
        }
        finally
        {
            await DisposeSellerMvp(x);
        }
    }

    [Fact]
    public async Task AdminMvp_password_only_admin_claim_cannot_change_sensitive_policy()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            var config = x.Factory.Services.GetRequiredService<IConfiguration>();
            var token = new JwtSecurityTokenHandler().ReadJwtToken(x.Admin.DefaultRequestHeaders.Authorization!.Parameter);
            var claims = token.Claims.Where(c => !new[] { "amr", "nbf", "exp", "iss", "aud" }.Contains(c.Type)).Append(new Claim("amr", "pwd"));
            var passwordOnly = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5),
                new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]!)), SecurityAlgorithms.HmacSha256));
            using var client = x.Factory.CreateClient(); client.DefaultRequestHeaders.Authorization = new("Bearer", new JwtSecurityTokenHandler().WriteToken(passwordOnly));
            var response = await client.PutAsJsonAsync("/api/v1/admin-mvp/configuration", new SellerActivationSettingsRequest("admin-no-mfa-policy", 0, 11000, 2880, 1440, "Synthetic no-MFA rejection"));
            Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
            await using var scope = x.Factory.Services.CreateAsyncScope(); Assert.Equal(0, (await scope.ServiceProvider.GetRequiredService<MarketplaceDb>().SellerSettings.SingleAsync()).Version);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_policy_changes_preserve_entitlements_and_complimentary_grant_has_no_fake_payment()
    {
        var (x, clock, _) = await CustomerMvpSetup(); try
        {
            var settings = await Read<JsonElement>(await x.Admin.GetAsync("/api/v1/admin-mvp/configuration")); Assert.Equal(10000, settings.GetProperty("settings").GetProperty("dailyFeeMinor").GetInt64()); Assert.Equal(1440, settings.GetProperty("settings").GetProperty("durationMinutes").GetInt32());
            var original = Assert.Single((await Read<PageResponse<SellerActivationView>>(await x.Admin.GetAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/activations"))).Items);
            var policy = new SellerActivationSettingsRequest("admin-new-activation-policy", 0, 12000, 2880, 10080, "Synthetic approved future activation policy");
            await Read<JsonElement>(await x.Admin.PutAsJsonAsync("/api/v1/admin-mvp/configuration", policy));
            await Read<JsonElement>(await x.Admin.PutAsJsonAsync("/api/v1/admin-mvp/configuration", policy));
            Assert.Equal(HttpStatusCode.Conflict, (await x.Admin.PutAsJsonAsync("/api/v1/admin-mvp/configuration", policy with { IdempotencyKey = "admin-stale-policy" })).StatusCode);
            var unchanged = Assert.Single((await Read<PageResponse<SellerActivationView>>(await x.Admin.GetAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/activations"))).Items); Assert.Equal(original.EndsAtUtc, unchanged.EndsAtUtc); Assert.Equal(1440, unchanged.DurationMinutes);
            var grant = new SellerActivationGrantRequest("admin-complimentary-week", SellerActivationSource.Promotion, 10080, "SYNTHETIC-FOUNDER-REVIEW", "Synthetic founder-approved complimentary week");
            Assert.Equal(HttpStatusCode.Conflict, (await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/activations", grant)).StatusCode);
            clock.Offset = TimeSpan.FromHours(25);
            var promotion = await Read<SellerActivationView>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/activations", grant));
            Assert.Equal(0, promotion.AmountMinor); Assert.Equal(SellerActivationSource.Promotion, promotion.Source); Assert.Equal(TimeSpan.FromDays(7), promotion.EndsAtUtc - promotion.StartsAtUtc);
            var replay = await Read<SellerActivationView>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/activations", grant)); Assert.Equal(promotion.Id, replay.Id);
            await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>(); Assert.Empty(await db.PhonePePaymentLinks.Where(l => l.SellerActivationId == promotion.Id).ToArrayAsync());
            var audits = await Read<PageResponse<AdminAuditResponse>>(await x.Admin.GetAsync("/api/v1/admin/audit-logs?action=SellerActivationPolicyChanged")); Assert.Single(audits.Items); Assert.Contains("10000", audits.Items[0].SafeMetadata["previous"]); Assert.Contains("12000", audits.Items[0].SafeMetadata["current"]);
        } finally { await DisposeSellerMvp(x); }
    }
    [Theory]
    [InlineData("SellerDelivery")] [InlineData("GroudealDelivery")] [InlineData("Demand")] [InlineData("CommercialQuotes")] [InlineData("AdvancedTiers")]
    public async Task AdminMvp_advanced_and_delivery_flags_cannot_be_enabled_through_new_or_legacy_admin_routes(string key)
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            var request = new SellerFeatureRequest("admin-unsafe-feature", 0, true, "Synthetic disabled Phase1 feature attempt");
            Assert.Equal(HttpStatusCode.Conflict, (await x.Admin.PutAsJsonAsync($"/api/v1/admin-mvp/features/{key}", request)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Admin.PutAsJsonAsync($"/api/v1/seller-mvp/admin/features/{key}", request)).StatusCode);
            var caps = await Read<JsonElement>(await x.Admin.GetAsync("/api/v1/admin-mvp/capabilities")); Assert.False(caps.GetProperty("newDeliveryEnabled").GetBoolean()); Assert.False(caps.GetProperty("payoutExecutionEnabled").GetBoolean());
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_seller_suspend_reinstate_and_verification_request_preserve_paid_orders()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var order = await CustomerMvpBuy(x.Customer, offer.Id, 6); var shop = await Read<SellerShopView>(await x.Seller.GetAsync("/api/v1/seller-mvp/me/shop"));
            var suspended = await Read<SellerShopView>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/review", new SellerShopReviewRequest("admin-suspend-seller", shop.Version, ShopPublication.Suspended, "SYNTHETIC-SUSPENSION", "Synthetic compliance investigation")));
            Assert.Equal(ResourceStatus.Inactive, suspended.Status); Assert.Empty((await Read<PageResponse<CustomerProductView>>(await x.Customer.GetAsync("/api/v1/customer-mvp/products"))).Items);
            Assert.Equal(HttpStatusCode.OK, (await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{order.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await x.Admin.GetAsync($"/api/v1/admin-mvp/orders/GroupBuy/{order.Id}")).StatusCode);
            var restored = await Read<SellerShopView>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/review", new SellerShopReviewRequest("admin-reinstate-seller", suspended.Version, ShopPublication.Approved, "SYNTHETIC-REVIEWED", "Synthetic reinstatement after evidence review")));
            Assert.Equal(ResourceStatus.Active, restored.Status); Assert.False(restored.Open);
            await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}/request-verification", new AdminReasonRequest("admin-request-more-info", restored.Version, "Synthetic additional applicable evidence request")));
            var detail = await Read<JsonElement>(await x.Admin.GetAsync($"/api/v1/admin-mvp/sellers/{x.SellerId}")); Assert.Equal("VerificationPending", detail.GetProperty("shop").GetProperty("registrationStatus").GetString());
            await using var scope = x.Factory.Services.CreateAsyncScope(); var saved = await scope.ServiceProvider.GetRequiredService<MarketplaceDb>().PaymentOrders.SingleAsync(o => o.Id == order.Id); Assert.Equal(15000, saved.FinalAmountMinor); Assert.NotNull(saved.CapturedAtUtc);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_customer_status_is_versioned_revokes_sessions_and_cannot_target_admin_or_seller()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            var user = await Read<UserResponse>(await x.Customer.GetAsync("/api/v1/auth/me")); var admin = await Read<UserResponse>(await x.Admin.GetAsync("/api/v1/auth/me"));
            var customer = Assert.Single((await Read<PageResponse<AdminMvpCustomerView>>(await x.Admin.GetAsync($"/api/v1/admin-mvp/customers?customerId={user.Id}"))).Items);
            var request = new AdminAccountRequest("admin-restrict-customer", customer.Version, AccountStatus.Suspended, "Synthetic account safety review");
            await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/customers/{user.Id}/status", request));
            Assert.Equal(HttpStatusCode.Unauthorized, (await x.Customer.GetAsync("/api/v1/auth/me")).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/customers/{user.Id}/status", request with { IdempotencyKey = "admin-stale-account" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/customers/{admin.Id}/status", request with { IdempotencyKey = "admin-protected-account" })).StatusCode);
            await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/customers/{user.Id}/status", request with { IdempotencyKey = "admin-restore-customer", ExpectedVersion = customer.Version + 1, Status = AccountStatus.Active }));
            Assert.Equal(HttpStatusCode.Unauthorized, (await x.Customer.GetAsync("/api/v1/auth/me")).StatusCode); await Login(x.Customer, user); Assert.Equal(HttpStatusCode.OK, (await x.Customer.GetAsync("/api/v1/auth/me")).StatusCode);
            var raw = await x.Admin.GetStringAsync("/api/v1/admin-mvp/customers"); Assert.DoesNotContain(user.Email!, raw); Assert.DoesNotContain("password", raw, StringComparison.OrdinalIgnoreCase);
        } finally { await DisposeSellerMvp(x); }
    }
    [Theory]
    [InlineData("Customer")] [InlineData("Seller")]
    public async Task AdminMvp_support_responses_are_encrypted_idempotent_and_internal_notes_are_owner_hidden(string source)
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            Guid id; HttpClient owner;
            if (source == "Customer") { var ticket = await Read<SupportTicketResponse>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/support-tickets", new CustomerSupportRequest("admin-ticket-fixture", "Other", "Synthetic support", "Synthetic customer question"))); id = ticket.Id; owner = x.Customer; }
            else { var ticket = await Read<JsonElement>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/support-issues", new SellerIssueRequest("admin-issue-fixture", "Inventory", "Synthetic seller question"))); id = ticket.GetProperty("id").GetGuid(); owner = x.Seller; }
            var next = source == "Customer" ? "InProgress" : "Reviewed";
            Assert.Equal(HttpStatusCode.BadRequest, (await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/support/{source}/{id}/responses", new { idempotencyKey = "admin-missing-note-visibility", expectedStatus = "Open", status = next, body = "Synthetic missing visibility", reason = "Synthetic explicit visibility required" })).StatusCode);
            var request = new AdminSupportResponseRequest("admin-support-response", "Open", next, "Synthetic public answer", false, "Synthetic investigation update");
            var response = await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/support/{source}/{id}/responses", request)); var responseId = response.GetProperty("responseId").GetGuid();
            var replay = await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/support/{source}/{id}/responses", request)); Assert.Equal(responseId, replay.GetProperty("responseId").GetGuid());
            await Read<JsonElement>(await x.Admin.PostAsJsonAsync($"/api/v1/admin-mvp/support/{source}/{id}/responses", request with { IdempotencyKey = "admin-support-private-note", ExpectedStatus = next, Status = next, Body = "Synthetic internal investigation", Internal = true }));
            var owned = await Read<PageResponse<AdminSupportMessageView>>(await owner.GetAsync($"/api/v1/me/support-history/{source}/{id}/responses")); Assert.Single(owned.Items); Assert.Equal("Synthetic public answer", owned.Items[0].Body); Assert.False(owned.Items[0].Internal);
            using var stranger = x.Factory.CreateClient(); var other = await Register(stranger, "support-stranger"); await Login(stranger, other);
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/v1/me/support-history/{source}/{id}/responses")).StatusCode);
            var detail = await Read<JsonElement>(await x.Admin.GetAsync($"/api/v1/admin-mvp/support/{source}/{id}")); Assert.Equal(2, detail.GetProperty("responses").GetProperty("total").GetInt32());
            await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>(); var stored = await db.SupportResponses.Where(r => r.Id == responseId).SingleAsync(); Assert.DoesNotContain("Synthetic public answer", stored.BodyCiphertext);
            var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE support_responses SET \"Internal\"=false WHERE \"Id\"={stored.Id}")); Assert.Equal("23514", error.SqlState);
            var audit = await x.Admin.GetStringAsync($"/api/v1/admin/audit-logs?entityId={id}"); Assert.DoesNotContain("Synthetic internal investigation", audit);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task AdminMvp_additive_upgrade_preserves_customer_money_and_refuses_destructive_down()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            await CustomerMvpBuy(x.Customer, offer.Id, 2);
            await using var previous = await fixture.CreateScenarioAsync("20261204165938_CustomerMvpFoundation"); await CopyCompatibleMigrationSeed(x.Database.Connection, previous.Connection);
            await using var db = new MarketplaceDb(new DbContextOptionsBuilder<MarketplaceDb>().UseNpgsql(previous.Connection).Options);
            const string proof = "SELECT md5(string_agg(jsonb_build_array(\"Id\",\"Quantity\",\"MaximumAmountMinor\",\"FinalAmountMinor\",\"State\",\"CapturedAtUtc\")::text,',' ORDER BY \"Id\")) AS \"Value\" FROM payment_orders";
            var before = await db.Database.SqlQueryRaw<string>(proof).SingleAsync(); await db.Database.MigrateAsync(); Assert.Equal(before, await db.Database.SqlQueryRaw<string>(proof).SingleAsync());
            Assert.False(db.Database.HasPendingModelChanges()); Assert.Empty(await db.SupportResponses.ToArrayAsync()); Assert.All(await db.Products.ToArrayAsync(), p => { Assert.False(p.AdminSaleBlocked); Assert.Equal(0, p.AdminModerationVersion); });
            var latest = (await db.Database.GetAppliedMigrationsAsync()).Last(); Assert.Contains("AdminMvpFoundation", latest); Assert.Throws<NotSupportedException>(() => db.GetService<IMigrator>().GenerateScript(latest, "20261204165938_CustomerMvpFoundation"));
        } finally { await DisposeSellerMvp(x); }
    }
}
