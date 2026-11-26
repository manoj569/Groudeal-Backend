namespace GroupBuy.Domain;

public enum PhonePeRefundLinkStatus
{
    Created = 0,
    Pending = 1,
    Completed = 2,
    Failed = 3
}

public sealed class PhonePeRefundLink
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PhonePePaymentLinkId { get; set; }

    public Guid? PaymentRefundId { get; set; }

    public string MerchantRefundId { get; set; }
        = string.Empty;

    public string? ProviderRefundId { get; set; }

    public long AmountMinor { get; set; }

    public string Reason { get; set; }
        = string.Empty;

    public string IdempotencyKey { get; set; }
        = string.Empty;

    public PhonePeRefundLinkStatus Status { get; set; }
        = PhonePeRefundLinkStatus.Created;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }
}