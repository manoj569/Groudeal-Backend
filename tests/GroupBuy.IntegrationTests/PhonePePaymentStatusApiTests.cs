using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Payment_status_is_owner_scoped_and_not_cached(bool instant)
    {
        var x = await Setup(10, true, disableWorker: true);
        using var f = x.Factory;
        using var admin = x.Admin;
        using var seller = x.Seller;
        using var customer = x.Customer;
        using var guest = f.CreateClient();
        using var other = f.CreateClient();
        await Login(other, await Register(other, "status-other"));
        Guid id;
        if (instant)
        {
            id = Guid.NewGuid();
            await using var scope = f.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var campaign = await db.Campaigns.SingleAsync(c => c.Id == x.Campaign);
            var now = DateTimeOffset.UtcNow;
            db.InstantOrders.Add(new InstantOrder
            {
                Id = id, CustomerId = x.CustomerId, SellerId = campaign.SellerId,
                ProductVariantId = campaign.ProductVariantId, SellerLocationId = campaign.SellerLocationId,
                Quantity = 1, UnitPriceSnapshot = 100, TotalAmount = 100, Currency = "INR",
                IdempotencyKey = $"status-{id:N}", Status = InstantOrderStatus.PendingPayment,
                CreatedAt = now, UpdatedAt = now, ExpiresAtUtc = now.AddMinutes(10)
            });
            await db.SaveChangesAsync();
        }
        else
        {
            var order = await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync(
                "/api/v1/mvp/customer/orders", Checkout(x.Campaign, 1)));
            id = order.Id;
        }
        var prefix = instant ? "/api/v1/me/instant-orders" : "/api/v1/mvp/customer/orders";
        var path = $"{prefix}/{id}/payment-status";
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await customer.GetAsync($"{prefix}/{Guid.NewGuid()}/payment-status")).StatusCode);
        using var response = await customer.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore == true);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(id, body.RootElement.GetProperty("id").GetGuid());
        Assert.True(body.RootElement.TryGetProperty(instant ? "status" : "state", out _));
        Assert.False(body.RootElement.TryGetProperty("checkoutUrl", out _));
        Assert.False(body.RootElement.TryGetProperty("providerOrderId", out _));
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            if (instant)
                await db.InstantOrders.Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, InstantOrderStatus.Paid).SetProperty(o => o.PaidAtUtc, DateTimeOffset.UtcNow));
            else
                await db.PaymentOrders.Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.State, PaymentState.Failed));
        }
        using var updated = JsonDocument.Parse(await customer.GetStringAsync(path));
        Assert.Equal(instant ? "Paid" : "Failed", updated.RootElement.GetProperty(instant ? "status" : "state").GetString());
    }
}
