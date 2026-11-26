namespace GroupBuy.Domain;

public enum PhonePeWebhookProcessingStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3
}

public sealed class PhonePeWebhookInbox
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string EventType { get; set; } = string.Empty;

    public string DeduplicationKey { get; set; } = string.Empty;

    public string? MerchantOrderId { get; set; }

    public string? MerchantRefundId { get; set; }

    public string? ProviderReferenceId { get; set; }

    public PhonePeWebhookProcessingStatus ProcessingStatus
    {
        get;
        set;
    } = PhonePeWebhookProcessingStatus.Pending;

    public int AttemptCount { get; set; }

    public DateTimeOffset ReceivedAtUtc { get; set; }

    public DateTimeOffset? ProcessedAtUtc { get; set; }

    public DateTimeOffset? NextRetryAtUtc { get; set; }

    public DateTimeOffset? LockedUntilUtc { get; set; }

    public Guid? LeaseToken { get; set; }

    public string? LastError { get; set; }
}