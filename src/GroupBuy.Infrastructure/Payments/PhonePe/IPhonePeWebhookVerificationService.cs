namespace GroupBuy.Infrastructure.Payments.PhonePe;

public enum PhonePeVerificationState
{
    Pending = 0,
    Completed = 1,
    Failed = 2,
    Unknown = 3
}

public sealed record PhonePeWebhookVerificationResult(
    Guid InboxId,
    Guid LeaseToken,
    bool IsRefund,
    string MerchantReferenceId,
    string ProviderReferenceId,
    long AmountInPaise,
    PhonePeVerificationState State,
    string ProviderState);

public interface IPhonePeWebhookVerificationService
{
    Task<PhonePeWebhookVerificationResult> VerifyAsync(
        PhonePeWebhookLease lease,
        CancellationToken cancellationToken = default);
}