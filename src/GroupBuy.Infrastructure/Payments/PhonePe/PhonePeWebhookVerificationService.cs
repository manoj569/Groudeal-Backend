namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeWebhookVerificationService(
    IPhonePeOrderStatusService orderStatusService,
    IPhonePeRefundStatusService refundStatusService,
    TimeProvider clock)
    : IPhonePeWebhookVerificationService
{
    public async Task<PhonePeWebhookVerificationResult> VerifyAsync(
        PhonePeWebhookLease lease,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lease);

        EnsureLeaseActive(lease);

        return lease.EventType switch
        {
            PhonePeWebhookEvents.OrderCompleted
                or PhonePeWebhookEvents.OrderFailed
                => await VerifyOrderAsync(
                    lease,
                    cancellationToken),

            PhonePeWebhookEvents.RefundCompleted
                or PhonePeWebhookEvents.RefundFailed
                => await VerifyRefundAsync(
                    lease,
                    cancellationToken),

            _ => throw new InvalidOperationException(
                "Unsupported PhonePe webhook event.")
        };
    }

    private async Task<PhonePeWebhookVerificationResult>
        VerifyOrderAsync(
            PhonePeWebhookLease lease,
            CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(
            lease.MerchantOrderId))
        {
            throw new InvalidOperationException(
                "Merchant order reference is missing.");
        }

        var response = await orderStatusService
            .GetOrderStatusAsync(
                lease.MerchantOrderId,
                cancellationToken);

        EnsureLeaseActive(lease);

        ValidateProviderReference(
            lease.ProviderReferenceId,
            response.OrderId);

        if (response.Amount < 100)
        {
            throw new InvalidOperationException(
                "Invalid verified payment amount.");
        }

        return new PhonePeWebhookVerificationResult(
            lease.InboxId,
            lease.LeaseToken,
            false,
            lease.MerchantOrderId,
            response.OrderId,
            response.Amount,
            MapState(response.State),
            response.State);
    }

    private async Task<PhonePeWebhookVerificationResult>
        VerifyRefundAsync(
            PhonePeWebhookLease lease,
            CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(
            lease.MerchantRefundId))
        {
            throw new InvalidOperationException(
                "Merchant refund reference is missing.");
        }

        var response = await refundStatusService
            .GetRefundStatusAsync(
                lease.MerchantRefundId,
                cancellationToken);

        EnsureLeaseActive(lease);

        ValidateProviderReference(
            lease.ProviderReferenceId,
            response.RefundId);

        if (response.Amount <= 0)
        {
            throw new InvalidOperationException(
                "Invalid verified refund amount.");
        }

        if (!string.IsNullOrWhiteSpace(
                lease.MerchantOrderId) &&
            !string.IsNullOrWhiteSpace(
                response.OriginalMerchantOrderId) &&
            !string.Equals(
                lease.MerchantOrderId,
                response.OriginalMerchantOrderId,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "PhonePe refund order reference mismatch.");
        }

        return new PhonePeWebhookVerificationResult(
            lease.InboxId,
            lease.LeaseToken,
            true,
            lease.MerchantRefundId,
            response.RefundId,
            response.Amount,
            MapState(response.State),
            response.State);
    }

    private void EnsureLeaseActive(
        PhonePeWebhookLease lease)
    {
        if (lease.LeaseToken == Guid.Empty ||
            lease.LockedUntilUtc <= clock.GetUtcNow())
        {
            throw new InvalidOperationException(
                "PhonePe webhook lease has expired.");
        }
    }

    private static void ValidateProviderReference(
        string? expected,
        string actual)
    {
        if (string.IsNullOrWhiteSpace(actual))
        {
            throw new InvalidOperationException(
                "PhonePe provider reference is missing.");
        }

        if (!string.IsNullOrWhiteSpace(expected) &&
            !string.Equals(
                expected,
                actual,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "PhonePe provider reference mismatch.");
        }
    }

    private static PhonePeVerificationState MapState(
        string? state)
    {
        return state switch
        {
            "COMPLETED" =>
                PhonePeVerificationState.Completed,

            "FAILED" =>
                PhonePeVerificationState.Failed,

            "PENDING" =>
                PhonePeVerificationState.Pending,

            _ =>
                PhonePeVerificationState.Unknown
        };
    }
}