using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeReconciliationTransaction(
    MarketplaceDb db,
    TimeProvider clock,
    IOptions<PhonePeOptions> options)
    : IPhonePeReconciliationTransaction
{
    public async Task<bool> ExecuteAsync(
        PhonePeWebhookVerificationResult verification,
        Func<CancellationToken, Task> applyChanges,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(verification);
        ArgumentNullException.ThrowIfNull(applyChanges);

        if (!options.Value.Enabled)
        {
            throw new InvalidOperationException(
                "PhonePe integration is disabled.");
        }

        ValidateVerification(verification);

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Reconciliation requires its own transaction.");
        }

        if (db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Reconciliation requires a clean database context.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            // Lock the inbox record for the entire transaction.
            var records = await db.PhonePeWebhookEvents
                .FromSqlInterpolated(
                    $"""
                    SELECT *
                    FROM phonepe_webhook_inbox
                    WHERE "Id" = {verification.InboxId}
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var inbox = records.SingleOrDefault();

            var now = clock.GetUtcNow();

            if (inbox is null ||
                inbox.ProcessingStatus !=
                    PhonePeWebhookProcessingStatus.Processing ||
                inbox.LeaseToken != verification.LeaseToken ||
                inbox.LockedUntilUtc is null ||
                inbox.LockedUntilUtc <= now)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                return false;
            }

            ValidateInboxReference(
                inbox,
                verification);

            // The callback must use the same scoped
            // MarketplaceDb and current transaction.
            await applyChanges(cancellationToken);

            await db.SaveChangesAsync(
                cancellationToken);

            // Recheck ownership immediately before completion.
            var completedAt = clock.GetUtcNow();

            var affected = await db.PhonePeWebhookEvents
                .Where(x =>
                    x.Id == verification.InboxId &&
                    x.LeaseToken ==
                        verification.LeaseToken &&
                    x.ProcessingStatus ==
                        PhonePeWebhookProcessingStatus.Processing &&
                    x.LockedUntilUtc > completedAt)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        x => x.ProcessingStatus,
                        PhonePeWebhookProcessingStatus.Completed)
                    .SetProperty(
                        x => x.ProcessedAtUtc,
                        (DateTimeOffset?)completedAt)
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
                        (string?)null),
                    cancellationToken);

            if (affected != 1)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                db.ChangeTracker.Clear();

                return false;
            }

            await transaction.CommitAsync(
                cancellationToken);

            return true;
        }
        catch
        {
            // Disposal rolls back an uncommitted transaction.
            db.ChangeTracker.Clear();

            throw;
        }
    }

    private static void ValidateVerification(
        PhonePeWebhookVerificationResult verification)
    {
        if (verification.InboxId == Guid.Empty ||
            verification.LeaseToken == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid reconciliation ownership.");
        }

        if (verification.State is not
            (PhonePeVerificationState.Completed or
             PhonePeVerificationState.Failed))
        {
            throw new InvalidOperationException(
                "Payment or refund is not in a terminal state.");
        }

        var expectedState =
            verification.State ==
                PhonePeVerificationState.Completed
                ? "COMPLETED"
                : "FAILED";

        if (!string.Equals(
                verification.ProviderState,
                expectedState,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Provider state mismatch.");
        }

        if (string.IsNullOrWhiteSpace(
                verification.MerchantReferenceId) ||
            verification.MerchantReferenceId.Length > 63 ||
            string.IsNullOrWhiteSpace(
                verification.ProviderReferenceId) ||
            verification.ProviderReferenceId.Length > 128)
        {
            throw new ArgumentException(
                "Invalid reconciliation reference.");
        }

        var minimumAmount =
            verification.IsRefund ? 1L : 100L;

        if (verification.AmountInPaise < minimumAmount)
        {
            throw new InvalidOperationException(
                "Invalid verified financial amount.");
        }
    }

    private static void ValidateInboxReference(
        PhonePeWebhookInbox inbox,
        PhonePeWebhookVerificationResult verification)
    {
        var isRefund = inbox.EventType is
            PhonePeWebhookEvents.RefundCompleted or
            PhonePeWebhookEvents.RefundFailed;

        var isOrder = inbox.EventType is
            PhonePeWebhookEvents.OrderCompleted or
            PhonePeWebhookEvents.OrderFailed;

        if ((!isRefund && !isOrder) ||
            isRefund != verification.IsRefund)
        {
            throw new InvalidOperationException(
                "Reconciliation event type mismatch.");
        }

        var merchantReference = isRefund
            ? inbox.MerchantRefundId
            : inbox.MerchantOrderId;

        if (!string.Equals(
                merchantReference,
                verification.MerchantReferenceId,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Merchant reference mismatch.");
        }

        if (!string.IsNullOrWhiteSpace(
                inbox.ProviderReferenceId) &&
            !string.Equals(
                inbox.ProviderReferenceId,
                verification.ProviderReferenceId,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Provider reference mismatch.");
        }
    }
}