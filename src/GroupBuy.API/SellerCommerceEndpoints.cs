using System.Security.Claims;
using GroupBuy.Application;

namespace GroupBuy.API;

public static class SellerCommerceEndpoints
{
    public static void MapSellerCommerce(this WebApplication app)
    {
        app.MapGet("/api/v1/storefronts/{sellerId:guid}", (Guid sellerId, string? postalCode, string? serviceArea,
            Guid? categoryId, string? search, decimal? minPrice, decimal? maxPrice, string? sort, bool? inStockOnly,
            int? page, int? pageSize, ISellerCommerce service, CancellationToken ct) =>
            service.Storefront(sellerId, new(page ?? 1, pageSize ?? 20), ct,
                new(postalCode, serviceArea, categoryId, search, minPrice, maxPrice, sort, sellerId, inStockOnly ?? false))).WithTags("Storefronts");
        app.MapGet("/api/v1/seller/commerce", (HttpContext c, ISellerCommerce service, CancellationToken ct) =>
            service.Overview(new Actor(Guid.Parse(c.User.FindFirstValue("sub")!), c.User.IsInRole("Admin"), c.TraceIdentifier), ct))
            .RequireAuthorization("Seller").RequireRateLimiting("customer-auth").WithTags("Seller commerce");
    }
}
