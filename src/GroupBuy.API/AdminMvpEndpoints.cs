using System.Security.Claims;
using GroupBuy.Application;
using GroupBuy.Infrastructure;

namespace GroupBuy.API;

public static class AdminMvpEndpoints
{
    private static Actor A(HttpContext c) => new(Guid.Parse(c.User.FindFirstValue("sub")!), c.User.IsInRole("Admin"), c.TraceIdentifier);
    public static void MapAdminMvp(this WebApplication app)
    {
        var root = app.MapGroup("/api/v1/admin-mvp").WithTags("Admin MVP Phase 1").RequireAuthorization("Admin").RequireRateLimiting("admin");
        root.AddEndpointFilter(async (context, next) => {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            context.HttpContext.Response.Headers["Referrer-Policy"] = "no-referrer";
            var result = await next(context); var replay = context.HttpContext.RequestServices.GetRequiredService<Marketplace>().CommercialCommandReplayed;
            if (replay.HasValue) context.HttpContext.Response.Headers["Idempotency-Replayed"] = replay.Value ? "true" : "false";
            return result;
        });
        root.MapGet("/capabilities", (HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpCapabilities(A(c), ct));
        root.MapGet("/dashboard", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpDashboard(A(c), f, ct));
        root.MapGet("/sellers", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpSellers(A(c), f, ct));
        root.MapGet("/sellers/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpSeller(A(c), id, ct));
        root.MapGet("/sellers/{id:guid}/verification", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.SellerMvpVerificationPackage(A(c), id, ct));
        root.MapPost("/sellers/{id:guid}/review", (Guid id, SellerShopReviewRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.ReviewSellerMvpShop(A(c), id, r, ct));
        root.MapPost("/sellers/{id:guid}/request-verification", (Guid id, AdminReasonRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminRequestSellerVerification(A(c), id, r, ct));
        root.MapGet("/sellers/{id:guid}/activations", (Guid id, int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) => s.SellerActivationHistory(A(c), new(page ?? 1, pageSize ?? 20), id, ct));
        root.MapPost("/sellers/{id:guid}/activations", (Guid id, SellerActivationGrantRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.GrantSellerActivation(A(c), id, r, ct));
        root.MapGet("/customers", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpCustomers(A(c), f, ct));
        root.MapGet("/customers/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpCustomer(A(c), id, ct));
        root.MapPost("/customers/{id:guid}/status", (Guid id, AdminAccountRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminCustomerStatus(A(c), id, r, ct));
        root.MapGet("/products", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpProducts(A(c), f, ct));
        root.MapGet("/products/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpProduct(A(c), id, ct));
        root.MapPost("/products/{id:guid}/moderation", (Guid id, AdminProductModerationRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminModerateProduct(A(c), id, r, ct));
        root.MapPost("/categories/{id:guid}/visibility", (Guid id, AdminCategoryVisibilityRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminCategoryVisibility(A(c), id, r, ct));
        root.MapGet("/groups", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpGroups(A(c), f, ct));
        root.MapGet("/groups/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpGroup(A(c), id, ct));
        root.MapGet("/orders", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpOrders(A(c), f, ct));
        root.MapGet("/orders/{source}/{id:guid}", (SellerMvpOrderSource source, Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpOrder(A(c), source, id, ct));
        root.MapGet("/inventory", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpInventory(A(c), f, ct));
        root.MapGet("/inventory/{id:guid}/movements", (Guid id, [AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpInventoryMovements(A(c), id, f, ct));
        root.MapGet("/payments", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpPayments(A(c), f, ct));
        root.MapGet("/payments/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpPayment(A(c), id, ct));
        root.MapGet("/refunds", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpRefunds(A(c), f, ct));
        root.MapGet("/settlements", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpSettlements(A(c), f, ct));
        root.MapGet("/pickups", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpPickups(A(c), f, ct));
        root.MapGet("/instant-pickups", ([AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpInstantPickups(A(c), f, ct));
        root.MapGet("/support/{source}", (string source, [AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpSupport(A(c), source, f, ct));
        root.MapGet("/support/{source}/{id:guid}", (string source, Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpSupportDetail(A(c), source, id, ct));
        root.MapGet("/support/{source}/{id:guid}/responses", (string source, Guid id, int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) => s.SupportResponsesFor(A(c), source, id, new(page ?? 1, pageSize ?? 20), true, ct));
        root.MapPost("/support/{source}/{id:guid}/responses", (string source, Guid id, AdminSupportResponseRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminRespondSupport(A(c), source, id, r, ct));
        root.MapGet("/configuration", (HttpContext c, Marketplace s, CancellationToken ct) => s.SellerMvpConfiguration(A(c), ct));
        root.MapPut("/configuration", (SellerActivationSettingsRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SetSellerMvpConfiguration(A(c), r, ct));
        root.MapPut("/features/{key}", (string key, SellerFeatureRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpFeature(A(c), key, r, ct));
        root.MapGet("/reports/{dimension}", (string dimension, [AsParameters] AdminMvpFilter f, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminMvpPerformance(A(c), dimension, f, ct));
        var owner = app.MapGroup("/api/v1/me/support-history").RequireAuthorization().RequireRateLimiting("customer-auth");
        owner.AddEndpointFilter(async (context, next) => { context.HttpContext.Response.Headers.CacheControl = "no-store"; context.HttpContext.Response.Headers["Referrer-Policy"] = "no-referrer"; return await next(context); });
        owner.MapGet("/{source}/{id:guid}/responses", (string source, Guid id, int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) => s.SupportResponsesFor(A(c), source, id, new(page ?? 1, pageSize ?? 20), false, ct));
    }
}
