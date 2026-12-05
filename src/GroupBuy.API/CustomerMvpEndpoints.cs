using System.Security.Claims;
using GroupBuy.Application;
using GroupBuy.Infrastructure;

namespace GroupBuy.API;

public sealed record CustomerBrowseQuery(int? Page = null, int? PageSize = null, string? Query = null,
    Guid? CategoryId = null, Guid? SellerId = null, Guid? VariantId = null, string? City = null,
    string? Locality = null, string? PostalCode = null, decimal? Latitude = null, decimal? Longitude = null,
    double? RadiusKm = null, string? Sort = null, string? Mode = null, bool? InStockOnly = null)
{
    public CustomerBrowseRequest ToRequest() => new() { Page = Page ?? 1, PageSize = PageSize ?? 20, Query = Query,
        CategoryId = CategoryId, SellerId = SellerId, VariantId = VariantId, City = City, Locality = Locality,
        PostalCode = PostalCode, Latitude = Latitude, Longitude = Longitude, RadiusKm = RadiusKm,
        Sort = Sort ?? "recent", Mode = Mode ?? "all", InStockOnly = InStockOnly ?? true };
}

public static class CustomerMvpEndpoints
{
    private static Actor Actor(HttpContext c) => new(Guid.Parse(c.User.FindFirstValue("sub")!), c.User.IsInRole("Admin"), c.TraceIdentifier);
    public static void MapCustomerMvp(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1/customer-mvp").WithTags("Customer MVP Phase 1").RequireRateLimiting("customer-auth");
        api.AddEndpointFilter(async (context, next) => { context.HttpContext.Response.Headers.CacheControl = "no-store"; context.HttpContext.Response.Headers["Referrer-Policy"] = "no-referrer"; return await next(context); });
        api.MapGet("/capabilities", (Marketplace s, CancellationToken ct) => s.CustomerMvpCapabilities(ct));
        api.MapGet("/share", (Guid sellerId, Guid? variantId, Guid? groupId, Marketplace s, CancellationToken ct) => s.CustomerShare(sellerId, variantId, groupId, ct));
        api.MapGet("/home", ([AsParameters] CustomerBrowseQuery r, Marketplace s, CancellationToken ct) => s.CustomerHome(r.ToRequest(), ct));
        api.MapGet("/products", ([AsParameters] CustomerBrowseQuery r, Marketplace s, CancellationToken ct) => s.CustomerProducts(r.ToRequest(), ct));
        api.MapGet("/products/{variantId:guid}", (Guid variantId, Marketplace s, CancellationToken ct) => s.CustomerProduct(variantId, ct));
        api.MapGet("/products/{variantId:guid}/groups", (Guid variantId, decimal? quantity, int? page, int? pageSize, Marketplace s, CancellationToken ct) => s.CustomerGroups(variantId, quantity, new(page ?? 1, pageSize ?? 20), ct));
        api.MapGet("/shops", ([AsParameters] CustomerBrowseQuery r, Marketplace s, CancellationToken ct) => s.CustomerShops(r.ToRequest(), ct));
        api.MapGet("/shops/{id:guid}", (Guid id, [AsParameters] CustomerBrowseQuery r, Marketplace s, CancellationToken ct) => s.CustomerShop(id, r.ToRequest(), ct));
        api.MapGet("/groups/{id:guid}", (Guid id, decimal? quantity, Marketplace s, CancellationToken ct) => s.CustomerGroup(id, quantity, ct));
        var me = api.MapGroup("/me").RequireAuthorization("Customer");
        me.MapGet("/preferences", (HttpContext c, Marketplace s, CancellationToken ct) => s.CustomerPreferences(Actor(c), ct));
        me.MapPost("/reset-password", async (CustomerPasswordResetRequest r, HttpContext c, Marketplace s, CancellationToken ct) =>
        {
            await s.ResetCustomerPassword(Actor(c), r, c.User.FindFirstValue("amr"), long.TryParse(c.User.FindFirstValue("nbf"), out var issued) ? issued : null,
                int.TryParse(c.User.FindFirstValue("ver"), out var version) ? version : null, ct);
            return Results.NoContent();
        }).RequireRateLimiting("customer-login");
        me.MapPut("/preferences", (CustomerPreferenceRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SaveCustomerPreferences(Actor(c), r, ct));
        me.MapPost("/groups", (CustomerCreateGroupRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.CreateCustomerGroup(Actor(c), r, ct)).RequireRateLimiting("checkout");
        me.MapPost("/groups/{id:guid}/quote", (Guid id, CheckoutQuoteRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.CustomerQuote(Actor(c), id, r, ct)).RequireRateLimiting("checkout");
        me.MapPost("/groups/{id:guid}/confirm", (Guid id, CheckoutConfirmRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.ConfirmCheckout(Actor(c), id, r, ct)).RequireRateLimiting("checkout");
        me.MapPost("/instant-checkout/preview", (CustomerInstantPreviewRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.PreviewCustomerInstant(Actor(c), r, ct));
        me.MapPost("/instant-orders", (CreateInstantOrderRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.CreateInstantOrder(Actor(c), r, ct)).RequireRateLimiting("checkout");
        me.MapGet("/orders", (int? page, int? pageSize, string? status, SellerMvpOrderSource? source, HttpContext c, Marketplace s, CancellationToken ct) => s.CustomerOrders(Actor(c), new(page ?? 1, pageSize ?? 20), status, source, ct));
        me.MapGet("/orders/{source}/{id:guid}", (SellerMvpOrderSource source, Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.CustomerOrder(Actor(c), source, id, ct));
        me.MapGet("/notifications", (int? page, int? pageSize, bool? unreadOnly, HttpContext c, Marketplace s, CancellationToken ct) => s.CustomerNotifications(Actor(c), new(page ?? 1, pageSize ?? 20), unreadOnly ?? false, ct));
        me.MapPost("/support-tickets", (CustomerSupportRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.CustomerSupport(Actor(c), r, ct));
    }
}
