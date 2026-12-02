using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task Screens21To30_failed_setup_stops_its_owned_host()
    {
        await using var isolated = await fixture.CreateScenarioAsync();
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new BackendTests(isolated).Setup(
            disableWorker: true, onStarted: factory =>
            {
                factory.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopped.Register(() => stopped.TrySetResult());
                throw new InvalidOperationException("Synthetic setup failure.");
            }));
        Assert.Equal("Synthetic setup failure.", error.Message);
        Assert.True(stopped.Task.IsCompletedSuccessfully, "Failed setup must stop its host before returning the original failure.");
    }

    [Theory]
    [InlineData("qr")]
    [InlineData("code")]
    [InlineData("concurrent")]
    [InlineData("wrong-seller")]
    [InlineData("wrong-customer")]
    [InlineData("expired-pass")]
    [InlineData("lockout")]
    [InlineData("regenerate")]
    [InlineData("unpaid")]
    [InlineData("cancelled")]
    [InlineData("refunded")]
    [InlineData("refund-pending")]
    [InlineData("completed")]
    [InlineData("not-ready")]
    public async Task Screens21To30_instant_pickup_is_owned_secure_and_atomic(string scenario)
    {
        await using var isolated = await fixture.CreateScenarioAsync();
        var x = await new BackendTests(isolated).Setup(disableWorker: true);
        using var f = x.Factory; using var customer = x.Customer; using var seller = x.Seller; using var admin = x.Admin;
        var id = Guid.NewGuid();
        Guid variant;
        decimal stock;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var campaign = await db.Campaigns.SingleAsync(c => c.Id == x.Campaign);
            variant = campaign.ProductVariantId;
            stock = await db.Inventories.Where(i => i.ProductVariantId == variant).Select(i => i.AvailableQuantity).SingleAsync();
            db.InstantOrders.Add(new InstantOrder { Id = id, CustomerId = x.CustomerId, SellerId = campaign.SellerId,
                ProductVariantId = variant, SellerLocationId = campaign.SellerLocationId, Quantity = 1,
                UnitPriceSnapshot = 100, TotalAmount = 100, IdempotencyKey = id.ToString(), ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(10),
                PaidAtUtc = scenario == "unpaid" ? null : DateTimeOffset.UtcNow,
                Status = scenario switch { "unpaid" => InstantOrderStatus.PendingPayment, "cancelled" => InstantOrderStatus.Cancelled,
                    "refunded" => InstantOrderStatus.Refunded, "refund-pending" => InstantOrderStatus.RefundPending,
                    "completed" => InstantOrderStatus.Completed, _ => InstantOrderStatus.Paid } });
            await db.SaveChangesAsync();
        }
        var owned = await Read<InstantOrderResponse>(await customer.GetAsync($"/api/v1/me/instant-orders/{id}"));
        Assert.NotNull(owned.Display); Assert.Equal("Wheat", owned.Display.ProductName);
        Assert.Equal("SellerPickup", owned.FulfillmentMethod);
        Assert.False(owned.CanRequestPickupPass);
        var body = await (await customer.GetAsync($"/api/v1/me/instant-orders/{id}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("pickupTokenHash", body); Assert.DoesNotContain("pickupCodeHash", body);
        var issueUrl = $"/api/v1/me/instant-orders/{id}/pickup-pass";
        var redeemUrl = $"/api/v1/seller/instant-orders/{id}/redeem";
        if (scenario is "unpaid" or "cancelled" or "refunded" or "refund-pending" or "completed" or "not-ready")
        {
            Assert.Equal(HttpStatusCode.Conflict, (await customer.PostAsync(issueUrl, null)).StatusCode);
            if (scenario != "not-ready") Assert.Equal(HttpStatusCode.Conflict,
                (await seller.PostAsync($"/api/v1/seller/instant-orders/{id}/ready", null)).StatusCode);
            if (scenario == "unpaid")
            {
                var payment = await Read<InstantPaymentStatus>(await customer.GetAsync($"/api/v1/me/instant-orders/{id}/payment-status"));
                Assert.Equal(InstantOrderStatus.PendingPayment, payment.Status); Assert.False(payment.CanRetry);
                var cancels = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => customer.PostAsync($"/api/v1/me/instant-orders/{id}/cancel", null)));
                Assert.All(cancels, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
                var history = await Read<PageResponse<InstantOrderResponse>>(await customer.GetAsync("/api/v1/me/instant-orders?status=Cancelled"));
                Assert.Single(history.Items); Assert.Equal(id, history.Items[0].Id);
                await using var scope = f.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                Assert.Equal(stock, await db.Inventories.Where(i => i.ProductVariantId == variant).Select(i => i.AvailableQuantity).SingleAsync());
                Assert.Equal(1, await db.Notifications.CountAsync(n => n.EntityId == id && n.Type == NotificationType.InstantOrderCancelled));
            }
            return;
        }
        var ready = await Read<InstantOrderResponse>(await seller.PostAsync($"/api/v1/seller/instant-orders/{id}/ready", null));
        Assert.NotNull(ready.ReadyAtUtc);
        var persistedReady = await Read<InstantOrderResponse>(await customer.GetAsync($"/api/v1/me/instant-orders/{id}"));
        var sellerOrders = await Read<PageResponse<InstantOrderResponse>>(await seller.GetAsync("/api/v1/seller/instant-orders"));
        Assert.Single(sellerOrders.Items); Assert.Equal(id, sellerOrders.Items[0].Id);
        var readyReplay = await Read<InstantOrderResponse>(await seller.PostAsync($"/api/v1/seller/instant-orders/{id}/ready", null));
        Assert.Equal(persistedReady.ReadyAtUtc, readyReplay.ReadyAtUtc);
        if (scenario == "wrong-customer")
        {
            using var other = f.CreateClient(); var u = await Register(other, "other"); await Login(other, u);
            foreach (var path in new[] { $"/api/v1/me/instant-orders/{id}", $"/api/v1/me/instant-orders/{id}/payment-status", $"/api/v1/me/instant-orders/{id}/refunds" })
                Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync(issueUrl, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"/api/v1/me/instant-orders/{id}/cancel", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await customer.PostAsJsonAsync(redeemUrl, new SecretRequest(new string('A', 64)))).StatusCode);
            return;
        }
        var response = await customer.PostAsync(issueUrl, null);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var pass = await Read<FulfillmentPass>(response);
        Assert.Equal(64, pass.OpaqueToken.Length); Assert.Matches("^[0-9]{6}$", pass.BackupCode);
        var coolingDown = await Read<InstantOrderResponse>(await customer.GetAsync($"/api/v1/me/instant-orders/{id}"));
        Assert.False(coolingDown.CanRequestPickupPass); Assert.NotNull(coolingDown.PassRequestAvailableAtUtc);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await customer.PostAsync(issueUrl, null)).StatusCode);
        if (scenario == "wrong-seller")
        {
            using var other = f.CreateClient(); var u = await Register(other, "wrong-seller"); await Role(f, u.Id, "Seller"); await Login(other, u);
            Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(redeemUrl, new SecretRequest(pass.OpaqueToken))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"/api/v1/seller/instant-orders/{id}/ready", null)).StatusCode);
            return;
        }
        if (scenario == "expired-pass")
        {
            await using var scope = f.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            await db.InstantOrders.Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.PickupExpiresAtUtc, DateTimeOffset.UtcNow.AddSeconds(-1)));
            Assert.Equal(HttpStatusCode.BadRequest, (await seller.PostAsJsonAsync(redeemUrl, new SecretRequest(pass.OpaqueToken))).StatusCode);
            return;
        }
        if (scenario == "lockout")
        {
            for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.BadRequest,
                (await seller.PostAsJsonAsync(redeemUrl, new SecretRequest(new string('0', 64)))).StatusCode);
            Assert.Equal(HttpStatusCode.TooManyRequests, (await seller.PostAsJsonAsync(redeemUrl, new SecretRequest(pass.OpaqueToken))).StatusCode);
            Assert.Equal(HttpStatusCode.TooManyRequests, (await customer.PostAsync(issueUrl, null)).StatusCode);
            return;
        }
        if (scenario == "regenerate")
        {
            await using var scope = f.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            await db.InstantOrders.Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.PickupIssuedAtUtc, DateTimeOffset.UtcNow.AddMinutes(-2)));
            var replacement = await Read<FulfillmentPass>(await customer.PostAsync(issueUrl, null));
            Assert.Equal(HttpStatusCode.BadRequest, (await seller.PostAsJsonAsync(redeemUrl, new SecretRequest(pass.OpaqueToken))).StatusCode);
            pass = replacement;
        }
        var secret = scenario == "code" ? pass.BackupCode : pass.OpaqueToken;
        if (scenario == "concurrent")
        {
            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => seller.PostAsJsonAsync(redeemUrl, new SecretRequest(secret))));
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Equal(3, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        }
        else Assert.Equal(InstantOrderStatus.Completed, (await Read<InstantOrderResponse>(await seller.PostAsJsonAsync(redeemUrl, new SecretRequest(secret)))).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await seller.PostAsJsonAsync(redeemUrl, new SecretRequest(secret))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await customer.PostAsync(issueUrl, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await customer.PostAsync($"/api/v1/me/instant-orders/{id}/cancel", null)).StatusCode);
        var completed = await Read<InstantOrderResponse>(await customer.GetAsync($"/api/v1/me/instant-orders/{id}"));
        Assert.NotNull(completed.CompletedAtUtc);
        await using var final = f.Services.CreateAsyncScope(); var finalDb = final.ServiceProvider.GetRequiredService<MarketplaceDb>();
        Assert.Equal(stock - 1, await finalDb.Inventories.Where(i => i.ProductVariantId == variant).Select(i => i.AvailableQuantity).SingleAsync());
        Assert.Equal(1, await finalDb.Notifications.CountAsync(n => n.EntityId == id && n.Type == NotificationType.InstantPickupReady));
        Assert.Equal(1, await finalDb.Notifications.CountAsync(n => n.EntityId == id && n.Type == NotificationType.InstantPickupCompleted));
        Assert.Null((await finalDb.InstantOrders.SingleAsync(o => o.Id == id)).PickupCodeHash);
    }

    [Fact]
    public async Task Screens21To30_notifications_bulk_read_is_owned_and_idempotent()
    {
        await using var isolated = await fixture.CreateScenarioAsync();
        using var f = new ApiFactory(isolated.Connection, disableWorker: true);
        using var a = f.CreateClient(); using var b = f.CreateClient();
        var openApi = await Read<JsonElement>(await a.GetAsync("/openapi/v1.json"));
        var paths = openApi.GetProperty("paths");
        foreach (var route in new[] { "/api/v1/me/instant-orders/{id}/pickup-pass", "/api/v1/me/instant-orders/{id}/refunds",
            "/api/v1/seller/instant-orders/{id}/ready", "/api/v1/seller/instant-orders/{id}/redeem",
            "/api/v1/me/notifications/unread-count", "/api/v1/me/notifications/read-all" })
            Assert.True(paths.TryGetProperty(route, out _), route);
        Assert.Contains("canRequestPickupPass", openApi.GetRawText());
        Assert.DoesNotContain("pickupTokenHash", openApi.GetRawText());
        Assert.DoesNotContain("pickupCodeHash", openApi.GetRawText());
        var ua = await Register(a, "notifications-a"); await Login(a, ua);
        var ub = await Register(b, "notifications-b"); await Login(b, ub);
        Guid otherId;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var other = new InternalNotification { RecipientUserId = ub.Id, EntityId = Guid.NewGuid(), Type = NotificationType.InstantPickupReady, DeduplicationKey = Guid.NewGuid().ToString(), CreatedAtUtc = DateTimeOffset.UtcNow };
            otherId = other.Id;
            db.Notifications.Add(other);
            db.Notifications.Add(new() { RecipientUserId = ua.Id, EntityId = Guid.NewGuid(), Type = NotificationType.InstantPaymentCaptured, DeduplicationKey = Guid.NewGuid().ToString(), CreatedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        Assert.Equal(1, (await a.GetFromJsonAsync<JsonElement>("/api/v1/me/notifications/unread-count")).GetProperty("count").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await a.PostAsync($"/api/v1/me/notifications/{otherId}/read", null)).StatusCode);
        Assert.Equal(1, (await Read<JsonElement>(await a.PostAsync("/api/v1/me/notifications/read-all", null))).GetProperty("updated").GetInt32());
        Assert.Equal(0, (await Read<JsonElement>(await a.PostAsync("/api/v1/me/notifications/read-all", null))).GetProperty("updated").GetInt32());
        Assert.Equal(1, (await b.GetFromJsonAsync<JsonElement>("/api/v1/me/notifications/unread-count")).GetProperty("count").GetInt32());
        var feed = await Read<PageResponse<NotificationResponse>>(await a.GetAsync("/api/v1/me/notifications/"));
        Assert.Single(feed.Items); Assert.NotNull(feed.Items[0].ReadAtUtc); Assert.Equal("InstantOrder", feed.Items[0].ResourceType);
    }

    [Fact]
    public async Task Screens21To30_support_tickets_validate_input_and_customer_ownership()
    {
        await using var isolated = await fixture.CreateScenarioAsync();
        using var f = new ApiFactory(isolated.Connection, disableWorker: true);
        using var a = f.CreateClient(); using var b = f.CreateClient();
        var ua = await Register(a, "support-a"); await Login(a, ua);
        var ub = await Register(b, "support-b"); await Login(b, ub);
        var ticket = await Read<SupportTicketResponse>(await a.PostAsJsonAsync("/api/v1/me/support-tickets",
            new CreateSupportTicketRequest("General", "Order question", "Please clarify my order status.")));
        Assert.Equal(SupportTicketStatus.Open, ticket.Status);
        Assert.Equal(ticket.Id, (await Read<SupportTicketResponse>(await a.GetAsync($"/api/v1/me/support-tickets/{ticket.Id}"))).Id);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/v1/me/support-tickets/{ticket.Id}")).StatusCode);
        Assert.Empty((await Read<PageResponse<SupportTicketResponse>>(await b.GetAsync("/api/v1/me/support-tickets"))).Items);
        Assert.Single((await Read<PageResponse<SupportTicketResponse>>(await a.GetAsync("/api/v1/me/support-tickets?page=1&pageSize=1"))).Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/v1/me/support-tickets", new CreateSupportTicketRequest("General", " ", "Message"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/v1/me/support-tickets", new CreateSupportTicketRequest("General", "Subject", new string('x', 2001)))).StatusCode);
    }
}
