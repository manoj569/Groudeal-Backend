using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeWebhookInboxService(
    MarketplaceDb db,
    TimeProvider clock)
    : IPhonePeWebhookInboxService
{
    public async Task<PhonePeWebhookInboxResult> EnqueueAsync(
        PhonePeWebhookPayload webhook,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(webhook);

        if (!PhonePeWebhookEvents.IsSupported(webhook.Event))
        {
            throw new ArgumentException(
                "Unsupported PhonePe webhook event.");
        }

        var payload = webhook.Payload
            ?? throw new ArgumentException(
                "PhonePe webhook payload is missing.");

        var isRefund = webhook.Event is
            PhonePeWebhookEvents.RefundCompleted or
            PhonePeWebhookEvents.RefundFailed;

        var merchantReference = isRefund
            ? payload.MerchantRefundId
            : payload.MerchantOrderId;

        ValidateIdentifier(merchantReference);

        var merchantOrderId = isRefund
            ? payload.OriginalMerchantOrderId
            : payload.MerchantOrderId;

        var merchantRefundId = isRefund
            ? payload.MerchantRefundId
            : null;

        if (merchantOrderId is not null)
            ValidateIdentifier(merchantOrderId);

        var providerReference = isRefund
            ? payload.RefundId
            : payload.OrderId;

        if (providerReference is { Length: > 128 })
        {
            throw new ArgumentException(
                "Invalid PhonePe provider reference.");
        }

        var deduplicationKey = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    $"{webhook.Event}:{merchantReference}")));

        var id = Guid.NewGuid();

        var now = clock.GetUtcNow();

        var status =
            (int)PhonePeWebhookProcessingStatus.Pending;

        var inserted = await db.Database
            .ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO phonepe_webhook_inbox
                (
                    "Id",
                    "EventType",
                    "DeduplicationKey",
                    "MerchantOrderId",
                    "MerchantRefundId",
                    "ProviderReferenceId",
                    "ProcessingStatus",
                    "AttemptCount",
                    "ReceivedAtUtc",
                    "NextRetryAtUtc"
                )
                VALUES
                (
                    {id},
                    {webhook.Event},
                    {deduplicationKey},
                    {merchantOrderId},
                    {merchantRefundId},
                    {providerReference},
                    {status},
                    0,
                    {now},
                    {now}
                )
                ON CONFLICT ("DeduplicationKey")
                DO NOTHING
                """,
                cancellationToken);

        if (inserted == 1)
        {
            return new PhonePeWebhookInboxResult(
                id,
                false);
        }

        var existingId = await db.PhonePeWebhookEvents
            .AsNoTracking()
            .Where(x =>
                x.DeduplicationKey == deduplicationKey)
            .Select(x => x.Id)
            .SingleAsync(cancellationToken);

        return new PhonePeWebhookInboxResult(
            existingId,
            true);
    }

    private static void ValidateIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Regex.IsMatch(
                value,
                @"\A[A-Za-z0-9_-]{1,63}\z"))
        {
            throw new ArgumentException(
                "Invalid PhonePe merchant reference.");
        }
    }
}