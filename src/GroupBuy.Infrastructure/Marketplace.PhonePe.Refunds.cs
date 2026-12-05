using GroupBuy.Domain;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public Task<bool> ReconcilePhonePeRefundAsync(
        PhonePeWebhookVerificationResult verification,
        IPhonePeReconciliationTransaction reconciliation,
        IPhonePeRefundLinkService refundLinks,
        CancellationToken ct = default)
    {
        if (!verification.IsRefund)
        {
            throw new InvalidOperationException(
                "Refund verification is required.");
        }

        return reconciliation.ExecuteAsync(
            verification,
            async token =>
            {
                var mapping = await refundLinks.FindAsync(
                    verification.MerchantReferenceId,
                    token)
                    ?? throw new InvalidOperationException(
                        "PhonePe refund mapping not found.");

                var payment = await db.PhonePePaymentLinks
                    .AsNoTracking()
                    .SingleAsync(
                        x => x.Id ==
                            mapping.PhonePePaymentLinkId,
                        token);

                if (payment.Currency != "INR" ||
                    string.IsNullOrWhiteSpace(
                        payment.ProviderOrderId))
                {
                    throw new InvalidOperationException(
                        "Invalid original payment mapping.");
                }

                if(payment.SellerActivationId is {} activationId && payment.PaymentOrderId==null && payment.InstantOrderId==null)
                {
                    var snapshot=await db.SellerActivations.AsNoTracking().SingleAsync(a=>a.Id==activationId,token);await LockSeller(snapshot.SellerId,token);
                    var activation=await db.SellerActivations.SingleAsync(a=>a.Id==activationId,token);await db.Entry(activation).ReloadAsync(token);
                    var refund=await LoadPhonePeRefundForUpdate(mapping.Id,payment,verification,token);
                    if(activation.Source!=SellerActivationSource.Paid || activation.VerifiedAtUtc==null || activation.AmountMinor!=refund.AmountMinor || refund.AmountMinor!=payment.ExpectedAmountMinor || refund.PaymentRefundId!=null || refund.Reason!="activation_payment_refund")throw new InvalidOperationException("Activation refund mismatch.");
                    if(refund.Status==PhonePeRefundLinkStatus.Completed){if(activation.State!=SellerActivationState.Refunded || refund.ProviderRefundId!=verification.ProviderReferenceId)throw new InvalidOperationException("Activation refund state mismatch.");return;}
                    if(activation.State!=SellerActivationState.RefundRequired)throw new InvalidOperationException("Activation refund not eligible.");
                    refund.ProviderRefundId=verification.ProviderReferenceId;refund.UpdatedAtUtc=clock.GetUtcNow();
                    if(verification.State==PhonePeVerificationState.Completed){refund.Status=PhonePeRefundLinkStatus.Completed;refund.CompletedAtUtc=clock.GetUtcNow();activation.State=SellerActivationState.Refunded;activation.UpdatedAt=clock.GetUtcNow();Audit(null,"SellerActivationRefundVerified",activation);}
                    else if(verification.State==PhonePeVerificationState.Failed){refund.Status=PhonePeRefundLinkStatus.Failed;Audit(null,"SellerActivationRefundFailed",activation);}
                    else throw new InvalidOperationException("Unsupported activation refund state.");
                }
                else if (payment.PaymentOrderId.HasValue &&
                    !payment.InstantOrderId.HasValue)
                {
                    await ApplyPhonePeGroupRefund(
                        mapping.Id,
                        payment,
                        verification,
                        token);
                }
                else if (payment.InstantOrderId.HasValue &&
                         !payment.PaymentOrderId.HasValue)
                {
                    await ApplyPhonePeInstantRefund(
                        mapping.Id,
                        payment,
                        verification,
                        token);
                }
                else
                {
                    throw new InvalidOperationException(
                        "Invalid refund order mapping.");
                }
            },
            ct);
    }

    private async Task<PhonePeRefundLink>
        LoadPhonePeRefundForUpdate(
            Guid mappingId,
            PhonePePaymentLink payment,
            PhonePeWebhookVerificationResult verification,
            CancellationToken ct)
    {
        var mapping = await db.PhonePeRefundLinks
            .SingleAsync(x => x.Id == mappingId, ct);

        await db.Entry(mapping).ReloadAsync(ct);

        if (mapping.PhonePePaymentLinkId != payment.Id ||
            mapping.MerchantRefundId !=
                verification.MerchantReferenceId ||
            mapping.AmountMinor !=
                verification.AmountInPaise ||
            mapping.AmountMinor <= 0 ||
            mapping.AmountMinor >
                payment.ExpectedAmountMinor)
        {
            throw new InvalidOperationException(
                "Verified refund does not match mapping.");
        }

        if (mapping.ProviderRefundId is not null &&
            mapping.ProviderRefundId !=
                verification.ProviderReferenceId)
        {
            throw new InvalidOperationException(
                "Provider refund reference mismatch.");
        }

        return mapping;
    }

    private async Task ApplyPhonePeGroupRefund(
        Guid mappingId,
        PhonePePaymentLink payment,
        PhonePeWebhookVerificationResult verification,
        CancellationToken ct)
    {
        var order = await db.PaymentOrders
            .SingleAsync(
                x => x.Id == payment.PaymentOrderId!.Value,
                ct);

        await LockFinancialCampaign(
            order.CampaignId,
            ct);

        await db.Entry(order).ReloadAsync(ct);

        var mapping = await LoadPhonePeRefundForUpdate(
            mappingId,
            payment,
            verification,
            ct);

        if (!mapping.PaymentRefundId.HasValue)
        {
            throw new InvalidOperationException(
                "Local group refund reference missing.");
        }

        var refund = await db.PaymentRefunds
            .SingleAsync(
                x => x.Id == mapping.PaymentRefundId.Value,
                ct);

        await db.Entry(refund).ReloadAsync(ct);

        if (!string.Equals(
                order.Provider,
                "phonepe",
                StringComparison.OrdinalIgnoreCase) ||
            order.CapturedAtUtc is null ||
            order.ProviderOrderId !=
                payment.ProviderOrderId ||
            order.MaximumAmountMinor !=
                payment.ExpectedAmountMinor ||
            refund.PaymentOrderId != order.Id ||
            refund.AmountMinor != mapping.AmountMinor ||
            refund.Reason != mapping.Reason)
        {
            throw new InvalidOperationException(
                "Local group refund mismatch.");
        }

        if (refund.ProviderRefundId is not null &&
            refund.ProviderRefundId !=
                verification.ProviderReferenceId)
        {
            throw new InvalidOperationException(
                "Local provider refund reference mismatch.");
        }

        // Idempotent completion.
        if (mapping.Status ==
            PhonePeRefundLinkStatus.Completed)
        {
            if (refund.State != RefundState.Completed ||
                refund.ProviderRefundId !=
                    verification.ProviderReferenceId ||
                order.RefundedMinor < refund.AmountMinor)
            {
                throw new InvalidOperationException(
                    "Inconsistent completed refund.");
            }

            return;
        }

        if (refund.State == RefundState.Completed)
        {
            throw new InvalidOperationException(
                "Refund already completed outside mapping.");
        }

        var now = clock.GetUtcNow();

        if (verification.State ==
            PhonePeVerificationState.Failed)
        {
            mapping.ProviderRefundId =
                verification.ProviderReferenceId;

            mapping.Status =
                PhonePeRefundLinkStatus.Failed;

            mapping.UpdatedAtUtc = now;

            refund.ProviderRefundId =
                verification.ProviderReferenceId;

            refund.State = RefundState.Exhausted;
            refund.ErrorCode = "phonepe_refund_failed";
            refund.RetryAtUtc = null;
            refund.UpdatedAt = now;

            Audit(
                null,
                "PhonePeGroupRefundFailed",
                refund);

            return;
        }

        if (verification.State !=
            PhonePeVerificationState.Completed)
        {
            throw new InvalidOperationException(
                "Unsupported refund state.");
        }

        var completedRefundAmount =
            await db.PaymentRefunds
                .Where(x =>
                    x.PaymentOrderId == order.Id &&
                    x.State == RefundState.Completed)
                .SumAsync(x => x.AmountMinor, ct);

        if (completedRefundAmount != order.RefundedMinor ||
            order.RefundedMinor < 0 ||
            order.RefundedMinor >
                order.MaximumAmountMinor ||
            refund.AmountMinor >
                order.MaximumAmountMinor -
                order.RefundedMinor)
        {
            throw new InvalidOperationException(
                "Refund accounting mismatch.");
        }

        var hasOtherOutstandingRefunds =
            await db.PaymentRefunds.AnyAsync(
                x => x.PaymentOrderId == order.Id &&
                    x.Id != refund.Id &&
                    x.State != RefundState.Completed,
                ct);

        var newRefundedAmount = checked(
            order.RefundedMinor + refund.AmountMinor);

        if (newRefundedAmount ==
                order.MaximumAmountMinor &&
            hasOtherOutstandingRefunds)
        {
            throw new InvalidOperationException(
                "Outstanding refunds require review.");
        }

        mapping.ProviderRefundId =
            verification.ProviderReferenceId;

        mapping.Status =
            PhonePeRefundLinkStatus.Completed;

        mapping.CompletedAtUtc = now;
        mapping.UpdatedAtUtc = now;

        refund.ProviderRefundId =
            verification.ProviderReferenceId;

        refund.State = RefundState.Completed;
        refund.ErrorCode = null;
        refund.RetryAtUtc = null;
        refund.UpdatedAt = now;

        order.RefundedMinor = newRefundedAmount;

        order.State =
            order.RefundedMinor ==
                order.MaximumAmountMinor
                ? PaymentState.Refunded
                : hasOtherOutstandingRefunds
                    ? PaymentState.RefundPending
                    : PaymentState.Captured;

        order.UpdatedAt = now;

        Audit(
            null,
            "RefundCompleted",
            refund);

        Notify(
            order.CustomerId,
            NotificationType.PilotRefundCompleted,
            refund.Id);
    }

    private async Task ApplyPhonePeInstantRefund(
        Guid mappingId,
        PhonePePaymentLink payment,
        PhonePeWebhookVerificationResult verification,
        CancellationToken ct)
    {
        var orderId = payment.InstantOrderId!.Value;

        var sellerId = await db.InstantOrders
            .Where(x => x.Id == orderId)
            .Select(x => x.SellerId)
            .SingleAsync(ct);

        await LockSeller(sellerId, ct);

        var order = await db.InstantOrders
            .SingleAsync(x => x.Id == orderId, ct);

        await db.Entry(order).ReloadAsync(ct);

        var mapping = await LoadPhonePeRefundForUpdate(
            mappingId,
            payment,
            verification,
            ct);

        if (mapping.PaymentRefundId.HasValue ||
            order.SellerId != sellerId ||
            order.PaidAtUtc is null ||
            order.Currency != "INR" ||
            TierPricing.Minor(order.TotalAmount) !=
                payment.ExpectedAmountMinor ||
            mapping.AmountMinor !=
                payment.ExpectedAmountMinor)
        {
            throw new InvalidOperationException(
                "Invalid instant refund mapping.");
        }

        if (mapping.Status ==
            PhonePeRefundLinkStatus.Completed)
        {
            if (order.Status !=
                InstantOrderStatus.Refunded)
            {
                throw new InvalidOperationException(
                    "Inconsistent completed instant refund.");
            }

            return;
        }

        if (order.Status !=
            InstantOrderStatus.RefundPending)
        {
            throw new InvalidOperationException(
                "Instant order is not eligible for refund.");
        }

        var now = clock.GetUtcNow();

        if (verification.State ==
            PhonePeVerificationState.Failed)
        {
            mapping.ProviderRefundId =
                verification.ProviderReferenceId;

            mapping.Status =
                PhonePeRefundLinkStatus.Failed;

            mapping.UpdatedAtUtc = now;

            // Keep the customer's refund obligation open.
            Audit(
                null,
                "PhonePeInstantRefundFailed",
                order);

            return;
        }

        if (verification.State !=
            PhonePeVerificationState.Completed)
        {
            throw new InvalidOperationException(
                "Unsupported instant refund state.");
        }

        mapping.ProviderRefundId =
            verification.ProviderReferenceId;

        mapping.Status =
            PhonePeRefundLinkStatus.Completed;

        mapping.CompletedAtUtc = now;
        mapping.UpdatedAtUtc = now;

        order.Status =
            InstantOrderStatus.Refunded;

        order.UpdatedAt = now;

        Audit(
            null,
            "PhonePeInstantRefundCompleted",
            order);
        Notify(order.CustomerId, NotificationType.InstantRefundCompleted, order.Id);
    }
}
