using GroupBuy.Domain;

namespace GroupBuy.Application;

public sealed record CreateInstantOrderRequest(
    Guid ProductVariantId,
    Guid SellerLocationId,
    decimal Quantity,
    string IdempotencyKey
);

public sealed record InstantOrderResponse(
    Guid Id,
    Guid CustomerId,
    Guid SellerId,
    Guid ProductVariantId,
    Guid SellerLocationId,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalAmount,
    string Currency,
    InstantOrderStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? PaidAtUtc
);

public interface IInstantOrders
{
    Task<InstantOrderResponse> CreateInstantOrder(
        Actor actor,
        CreateInstantOrderRequest request,
        CancellationToken ct
    );

    Task<InstantOrderResponse> GetInstantOrder(
        Actor actor,
        Guid id,
        CancellationToken ct
    );

    Task<PageResponse<InstantOrderResponse>> MyInstantOrders(
        Actor actor,
        PageRequest page,
        CancellationToken ct
    );

    Task<InstantOrderResponse> CancelInstantOrder(
        Actor actor,
        Guid id,
        CancellationToken ct
    );
}
