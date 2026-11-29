using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public Task<bool> ReconcilePhonePeGroupPaymentAsync(
        PhonePeWebhookVerificationResult verification,
        IPhonePeReconciliationTransaction reconciliation,
        IPhonePePaymentLinkService paymentLinks,
        CancellationToken ct = default)
    {
        if (verification.IsRefund)
        {
            throw new InvalidOperationException(
                "Refund events require refund reconciliation.");
        }

        return reconciliation.ExecuteAsync(
            verification,
            async token =>
            {
                var link = await paymentLinks.FindAsync(
                    verification.MerchantReferenceId,
                    token)
                    ?? throw new InvalidOperationException(
                        "PhonePe payment mapping not found.");

                if (!link.PaymentOrderId.HasValue ||
                    link.InstantOrderId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Invalid group payment mapping.");
                }

                if (link.ProviderOrderId !=
                        verification.ProviderReferenceId ||
                    link.ExpectedAmountMinor !=
                        verification.AmountInPaise ||
                    link.Currency != "INR")
                {
                    throw new InvalidOperationException(
                        "Verified payment does not match mapping.");
                }

                var order = await db.PaymentOrders
                    .SingleAsync(
                        x => x.Id == link.PaymentOrderId.Value,
                        token);

                // Use the same lock ordering as the existing
                // group-buying financial engine.
                await LockFinancialCampaign(
                    order.CampaignId,
                    token);

                await db.Entry(order).ReloadAsync(token);

                if (!string.Equals(
                        order.Provider,
                        "phonepe",
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Payment provider mismatch.");
                }

                if (order.MaximumAmountMinor !=
                        link.ExpectedAmountMinor ||
                    order.ProviderOrderId !=
                        link.ProviderOrderId)
                {
                    throw new InvalidOperationException(
                        "Local payment order mismatch.");
                }

                var status = verification.State switch
                {
                    PhonePeVerificationState.Completed
                        => "captured",

                    PhonePeVerificationState.Failed
                        => "failed",

                    _ => throw new InvalidOperationException(
                        "Unsupported reconciliation state.")
                };

                // PhonePe reconciliation uses an order-level
                // reference. Do not treat this identifier as
                // an actual provider transaction ID.
                var paymentReference =
                    $"phonepe-order:{link.ProviderOrderId}";

                if (order.CapturedAtUtc.HasValue)
                {
                    if (order.ProviderPaymentId !=
                            paymentReference)
                    {
                        throw new InvalidOperationException(
                            "Captured payment reference mismatch.");
                    }

                    return;
                }

                var payment = new ProviderPayment(
                    paymentReference,
                    link.ProviderOrderId!,
                    status,
                    verification.AmountInPaise,
                    "INR");

                await ApplyPaymentCore(
                    order.Id,
                    payment,
                    token);
            },
            ct);
    }
}