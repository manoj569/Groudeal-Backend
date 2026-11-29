using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeWebhookLeaseService(
    MarketplaceDb db,
    TimeProvider clock)
    : IPhonePeWebhookLeaseService
{
    private const int MaxAttempts = 10;

    private static readonly TimeSpan LeaseDuration =
        TimeSpan.FromMinutes(2);

    public async Task<PhonePeWebhookLease?> AcquireAsync(
        CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();

        await db.PhonePeWebhookEvents
            .Where(x =>
                x.AttemptCount >= MaxAttempts &&
                (
                    x.ProcessingStatus ==
                        PhonePeWebhookProcessingStatus.Pending ||
                    (
                        x.ProcessingStatus ==
                            PhonePeWebhookProcessingStatus.Processing &&
                        x.LockedUntilUtc <= now
                    )
                ))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.ProcessingStatus,
                    PhonePeWebhookProcessingStatus.Failed)
                .SetProperty(
                    x => x.LeaseToken,
                    (Guid?)null)
                .SetProperty(
                    x => x.LockedUntilUtc,
                    (DateTimeOffset?)null)
                .SetProperty(
                    x => x.NextRetryAtUtc,
                    (DateTimeOffset?)null)
                .SetProperty(
                    x => x.LastError,
                    "retry_limit_exceeded"),
                cancellationToken);

        var candidate = await db.PhonePeWebhookEvents
            .AsNoTracking()
            .Where(x =>
                x.AttemptCount < MaxAttempts &&
                (
                    (
                        x.ProcessingStatus ==
                            PhonePeWebhookProcessingStatus.Pending &&
                        (
                            x.NextRetryAtUtc == null ||
                            x.NextRetryAtUtc <= now
                        )
                    )
                    ||
                    (
                        x.ProcessingStatus ==
                            PhonePeWebhookProcessingStatus.Processing &&
                        x.LockedUntilUtc <= now
                    )
                ))
            .OrderBy(x => x.ReceivedAtUtc)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (candidate is null)
            return null;

        var leaseToken = Guid.NewGuid();

        var lockedUntil = now.Add(LeaseDuration);

        var affected = await db.PhonePeWebhookEvents
            .Where(x =>
                x.Id == candidate.Id &&
                x.AttemptCount == candidate.AttemptCount &&
                x.AttemptCount < MaxAttempts &&
                (
                    (
                        x.ProcessingStatus ==
                            PhonePeWebhookProcessingStatus.Pending &&
                        (
                            x.NextRetryAtUtc == null ||
                            x.NextRetryAtUtc <= now
                        )
                    )
                    ||
                    (
                        x.ProcessingStatus ==
                            PhonePeWebhookProcessingStatus.Processing &&
                        x.LockedUntilUtc <= now
                    )
                ))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.ProcessingStatus,
                    PhonePeWebhookProcessingStatus.Processing)
                .SetProperty(
                    x => x.LeaseToken,
                    (Guid?)leaseToken)
                .SetProperty(
                    x => x.LockedUntilUtc,
                    (DateTimeOffset?)lockedUntil)
                .SetProperty(
                    x => x.NextRetryAtUtc,
                    (DateTimeOffset?)null)
                .SetProperty(
                    x => x.AttemptCount,
                    x => x.AttemptCount + 1),
                cancellationToken);

        if (affected != 1)
            return null;

        return new PhonePeWebhookLease(
            candidate.Id,
            leaseToken,
            candidate.EventType,
            candidate.MerchantOrderId,
            candidate.MerchantRefundId,
            candidate.ProviderReferenceId,
            candidate.AttemptCount + 1,
            lockedUntil);
    }

    public async Task<bool> RetryAsync(
        Guid inboxId,
        Guid leaseToken,
        CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();

        var current = await db.PhonePeWebhookEvents
            .AsNoTracking()
            .Where(x =>
                x.Id == inboxId &&
                x.LeaseToken == leaseToken &&
                x.ProcessingStatus ==
                    PhonePeWebhookProcessingStatus.Processing &&
                x.LockedUntilUtc > now)
            .Select(x => new
            {
                x.AttemptCount
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (current is null)
            return false;

        var exhausted =
            current.AttemptCount >= MaxAttempts;

        var delaySeconds = Math.Min(
            3600,
            15 * Math.Pow(
                2,
                Math.Max(0, current.AttemptCount - 1)));

        DateTimeOffset? nextRetry = exhausted
            ? null
            : now.AddSeconds(delaySeconds);

        var nextStatus = exhausted
            ? PhonePeWebhookProcessingStatus.Failed
            : PhonePeWebhookProcessingStatus.Pending;

        var errorCode = exhausted
            ? "retry_limit_exceeded"
            : "reconciliation_retry_required";

        var affected = await db.PhonePeWebhookEvents
            .Where(x =>
                x.Id == inboxId &&
                x.LeaseToken == leaseToken &&
                x.ProcessingStatus ==
                    PhonePeWebhookProcessingStatus.Processing &&
                x.LockedUntilUtc > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.ProcessingStatus,
                    nextStatus)
                .SetProperty(
                    x => x.LeaseToken,
                    (Guid?)null)
                .SetProperty(
                    x => x.LockedUntilUtc,
                    (DateTimeOffset?)null)
                .SetProperty(
                    x => x.NextRetryAtUtc,
                    nextRetry)
                .SetProperty(
                    x => x.LastError,
                    errorCode),
                cancellationToken);

        return affected == 1;
    }
}