namespace GroupBuy.Domain;

public enum InstantOrderStatus
{
    PendingPayment = 0,
    Paid = 1,
    Cancelled = 2,
    Expired = 3,
    ReadyForPickup = 4,
    Completed = 5,
    RefundPending = 6,
    Refunded = 7
}

public sealed class InstantOrder : TrackedEntity
{
    public DirectOrderSource SourceKind { get; set; }
    public Guid? CommercialDemandId { get; set; }
    public Guid? QuotationRevisionId { get; set; }
    public Guid? AvailabilityWindowId { get; set; }
    public DateTimeOffset? RequiredAtUtc { get; set; }
    public DateTimeOffset? PreparationStartedAtUtc { get; set; }
    public Guid CustomerId { get; set; }

    public Guid SellerId { get; set; }

    public Guid ProductVariantId { get; set; }

    public Guid SellerLocationId { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPriceSnapshot { get; set; }

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = "INR";

    public string IdempotencyKey { get; set; } = string.Empty;

    public InstantOrderStatus Status { get; set; }
        = InstantOrderStatus.PendingPayment;

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? PaidAtUtc { get; set; }

    public DateTimeOffset? CancelledAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }
    public DateTimeOffset? ReadyAtUtc { get; set; }
    public string? PickupTokenHash { get; set; }
    public string? PickupCodeHash { get; set; }
    public int PickupCodeVersion { get; set; }
    public DateTimeOffset? PickupIssuedAtUtc { get; set; }
    public DateTimeOffset? PickupExpiresAtUtc { get; set; }
    public int PickupFailedAttempts { get; set; }
    public DateTimeOffset? PickupLockedUntilUtc { get; set; }
}
