using System.Security.Claims;
using GroupBuy.Application;

namespace GroupBuy.API;

public static class SellerCommerceEndpoints
{
    public static void MapSellerCommerce(this WebApplication app)
    {
        app.MapGet("/api/v1/storefronts/{sellerId:guid}", (Guid sellerId, [AsParameters] DiscoveryFilter filter, int? page, int? pageSize, ISellerCommerce service, CancellationToken ct) =>
            service.Storefront(sellerId, new(page ?? 1, pageSize ?? 20), ct,filter)).WithTags("Storefronts");
        app.MapGet("/api/v1/seller/commerce", (HttpContext c, ISellerCommerce service, CancellationToken ct) =>
            service.Overview(new Actor(Guid.Parse(c.User.FindFirstValue("sub")!), c.User.IsInRole("Admin"), c.TraceIdentifier), ct))
            .RequireAuthorization("Seller").RequireRateLimiting("customer-auth").WithTags("Seller commerce");
    }
}
