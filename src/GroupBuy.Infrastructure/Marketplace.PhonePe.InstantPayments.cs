using GroupBuy.Domain;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public Task<bool> ReconcilePhonePeInstantPaymentAsync(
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

                if (!link.InstantOrderId.HasValue ||
                    link.PaymentOrderId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Invalid instant payment mapping.");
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

                var orderId = link.InstantOrderId.Value;

                var sellerId = await db.InstantOrders
                    .Where(x => x.Id == orderId)
                    .Select(x => x.SellerId)
                    .SingleAsync(token);

                // Serialize stock and order changes.
                var seller = await LockSeller(
                    sellerId,
                    token);

                var order = await db.InstantOrders
                    .SingleAsync(
                        x => x.Id == orderId,
                        token);

                await db.Entry(order).ReloadAsync(token);

                if (order.SellerId != sellerId ||
                    order.Currency != "INR" ||
                    TierPricing.Minor(order.TotalAmount) !=
                        verification.AmountInPaise)
                {
                    throw new InvalidOperationException(
                        "Local instant order mismatch.");
                }

                var now = clock.GetUtcNow();

                // Never downgrade an already captured order.
                if (order.PaidAtUtc.HasValue)
                {
                    if (order.Status is not
                        (InstantOrderStatus.Paid or
                         InstantOrderStatus.ReadyForPickup or
                         InstantOrderStatus.Completed or
                         InstantOrderStatus.RefundPending or
                         InstantOrderStatus.Refunded))
                    {
                        throw new InvalidOperationException(
                            "Inconsistent captured order state.");
                    }

                    return;
                }

                if (verification.State ==
                    PhonePeVerificationState.Failed)
                {
                    if (order.Status ==
                        InstantOrderStatus.PendingPayment)
                    {
                        order.Status =
                            order.ExpiresAtUtc <= now
                                ? InstantOrderStatus.Expired
                                : InstantOrderStatus.Cancelled;

                        if (order.Status ==
                            InstantOrderStatus.Cancelled)
                        {
                            order.CancelledAtUtc = now;
                        }

                        order.UpdatedAt = now;

                        Audit(
                            null,
                            "InstantPaymentFailed",
                            order);
                        Notify(order.CustomerId, NotificationType.InstantPaymentFailed, order.Id);
                    }

                    return;
                }

                if (verification.State !=
                    PhonePeVerificationState.Completed)
                {
                    throw new InvalidOperationException(
                        "Unsupported instant payment state.");
                }

                if (order.Status is not
                    (InstantOrderStatus.PendingPayment or
                     InstantOrderStatus.Cancelled or
                     InstantOrderStatus.Expired))
                {
                    throw new InvalidOperationException(
                        "Unexpected unpaid order state.");
                }

                var validHold =
                    order.Status ==
                        InstantOrderStatus.PendingPayment &&
                    order.ExpiresAtUtc > now;

                var eligible = false;

                if (validHold)
                {
                    eligible =
                        Eligible(seller) &&

                        await db.UsersProfile.AnyAsync(
                            u => u.Id == seller.OwnerUserId &&
                                u.Status == AccountStatus.Active,
                            token) &&

                        await db.UsersProfile.AnyAsync(
                            u => u.Id == order.CustomerId &&
                                u.Status == AccountStatus.Active,
                            token) &&

                        await db.Variants.AnyAsync(
                            v => v.Id == order.ProductVariantId &&
                                v.SellerId == sellerId &&
                                v.IsActive &&
                                PublicProducts.Any(
                                    p => p.Id == v.ProductId &&
                                        p.ProductType ==
                                            ProductType.Physical),
                            token) &&

                        await db.Locations.AnyAsync(
                            l => l.Id == order.SellerLocationId &&
                                l.SellerId == sellerId &&
                                l.IsActive &&
                                l.IsPickupEnabled,
                            token) &&

                        await db.Inventories.AnyAsync(
                            i => i.ProductVariantId ==
                                order.ProductVariantId,
                            token) &&

                        await FreeInventory(
                            order.ProductVariantId,
                            token) >= 0 && await CommercialOrderIntegrity.Eligible(db, order, now, token);
                }

                // Recheck the hold after eligibility queries.
                now = clock.GetUtcNow();

                validHold = validHold &&
                    order.ExpiresAtUtc > now;

                order.PaidAtUtc = now;
                order.UpdatedAt = now;

                if (validHold && eligible)
                {
                    order.Status =
                        InstantOrderStatus.Paid;

                    Audit(
                        null,
                        "InstantPaymentCaptured",
                        order);
                    Notify(order.CustomerId, NotificationType.InstantPaymentCaptured, order.Id);
                    if (order.SourceKind == DirectOrderSource.Demand) Notify(seller.OwnerUserId, NotificationType.CommercialSellerPaid, order.Id);
                }
                else
                {
                    // Payment was captured, but the order
                    // cannot safely be fulfilled.
                    order.Status =
                        InstantOrderStatus.RefundPending;

                    Audit(
                        null,
                        "InstantPaymentRefundRequired",
                        order);
                }

                // The reconciliation transaction saves
                // these changes and completes the inbox event.
            },
            ct);
    }
}
