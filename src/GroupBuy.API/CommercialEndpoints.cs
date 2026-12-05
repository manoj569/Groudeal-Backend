using System.Security.Claims;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;

namespace GroupBuy.API;

public static class CommercialEndpoints
{
    private static void CommercialHeaders(RouteGroupBuilder group) => group.AddEndpointFilter(async (context,next) =>
    {
        context.HttpContext.Response.Headers.CacheControl="no-store";
        var result=await next(context);
        var replay=context.HttpContext.RequestServices.GetRequiredService<Marketplace>().CommercialCommandReplayed;
        if(replay.HasValue) context.HttpContext.Response.Headers["Idempotency-Replayed"]=replay.Value?"true":"false";
        return result;
    });
    private static Actor A(HttpContext c) => new(Guid.Parse(c.User.FindFirstValue("sub")!), c.User.IsInRole("Admin"), c.TraceIdentifier);
    private static PageRequest P(int? page, int? pageSize) => new(page ?? 1, pageSize ?? 20);
    public static void MapCommercial(this WebApplication app)
    {
        var catalog = app.MapGroup("/api/v1/commercial");
        catalog.MapGet("/capabilities", (Marketplace s) => s.CommercialCapabilities());
        catalog.MapGet("/products", (int? page, int? pageSize, Guid? categoryId, string? search, Marketplace s, CancellationToken ct) => s.CommercialProducts(P(page, pageSize), categoryId, search, ct));
        catalog.MapGet("/products/{id:guid}", (Guid id, Marketplace s, CancellationToken ct) => s.CommercialProduct(id, ct));

        var me = app.MapGroup("/api/v1/me/commercial-demands").RequireAuthorization("Customer").RequireRateLimiting("customer-auth");
        CommercialHeaders(me);
        me.MapPost("", (CommercialDraftRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.CreateCommercialDemand(A(c), r, ct));
        me.MapGet("", (int? page, int? pageSize, CommercialDemandState? state, HttpContext c, Marketplace s, CancellationToken ct) => s.MyCommercialDemands(A(c), P(page, pageSize), state, ct));
        me.MapGet("/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.GetCommercialDemand(A(c), id, ct));
        me.MapPatch("/{id:guid}", (Guid id, CommercialDraftRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.ReviseCommercialDemand(A(c), id, r, ct));
        me.MapPost("/{id:guid}/publish", (Guid id, CommercialCommand r, HttpContext c, Marketplace s, CancellationToken ct) => s.PublishCommercialDemand(A(c), id, r, ct));
        me.MapPost("/{id:guid}/cancel", (Guid id, CommercialCommand r, HttpContext c, Marketplace s, CancellationToken ct) => s.CancelCommercialDemand(A(c), id, r, ct));
        me.MapPost("/{id:guid}/request-quotes", (Guid id, CommercialQuoteRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.RequestCommercialQuotes(A(c), id, r, ct));
        me.MapGet("/{id:guid}/quotations", (Guid id, int? page, int? pageSize, CommercialQuoteSource? source, bool? eligibleOnly, string? sort, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialQuotations(A(c), id, P(page, pageSize), source, eligibleOnly, sort, ct));
        me.MapPost("/{id:guid}/quotations/{quotationId:guid}/select", (Guid id, Guid quotationId, CommercialSelectRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SelectCommercialQuotation(A(c), id, quotationId, r, ct));
        app.MapGet("/api/v1/me/commercial-quotation-revisions/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialQuotationRevision(A(c), id, ct)).RequireAuthorization("Customer").RequireRateLimiting("customer-auth");
        var orders = app.MapGroup("/api/v1/me/commercial-orders").RequireAuthorization("Customer").RequireRateLimiting("customer-auth");
        orders.MapGet("", (int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialOrders(A(c), false, P(page, pageSize), ct));
        orders.MapGet("/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.GetCommercialOrder(A(c), id, false, ct));

        var seller = app.MapGroup("/api/v1/seller/commercial").RequireAuthorization("Seller").RequireRateLimiting("customer-auth");
        CommercialHeaders(seller);
        seller.MapGet("/configuration", (HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialConfiguration(A(c), null, false, ct));
        seller.MapGet("/pricing-rules", (int? page, int? pageSize, Guid? variantId, bool? active, HttpContext c, Marketplace s, CancellationToken ct) => s.MyCommercialPricing(A(c), P(page, pageSize), variantId, active, ct));
        seller.MapGet("/pricing-rules/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.GetCommercialPricing(A(c), id, ct));
        seller.MapGet("/pricing-rules/{id:guid}/revisions", (Guid id, int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialPricingHistory(A(c),id,P(page,pageSize),ct));
        seller.MapPut("/pricing-rules/{id:guid}", (Guid id, CommercialPricingRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SaveCommercialPricing(A(c), id, r, ct));
        seller.MapPost("/pricing-rules/{id:guid}/revisions", (Guid id, CommercialPricingRevisionRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.ReviseCommercialPricing(A(c), id, r, ct));
        seller.MapPost("/pricing-rules/{id:guid}/state", (Guid id, CommercialStateRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SetCommercialPricingState(A(c), id, r, ct));
        seller.MapGet("/availability", (int? page, int? pageSize, Guid? variantId, Guid? locationId, HttpContext c, Marketplace s, CancellationToken ct) => s.MyCommercialWindows(A(c), P(page, pageSize), variantId, locationId, ct));
        seller.MapPut("/availability/{id:guid}", (Guid id, CommercialWindowRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SaveCommercialWindow(A(c), id, r, ct));
        seller.MapGet("/opportunities", (int? page, int? pageSize, Guid? categoryId, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialOpportunities(A(c), P(page, pageSize), categoryId, ct));
        seller.MapGet("/opportunities/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialOpportunity(A(c), id, ct));
        seller.MapPost("/opportunities/{id:guid}/quotations", (Guid id, CommercialManualRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SaveManualCommercialQuote(A(c), id, null, r, ct));
        seller.MapGet("/quotations", (int? page, int? pageSize, CommercialQuoteSource? source, HttpContext c, Marketplace s, CancellationToken ct) => s.SellerCommercialQuotations(A(c), P(page, pageSize), source, ct));
        seller.MapGet("/quotations/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.SellerCommercialQuotation(A(c), id, ct));
        seller.MapPost("/opportunities/{demandId:guid}/quotations/{id:guid}/revisions", (Guid demandId, Guid id, CommercialManualRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SaveManualCommercialQuote(A(c), demandId, id, r, ct));
        seller.MapPost("/quotations/{id:guid}/withdraw", (Guid id, CommercialCommand r, HttpContext c, Marketplace s, CancellationToken ct) => s.WithdrawCommercialQuote(A(c), id, r, ct));
        seller.MapGet("/orders", (int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialOrders(A(c), true, P(page, pageSize), ct));
        seller.MapGet("/orders/{id:guid}", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) => s.GetCommercialOrder(A(c), id, true, ct));
        seller.MapPost("/orders/{id:guid}/prepare", (Guid id, CommercialPrepareRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.PrepareCommercialOrder(A(c), id, r, ct));

        var admin = app.MapGroup("/api/v1/admin/commercial").RequireAuthorization("Admin").RequireRateLimiting("admin");
        CommercialHeaders(admin);
        admin.MapGet("/monitoring", (HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialMonitoring(A(c), ct));
        admin.MapGet("/demands", (int? page, int? pageSize, Guid? categoryId, string? serviceArea, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminCommercialDemands(A(c), P(page,pageSize), categoryId, serviceArea, ct));
        admin.MapGet("/demands/{id:guid}/activity", (Guid id, int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) => s.AdminCommercialActivity(A(c), id, P(page,pageSize), ct));
        admin.MapGet("/unfulfilled-reasons", (HttpContext c, Marketplace s, CancellationToken ct) => s.AdminCommercialReasons(A(c), ct));
        admin.MapGet("/configuration", (Guid? sellerId, HttpContext c, Marketplace s, CancellationToken ct) => s.CommercialConfiguration(A(c), sellerId, true, ct));
        admin.MapPut("/products/{id:guid}", (Guid id, CommercialDefinitionRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.CreateCommercialProduct(A(c), id, r, ct));
        admin.MapPost("/products/{id:guid}/state", (Guid id, CommercialStateRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.SetCommercialProductState(A(c), id, r, ct));
        admin.MapPost("/sellers/{id:guid}/activation", (Guid id, CommercialActivationRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.ActivateCommercialSeller(A(c), id, r, ct));
        admin.MapPost("/locations/{id:guid}/verification", (Guid id, CommercialVerificationRequest r, HttpContext c, Marketplace s, CancellationToken ct) => s.VerifyCommercialLocation(A(c), id, r, ct));
    }
}
