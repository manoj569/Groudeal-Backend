using System.Security.Cryptography;
using System.Text;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundLinkService(
    MarketplaceDb db,
    TimeProvider clock,
    IPhonePePaymentLinkService paymentLinks,
    IPhonePeOrderStatusService orderStatusService)
    : IPhonePeRefundLinkService
{
    public Task<PhonePeRefundLink> CreateForSellerActivationAsync(Guid id,CancellationToken ct=default)
        =>CreateAsync($"GD-S-{id:N}",null,null,"activation-full-refund",ct,id);
    public async Task<PhonePeRefundLink>
        CreateForGroupRefundAsync(
            Guid paymentRefundId,
            CancellationToken cancellationToken = default)
    {
        var refund = await db.Set<PaymentRefund>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == paymentRefundId,
                cancellationToken)
            ?? throw new InvalidOperationException(
                "Group refund not found.");

        var merchantOrderId =
            $"GD-G-{refund.PaymentOrderId:N}";

        return await CreateAsync(
            merchantOrderId,
            paymentRefundId,
            null,
            $"group-{paymentRefundId:N}",
            cancellationToken);
    }

    public Task<PhonePeRefundLink>
        CreateForInstantRefundAsync(
            Guid instantOrderId,
            string idempotencyKey,
            CancellationToken cancellationToken = default)
    {
        if (instantOrderId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid instant order.");
        }

        return CreateAsync(
            $"GD-I-{instantOrderId:N}",
            null,
            instantOrderId,
            idempotencyKey,
            cancellationToken);
    }

    private async Task<PhonePeRefundLink> CreateAsync(
        string merchantOrderId,
        Guid? paymentRefundId,
        Guid? instantOrderId,
        string idempotencyKey,
        CancellationToken cancellationToken,Guid? sellerActivationId=null)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) ||
            idempotencyKey.Length > 100 ||
            idempotencyKey != idempotencyKey.Trim())
        {
            throw new ArgumentException(
                "Invalid refund idempotency key.");
        }

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Refund mapping requires its own transaction.");
        }

        var payment = await paymentLinks.FindAsync(
            merchantOrderId,
            cancellationToken)
            ?? throw new InvalidOperationException(
                "PhonePe payment mapping not found.");

        if (string.IsNullOrWhiteSpace(
                payment.ProviderOrderId))
        {
            throw new InvalidOperationException(
                "Provider order is not bound.");
        }

        // Independently verify captured payment.
        var providerOrder =
            await orderStatusService.GetOrderStatusAsync(
                merchantOrderId,
                cancellationToken);

        if (!providerOrder.IsCompleted ||
            providerOrder.OrderId !=
                payment.ProviderOrderId ||
            providerOrder.Amount !=
                payment.ExpectedAmountMinor)
        {
            throw new InvalidOperationException(
                "Original payment could not be verified.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        // Serialize refund reservations per payment.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT pg_advisory_xact_lock(
                hashtextextended(
                    {payment.Id.ToString("N")}, 0
                )
            )
            """,
            cancellationToken);

        var currentPayment =
            await db.PhonePePaymentLinks
                .AsNoTracking()
                .SingleAsync(
                    x => x.Id == payment.Id,
                    cancellationToken);

        if (currentPayment.ProviderOrderId !=
                providerOrder.OrderId ||
            currentPayment.ExpectedAmountMinor !=
                providerOrder.Amount ||
            currentPayment.MerchantOrderId !=
                payment.MerchantOrderId ||
            currentPayment.Environment !=
                payment.Environment ||
            currentPayment.MerchantAccountId !=
                payment.MerchantAccountId ||
            currentPayment.PaymentOrderId !=
                payment.PaymentOrderId ||
            currentPayment.InstantOrderId !=
                payment.InstantOrderId)
        {
            throw new InvalidOperationException(
                "Payment mapping changed.");
        }

        long amountMinor;
        string reason;

        if (paymentRefundId.HasValue)
        {
            var refund = await db.Set<PaymentRefund>()
                .AsNoTracking()
                .SingleAsync(
                    x => x.Id == paymentRefundId.Value,
                    cancellationToken);

            if (currentPayment.PaymentOrderId !=
                    refund.PaymentOrderId ||
                currentPayment.InstantOrderId.HasValue)
            {
                throw new InvalidOperationException(
                    "Refund belongs to another payment.");
            }

            amountMinor = refund.AmountMinor;
            reason = refund.Reason;
        }
        else if(sellerActivationId.HasValue)
        {
            var activation=await db.SellerActivations.AsNoTracking().SingleAsync(a=>a.Id==sellerActivationId,cancellationToken);
            if(currentPayment.SellerActivationId!=activation.Id || currentPayment.PaymentOrderId!=null || currentPayment.InstantOrderId!=null || activation.State!=SellerActivationState.RefundRequired || activation.VerifiedAtUtc==null || activation.Source!=SellerActivationSource.Paid || activation.AmountMinor!=currentPayment.ExpectedAmountMinor)
                throw new InvalidOperationException("Activation is not eligible for refund.");
            amountMinor=activation.AmountMinor;reason="activation_payment_refund";
        }
        else
        {
            if (!instantOrderId.HasValue ||
                currentPayment.InstantOrderId !=
                    instantOrderId ||
                currentPayment.PaymentOrderId.HasValue)
            {
                throw new InvalidOperationException(
                    "Invalid instant refund mapping.");
            }

            var order = await db.Set<InstantOrder>()
                .AsNoTracking()
                .SingleAsync(
                    x => x.Id == instantOrderId.Value,
                    cancellationToken);

            amountMinor = TierPricing.Minor(
                order.TotalAmount);

            reason = "instant_order_refund";
        }

        if (amountMinor <= 0 ||
            amountMinor > providerOrder.Amount)
        {
            throw new InvalidOperationException(
                "Invalid refund amount.");
        }

        if (string.IsNullOrWhiteSpace(reason) ||
            reason.Length > 200)
        {
            throw new InvalidOperationException(
                "Invalid refund reason.");
        }

        var existing = await db.PhonePeRefundLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.PhonePePaymentLinkId ==
                        currentPayment.Id &&
                    x.IdempotencyKey == idempotencyKey,
                cancellationToken);

        if (existing is not null)
        {
            if (existing.AmountMinor != amountMinor ||
                existing.PaymentRefundId !=
                    paymentRefundId ||
                existing.Reason != reason)
            {
                throw new InvalidOperationException(
                    "Refund idempotency conflict.");
            }

            await transaction.CommitAsync(
                cancellationToken);

            return existing;
        }

        if (instantOrderId.HasValue)
        {
            var order = await db.Set<InstantOrder>()
                .AsNoTracking()
                .SingleAsync(
                    x => x.Id == instantOrderId.Value,
                    cancellationToken);

            if (order.Status !=
                    InstantOrderStatus.RefundPending)
            {
                throw new InvalidOperationException(
                    "Instant order is not eligible for refund.");
            }

            if (amountMinor !=
                    currentPayment.ExpectedAmountMinor)
            {
                throw new InvalidOperationException(
                    "Instant refund amount mismatch.");
            }
        }

        // Conservatively reserve every refund mapping,
        // including failed or uncertain attempts.
        var reservedMinor =
            await db.PhonePeRefundLinks
                .Where(x =>
                    x.PhonePePaymentLinkId ==
                        currentPayment.Id)
                .SumAsync(
                    x => (long?)x.AmountMinor,
                    cancellationToken) ?? 0L;

        if (reservedMinor > providerOrder.Amount ||
            amountMinor >
                providerOrder.Amount - reservedMinor)
        {
            throw new InvalidOperationException(
                "Refund exceeds available captured funds.");
        }

        var referenceBytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(
                $"{currentPayment.Id:N}:{idempotencyKey}"));

        var merchantRefundId =
            $"GD-R-{Convert.ToHexString(referenceBytes)[..48]}";

        var link = new PhonePeRefundLink
        {
            Id = Guid.NewGuid(),

            PhonePePaymentLinkId =
                currentPayment.Id,

            PaymentRefundId = paymentRefundId,

            MerchantRefundId = merchantRefundId,

            AmountMinor = amountMinor,

            Reason = reason,

            IdempotencyKey = idempotencyKey,

            Status = PhonePeRefundLinkStatus.Created,

            CreatedAtUtc = clock.GetUtcNow()
        };

        db.PhonePeRefundLinks.Add(link);

        await db.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        return link;
    }

    public async Task<PhonePeRefundLink?> FindAsync(
        string merchantRefundId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(merchantRefundId) ||
            merchantRefundId.Length > 63)
        {
            throw new ArgumentException(
                "Invalid merchant refund reference.");
        }

        var link = await db.PhonePeRefundLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.MerchantRefundId ==
                    merchantRefundId,
                cancellationToken);

        if (link is null)
        {
            return null;
        }

        var payment = await db.PhonePePaymentLinks
            .AsNoTracking()
            .SingleAsync(
                x => x.Id ==
                    link.PhonePePaymentLinkId,
                cancellationToken);

        var scopedPayment = await paymentLinks.FindAsync(
            payment.MerchantOrderId,
            cancellationToken);

        return scopedPayment?.Id == payment.Id
            ? link
            : null;
    }
}
