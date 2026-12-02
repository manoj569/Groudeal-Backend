using System.Security.Claims;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.Extensions.Options;

namespace GroupBuy.API;

public static class InstantOrderEndpoints
{
    private static Actor Actor(HttpContext c) =>
        new(
            Guid.Parse(c.User.FindFirstValue("sub")!),
            c.User.IsInRole("Admin"),
            c.TraceIdentifier);

    public static void MapInstantOrders(
        this WebApplication app)
    {
        app.MapPost(
            "/api/v1/instant-orders",
            (
                CreateInstantOrderRequest request,
                HttpContext c,
                Marketplace s,
                CancellationToken ct
            ) => s.CreateInstantOrder(
                Actor(c),
                request,
                ct))
            .RequireAuthorization("Customer")
            .RequireRateLimiting("customer-auth");

        var orders = app.MapGroup(
                "/api/v1/me/instant-orders")
            .RequireAuthorization("Customer")
            .RequireRateLimiting("customer-auth");
        orders.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            context.HttpContext.Response.Headers.Pragma = "no-cache";
            return await next(context);
        });
        orders.MapPost("/{id:guid}/pickup-pass", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) =>
            s.IssueInstantPickupPass(Actor(c), id, ct)).RequireRateLimiting("pickup");
        orders.MapGet("/{id:guid}/refunds", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) =>
            s.InstantRefunds(Actor(c), id, ct));
        var sellerPickup = app.MapGroup("/api/v1/seller/instant-orders").RequireAuthorization("Seller").RequireRateLimiting("pickup");
        sellerPickup.MapGet("", (int? page, int? pageSize, HttpContext c, Marketplace s, CancellationToken ct) =>
            s.SellerInstantOrders(Actor(c), new(page ?? 1, pageSize ?? 20), ct));
        sellerPickup.MapPost("/{id:guid}/ready", (Guid id, HttpContext c, Marketplace s, CancellationToken ct) =>
            s.ReadyInstantPickup(Actor(c), id, ct));
        sellerPickup.MapPost("/{id:guid}/redeem", (Guid id, SecretRequest r, HttpContext c, Marketplace s, CancellationToken ct) =>
            s.RedeemInstantPickup(Actor(c), id, r, ct));

        orders.MapGet(
            "",
            (
                int? page,
                int? pageSize,
                InstantOrderStatus? status,
                HttpContext c,
                Marketplace s,
                CancellationToken ct
            ) => s.MyInstantOrders(
                Actor(c),
                new PageRequest(
                    page ?? 1,
                    pageSize ?? 20),
                ct, status));

        orders.MapGet(
            "/{id:guid}",
            (
                Guid id,
                HttpContext c,
                Marketplace s,
                CancellationToken ct
            ) => s.GetInstantOrder(
                Actor(c),
                id,
                ct));

        orders.MapGet("/{id:guid}/payment-status", async (Guid id, HttpContext c, Marketplace s, CancellationToken ct) =>
        {
            c.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await s.InstantPayment(Actor(c), id, ct));
        });

        orders.MapPost(
            "/{id:guid}/cancel",
            (
                Guid id,
                HttpContext c,
                Marketplace s,
                CancellationToken ct
            ) => s.CancelInstantOrder(
                Actor(c),
                id,
                ct));

        app.MapPost(
                "/api/v1/instant-orders/{id:guid}/checkout",
                InitiateCheckoutAsync)
            .RequireAuthorization("Customer")
            .RequireRateLimiting("checkout");
    }

    private static async Task<IResult>
        InitiateCheckoutAsync(
            Guid id,
            HttpContext context,
            Marketplace marketplace,
            PhonePeCheckoutInitiationService checkout,
            IConfiguration configuration,
            IOptions<PhonePeOptions> phonePeOptions,
            ILogger<PhonePeCheckoutInitiationService> logger,
            CancellationToken ct)
    {
        // Checkout URLs must not be cached.
        context.Response.Headers.CacheControl =
            "no-store";

        context.Response.Headers.Pragma =
            "no-cache";

        if (!configuration.GetValue<bool>(
                "Commerce:InstantCheckoutEnabled") ||
            !configuration.GetValue<bool>(
                "PhonePe:CheckoutEnabled") ||
            !phonePeOptions.Value.Enabled)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status503ServiceUnavailable,
                title: "Checkout unavailable",
                detail:
                    "Online checkout is currently unavailable.");
        }

        if (id == Guid.Empty)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status400BadRequest,
                title: "Invalid order reference");
        }

        var actor = Actor(context);

        // Existing Marketplace method enforces
        // customer ownership and returns 404
        // for an inaccessible order.
        var order = await marketplace.GetInstantOrder(
            actor,
            id,
            ct);

        if (order.Status !=
                InstantOrderStatus.PendingPayment ||
            order.PaidAtUtc is not null)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title: "Order unavailable for checkout",
                detail:
                    "This order cannot accept a new payment.");
        }

        if (order.TotalAmount < 1m)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status400BadRequest,
                title: "Invalid payment amount",
                detail:
                    "Minimum online payment amount is INR 1.");
        }

        try
        {
            var result =
                await checkout.InitiateInstantAsync(
                    actor.UserId,
                    id,
                    ct);

            return result.State switch
            {
                PhonePeCheckoutState.Ready
                    when !string.IsNullOrWhiteSpace(
                        result.CheckoutUrl)
                    => Results.Ok(result),

                PhonePeCheckoutState.Initiating
                    => Results.Json(
                        result,
                        statusCode:
                            StatusCodes.Status202Accepted),

                PhonePeCheckoutState.Unknown
                    => Results.Json(
                        result,
                        statusCode:
                            StatusCodes.Status202Accepted),

                PhonePeCheckoutState.Closed
                    => Results.Problem(
                        statusCode:
                            StatusCodes.Status409Conflict,
                        title: "Checkout closed",
                        detail:
                            "This checkout is no longer available."),

                _ => Results.Problem(
                    statusCode:
                        StatusCodes.Status503ServiceUnavailable,
                    title: "Checkout unavailable")
            };
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
            when (ex is InvalidOperationException
                or HttpRequestException
                or TimeoutException
                or OperationCanceledException
                or System.Text.Json.JsonException
                or System.Security.Cryptography.CryptographicException
                or ArgumentException)
        {
            // Never log checkout URLs, credentials,
            // access tokens or provider response bodies.
            logger.LogWarning(
                "PhonePe checkout unavailable. " +
                "OrderId={OrderId}, " +
                "ErrorType={ErrorType}, " +
                "TraceId={TraceId}",
                id,
                ex.GetType().Name,
                context.TraceIdentifier);

            return Results.Problem(
                statusCode:
                    StatusCodes.Status503ServiceUnavailable,
                title: "Checkout temporarily unavailable",
                detail:
                    "Payment initiation could not be confirmed. " +
                    "Check your existing order before attempting another payment.");
        }
    }
}
