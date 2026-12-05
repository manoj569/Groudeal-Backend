using System.Net;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task Sprint1_commerce_zero_rates_ignore_legacy_configuration_and_preserve_authorization()
    {
        var x = await Setup(setupOverrides: new Dictionary<string, string?> {
            ["Commerce:Commission:RetailInstant"] = "2", ["Commerce:Commission:RetailGroup"] = "3",
            ["Commerce:Commission:WholesaleInstant"] = "0.5", ["Commerce:Commission:WholesaleGroup"] = "1" });
        using var f = x.Factory; using var seller = x.Seller; using var admin = x.Admin; using var customer = x.Customer;
        using var guest = f.CreateClient();
        const string route = "/api/v1/seller/commerce";
        var response = await Read<SellerCommerceOverview>(await seller.GetAsync(route));
        static void Zero(SellerCommerceOverview r)
        {
            Assert.Equal(0m, r.RetailInstantCommissionPercent); Assert.Equal(0m, r.RetailGroupCommissionPercent);
            Assert.Equal(0m, r.WholesaleInstantCommissionPercent); Assert.Equal(0m, r.WholesaleGroupCommissionPercent);
            Assert.False(r.WholesaleTransactionsEnabled);
        }
        Zero(response); Assert.Equal("Retail", response.Marketplace); Assert.NotNull(response.StorefrontPath);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync(route)).StatusCode);
        await using var scope = f.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        await db.Sellers.Where(s => s.Id == response.SellerId).ExecuteUpdateAsync(u => u.SetProperty(s => s.TradeType, SellerTradeType.Wholesaler));
        var wholesale = await Read<SellerCommerceOverview>(await seller.GetAsync(route));
        Zero(wholesale); Assert.Equal("Wholesale", wholesale.Marketplace); Assert.Null(wholesale.StorefrontPath);
        // The read does not create orders, charges, reservations, or inventory movements.
        Assert.False(await db.PaymentOrders.AnyAsync(o => o.CampaignId == x.Campaign));
    }
}
