using System.Security.Claims;
using GroupBuy.Application;
using GroupBuy.Infrastructure;

namespace GroupBuy.API;

public sealed record InstantPriceRequest(decimal? UnitPrice);

public static class InstantPricingEndpoints
{
    public static void MapInstantPricing(this WebApplication app)
    {
        app.MapPut("/api/v1/seller/variants/{id:guid}/instant-price", (Guid id, InstantPriceRequest request, HttpContext c, Marketplace service, CancellationToken ct) =>
            service.SetInstantPrice(new Actor(Guid.Parse(c.User.FindFirstValue("sub")!), c.User.IsInRole("Admin"), c.TraceIdentifier), id, request.UnitPrice, ct))
            .RequireAuthorization("Seller").RequireRateLimiting("customer-auth");
        app.MapGet("/api/v1/variants/{id:guid}/instant-offer", (Guid id, Marketplace service, CancellationToken ct) => service.InstantOffer(id, ct));
    }
}
