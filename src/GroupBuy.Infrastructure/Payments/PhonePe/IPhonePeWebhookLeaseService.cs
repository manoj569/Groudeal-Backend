namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed record PhonePeWebhookLease(
    Guid InboxId,
    Guid LeaseToken,
    string EventType,
    string? MerchantOrderId,
    string? MerchantRefundId,
    string? ProviderReferenceId,
    int AttemptCount,
    DateTimeOffset LockedUntilUtc);

public interface IPhonePeWebhookLeaseService
{
    Task<PhonePeWebhookLease?> AcquireAsync(
        CancellationToken cancellationToken = default);

    Task<bool> RetryAsync(
        Guid inboxId,
        Guid leaseToken,
        CancellationToken cancellationToken = default);
}