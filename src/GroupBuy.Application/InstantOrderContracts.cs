using GroupBuy.Domain;

namespace GroupBuy.Application;

public sealed record CreateInstantOrderRequest(
    Guid ProductVariantId,
    Guid SellerLocationId,
    decimal Quantity,
    string IdempotencyKey,
    long? ExpectedUnitPriceMinor = null,
    long? ExpectedPolicyVersion = null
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
)
{
    public DirectOrderSource SourceKind { get; init; }
    public Guid? CommercialDemandId { get; init; }
    public DateTimeOffset? RequiredAtUtc { get; init; }
    public DateTimeOffset? PreparationStartedAtUtc { get; init; }
    public InstantOrderDisplay? Display { get; init; }
    public DateTimeOffset? ReadyAtUtc { get; init; }
    public DateTimeOffset? CompletedAtUtc { get; init; }
    public DateTimeOffset? CancelledAtUtc { get; init; }
    public bool CanCancel { get; init; }
    public bool CanRequestPickupPass { get; init; }
    public DateTimeOffset? PassRequestAvailableAtUtc { get; init; }
    public string FulfillmentMethod => "SellerPickup";
}

public record InstantOrderDisplay(string ProductName, string VariantName, UnitOfMeasure Unit,
    decimal UnitQuantity, string SellerName, PickupResponse PickupLocation);
public record InstantPaymentStatus(Guid Id, InstantOrderStatus Status, DateTimeOffset? PaidAtUtc,
    decimal TotalAmount, string Currency, DateTimeOffset ExpiresAtUtc, string? Provider,
    string? TransactionReference, PhonePeCheckoutState? CheckoutState, bool CanRetry);
public record InstantRefundResponse(Guid Id, long AmountMinor, PhonePeRefundLinkStatus Status,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? CompletedAtUtc);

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
        CancellationToken ct,
        InstantOrderStatus? status = null
    );

    Task<InstantOrderResponse> CancelInstantOrder(
        Actor actor,
        Guid id,
        CancellationToken ct
    );
}
