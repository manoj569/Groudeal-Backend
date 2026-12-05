using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task CustomerMvp_support_reuses_tickets_and_rejects_foreign_order_and_database_reassignment()
    {
        var (x, _, offer) = await CustomerMvpSetup(); try
        {
            var order = await CustomerMvpBuy(x.Customer, offer.Id, 6);
            var request = new CustomerSupportRequest("owned-quality-ticket", "Quality", "Actual order question", "Synthetic quality question", SellerMvpOrderSource.GroupBuy, order.Id);
            var ticket = await Read<SupportTicketResponse>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/support-tickets", request));
            Assert.Equal(order.Id, ticket.OrderId); Assert.Equal(ticket.Id, (await Read<SupportTicketResponse>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/support-tickets", request))).Id);
            Assert.Equal(ticket.Id, (await Read<SupportTicketResponse>(await x.Customer.GetAsync($"/api/v1/me/support-tickets/{ticket.Id}"))).Id);
            Assert.Equal(HttpStatusCode.NotFound, (await x.Seller.GetAsync($"/api/v1/me/support-tickets/{ticket.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await x.Seller.PostAsJsonAsync("/api/v1/customer-mvp/me/support-tickets", request with { IdempotencyKey = "foreign-order-ticket" })).StatusCode);
            var other = await Read<UserResponse>(await x.Seller.GetAsync("/api/v1/auth/me"));
            await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE support_tickets SET \"CustomerId\"={other.Id} WHERE \"Id\"={ticket.Id}")); Assert.Equal("23514", error.SqlState);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_password_reset_requires_recent_verified_session_and_revokes_previous_tokens()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            var request = new CustomerPasswordResetRequest("Recovered!Password456");
            Assert.Equal(HttpStatusCode.Forbidden, (await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/reset-password", request)).StatusCode);
            var user = await Read<UserResponse>(await x.Customer.GetAsync("/api/v1/auth/me")); TokenResponse verified;
            await using (var scope = x.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>(); var manager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityAccount>>();
                var account = await manager.FindByIdAsync(user.Id.ToString()); account!.EmailConfirmed = true; Assert.True((await manager.UpdateAsync(account)).Succeeded);
                verified = await SecurityTokens.Issue(account, manager, scope.ServiceProvider.GetRequiredService<IConfiguration>(), TimeProvider.System, false, "otp");
            }
            using var recovery = x.Factory.CreateClient(); recovery.DefaultRequestHeaders.Authorization = new("Bearer", verified.AccessToken);
            Assert.Equal(HttpStatusCode.NoContent, (await recovery.PostAsJsonAsync("/api/v1/customer-mvp/me/reset-password", request)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await x.Customer.GetAsync("/api/v1/customer-mvp/me/preferences")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await recovery.PostAsJsonAsync("/api/v1/customer-mvp/me/reset-password", request)).StatusCode);
            using var login = x.Factory.CreateClient();
            Assert.Equal(HttpStatusCode.OK, (await login.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(user.Email!, request.NewPassword))).StatusCode);
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_additive_upgrade_preserves_seller_financial_records_and_refuses_destructive_down()
    {
        var (x, _, _) = await CustomerMvpSetup(); try
        {
            await using var previous = await fixture.CreateScenarioAsync("20261203215000_SellerMvpIntegrity");
            await CopyCompatibleMigrationSeed(x.Database.Connection, previous.Connection);
            await using var db = new MarketplaceDb(new DbContextOptionsBuilder<MarketplaceDb>().UseNpgsql(previous.Connection).Options);
            const string proof = "SELECT md5(string_agg(jsonb_build_array(\"Id\",\"SellerId\",\"GroupUnitPrice\",\"TargetQuantity\",\"ReservedQuantity\",\"CommittedQuantity\",\"Status\")::text,',' ORDER BY \"Id\")) AS \"Value\" FROM group_buy_campaigns";
            var before = await db.Database.SqlQueryRaw<string>(proof).SingleAsync();
            await db.Database.MigrateAsync(); Assert.Equal(before, await db.Database.SqlQueryRaw<string>(proof).SingleAsync());
            Assert.False(db.Database.HasPendingModelChanges()); Assert.Empty(await db.CustomerPreferences.ToArrayAsync());
            Assert.Throws<NotSupportedException>(() => db.GetService<IMigrator>().GenerateScript("20261204165938_CustomerMvpFoundation", "20261203215000_SellerMvpIntegrity"));
        } finally { await DisposeSellerMvp(x); }
    }
    [Fact]
    public async Task CustomerMvp_share_links_are_permanent_truthful_and_never_contain_private_receipt_secrets()
    {
        var (x, clock, offer) = await CustomerMvpSetup(); try
        {
            var config = x.Factory.Services.GetRequiredService<IConfiguration>(); config["SellerMvp:PublicFrontendOrigin"] = "https://customer.example.invalid";
            var receipt = await MvpCounter(x, 1, offer.Id);
            using var anonymous = x.Factory.CreateClient();
            var before = await anonymous.GetStringAsync($"/api/v1/customer-mvp/share?sellerId={x.SellerId}&groupId={offer.Id}");
            Assert.Contains("?groupId=", before); Assert.DoesNotContain(receipt.GuestReceiptToken!, before);
            clock.Offset = TimeSpan.FromHours(25);
            var shop = await Read<CustomerShopView>(await anonymous.GetAsync($"/api/v1/customer-mvp/shops/{x.SellerId}")); Assert.False(shop.Shop.CanReceiveNewPurchases); Assert.Empty(shop.Products.Items);
            var after = await anonymous.GetStringAsync($"/api/v1/customer-mvp/share?sellerId={x.SellerId}&groupId={offer.Id}"); Assert.Contains("ExpiredAwaitingFinalization", after); Assert.DoesNotContain(receipt.GuestReceiptToken!, after);
        } finally { await DisposeSellerMvp(x); }
    }
}
