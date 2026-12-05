using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task CustomerFinal_default_scenario_isolates_unsolicited_worker_but_processes_expiry()
    {
        await using var isolated = await fixture.CreateScenarioAsync();
        var x = await new BackendTests(isolated).Setup();
        using var f = x.Factory; using var customer = x.Customer; using var seller = x.Seller; using var admin = x.Admin;
        Assert.DoesNotContain(f.Services.GetServices<IHostedService>(), service => service is GroupBuy.API.ExpiryWorker);
        using var controlled = new ApiFactory(isolated.Connection);
        using var controlledClient = controlled.CreateClient();
        Assert.DoesNotContain(controlled.Services.GetServices<IHostedService>(), service => service is GroupBuy.API.ExpiryWorker);
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            await db.Campaigns.Where(c => c.Id == x.Campaign).ExecuteUpdateAsync(s => s.SetProperty(c => c.ExpiresAtUtc, DateTimeOffset.UtcNow.AddSeconds(-1)));
            Assert.Equal(CampaignStatus.Open, await db.Campaigns.Where(c => c.Id == x.Campaign).Select(c => c.Status).SingleAsync());
            await scope.ServiceProvider.GetRequiredService<ICampaignExpiryProcessor>().Process(default);
        }
        await using var final = f.Services.CreateAsyncScope();
        Assert.Equal(CampaignStatus.Expired, await final.ServiceProvider.GetRequiredService<MarketplaceDb>().Campaigns.Where(c => c.Id == x.Campaign).Select(c => c.Status).SingleAsync());
    }

    [Fact]
    public async Task CustomerFinal_unpaid_instant_cancellation_releases_only_its_hold_once()
    {
        await using var isolated = await fixture.CreateScenarioAsync();
        var x = await new BackendTests(isolated).Setup(disableWorker: true);
        using var f = x.Factory; using var customer = x.Customer; using var seller = x.Seller; using var admin = x.Admin;
        f.Services.GetRequiredService<IConfiguration>()["Commerce:InstantCheckoutEnabled"] = "true";
        Guid variant, location;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var c = await scope.ServiceProvider.GetRequiredService<MarketplaceDb>().Campaigns.SingleAsync(c => c.Id == x.Campaign);
            variant = c.ProductVariantId; location = c.SellerLocationId;
        }
        var declared = (await Read<PageResponse<InventoryResponse>>(await seller.GetAsync("/api/v1/seller/inventory"))).Items.Single(i => i.VariantId == variant);
        _ = await Read<InventoryResponse>(await seller.PutAsJsonAsync($"/api/v1/seller/inventory/{variant}", new InventoryRequest(declared.AvailableQuantity + 4m, declared.Version)));
        Assert.True((await seller.PutAsJsonAsync($"/api/v1/seller/variants/{variant}/instant-price", new { unitPrice = 100m })).IsSuccessStatusCode);
        async Task<(decimal Physical, decimal Free, long Version)> Inventory()
        {
            await using var scope = f.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var physical = await db.Inventories.SingleAsync(i => i.ProductVariantId == variant);
            var offer = await scope.ServiceProvider.GetRequiredService<Marketplace>().InstantOffer(variant, CancellationToken.None);
            return (physical.AvailableQuantity, offer.AvailableQuantity, physical.Version);
        }
        var before = await Inventory();
        var order = await Read<InstantOrderResponse>(await customer.PostAsJsonAsync("/api/v1/instant-orders", new CreateInstantOrderRequest(variant, location, 2m, Guid.NewGuid().ToString("N"))));
        var held = await Inventory();
        Assert.Equal(before.Physical, held.Physical);
        Assert.Equal(before.Free - 2m, held.Free);
        var cancelled = await Read<InstantOrderResponse>(await customer.PostAsync($"/api/v1/me/instant-orders/{order.Id}/cancel", null));
        Assert.Equal(InstantOrderStatus.Cancelled, cancelled.Status); Assert.Null(cancelled.PaidAtUtc);
        var released = await Inventory();
        Assert.Equal(before, released);
        _ = await Read<InstantOrderResponse>(await customer.PostAsync($"/api/v1/me/instant-orders/{order.Id}/cancel", null));
        Assert.Equal(released, await Inventory());
        await using var final = f.Services.CreateAsyncScope();
        var database = final.ServiceProvider.GetRequiredService<MarketplaceDb>();
        Assert.Equal(1, await database.InstantOrders.CountAsync(o => o.Id == order.Id && o.Status == InstantOrderStatus.Cancelled));
        Assert.Equal(1, await database.AuditLogs.CountAsync(a => a.EntityId == order.Id && a.Action == "InstantOrderHoldReleased"));
        Assert.Empty(await database.PhonePePaymentLinks.Where(p => p.InstantOrderId == order.Id).ToListAsync());
    }

    [Fact]
    public async Task CustomerFinal_pickup_upgrade_preserves_previous_order_and_adds_safe_defaults()
    {
        await using var seed = await fixture.CreateScenarioAsync();
        var x = await new BackendTests(seed).Setup(disableWorker: true);
        using var f = x.Factory; using var customer = x.Customer; using var seller = x.Seller; using var admin = x.Admin;
        await using var isolated = await fixture.CreateScenarioAsync("20261128121142_AddCatalogImages");
        await using var sourceScope = f.Services.CreateAsyncScope();
        var source = sourceScope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var sourceCampaign = await source.Campaigns.SingleAsync(c => c.Id == x.Campaign);
        Assert.True((await seller.PutAsJsonAsync($"/api/v1/seller/variants/{sourceCampaign.ProductVariantId}/instant-price", new { unitPrice = 100m })).IsSuccessStatusCode);
        await CopyCompatibleMigrationSeed(seed.Connection, isolated.Connection);
        await using var db = new MarketplaceDb(new DbContextOptionsBuilder<MarketplaceDb>().UseNpgsql(isolated.Connection).Options);
        // Read fixture identities from the current-schema source. Querying the old
        // campaign through today's model would request columns added after this target.
        var campaign = sourceCampaign;
        var id = Guid.NewGuid(); var key = Guid.NewGuid().ToString("N");
        var at = DateTimeOffset.FromUnixTimeMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var expires = at.AddMinutes(10);
        // Previous-schema fixture only: current EF INSERT includes the eight not-yet-existing columns.
        // This is an unpaid, stock-covered order; no campaign/payment success is fabricated.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO instant_orders ("Id","CustomerId","SellerId","ProductVariantId","SellerLocationId","Quantity","UnitPriceSnapshot","TotalAmount","Currency","IdempotencyKey","Status","ExpiresAtUtc","CreatedAt","UpdatedAt")
            VALUES ({id},{x.CustomerId},{campaign.SellerId},{campaign.ProductVariantId},{campaign.SellerLocationId},1,100,100,'INR',{key},0,{expires},{at},{at})
            """);
        await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var order = await db.InstantOrders.AsNoTracking().SingleAsync(o => o.Id == id);
        Assert.Equal(x.CustomerId, order.CustomerId); Assert.Equal(key, order.IdempotencyKey);
        Assert.Equal(1m, order.Quantity); Assert.Equal(100m, order.TotalAmount); Assert.Equal(at, order.CreatedAt);
        Assert.Equal(InstantOrderStatus.PendingPayment, order.Status); Assert.Equal(expires, order.ExpiresAtUtc);
        Assert.Null(order.ReadyAtUtc); Assert.Null(order.PickupTokenHash); Assert.Null(order.PickupCodeHash);
        Assert.Null(order.PickupIssuedAtUtc); Assert.Null(order.PickupExpiresAtUtc); Assert.Null(order.PickupLockedUntilUtc);
        Assert.Equal(0, order.PickupCodeVersion); Assert.Equal(0, order.PickupFailedAttempts);
        var columns = await db.Database.SqlQueryRaw<string>("""
            SELECT column_name AS "Value" FROM information_schema.columns
            WHERE table_schema='public' AND table_name='instant_orders' AND column_name IN
            ('ReadyAtUtc','PickupTokenHash','PickupCodeHash','PickupCodeVersion','PickupIssuedAtUtc','PickupExpiresAtUtc','PickupFailedAttempts','PickupLockedUntilUtc')
            """).ToListAsync();
        Assert.Equal(8, columns.Count);
        using var upgraded = new ApiFactory(isolated.Connection);
        using var upgradedCustomer = upgraded.CreateClient();
        var identity = await db.UsersProfile.SingleAsync(u => u.Id == x.CustomerId);
        await Login(upgradedCustomer, new UserResponse(identity.Id, identity.Email!, identity.DisplayName, []));
        var owned = await Read<InstantOrderResponse>(await upgradedCustomer.GetAsync($"/api/v1/me/instant-orders/{id}"));
        Assert.Equal(id, owned.Id); Assert.False(owned.CanRequestPickupPass);
    }
}
