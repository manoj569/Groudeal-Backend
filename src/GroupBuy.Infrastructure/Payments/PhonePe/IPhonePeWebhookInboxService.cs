namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed record PhonePeWebhookInboxResult(
    Guid InboxId,
    bool IsDuplicate);

public interface IPhonePeWebhookInboxService
{
    Task<PhonePeWebhookInboxResult> EnqueueAsync(
        PhonePeWebhookPayload webhook,
        CancellationToken cancellationToken = default);
}