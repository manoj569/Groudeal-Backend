namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeReconciliationTransaction
{
    Task<bool> ExecuteAsync(
        PhonePeWebhookVerificationResult verification,
        Func<CancellationToken, Task> applyChanges,
        CancellationToken cancellationToken = default);
}