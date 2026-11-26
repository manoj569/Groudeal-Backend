using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed record PhonePePreparedCheckout(
    Guid LocalOrderId,
    string MerchantOrderId,
    string? ProviderOrderId,
    long AmountMinor,
    string Currency,
    int ExpirySeconds,
    DateTimeOffset LocalExpiresAtUtc,
    bool IsInstantOrder);

public sealed class PhonePeCheckoutPreparationService(
    MarketplaceDb db,
    TimeProvider clock,
    IConfiguration configuration,
    IOptions<PhonePeOptions> options,
    IPhonePePaymentLinkService paymentLinks)
{
    public Task<PhonePePreparedCheckout>
        PrepareInstantAsync(
            Guid customerId,
            Guid orderId,
            CancellationToken cancellationToken = default)
    {
        return PrepareAsync(
            customerId,
            orderId,
            true,
            cancellationToken);
    }

    public Task<PhonePePreparedCheckout>
        PrepareGroupAsync(
            Guid customerId,
            Guid orderId,
            CancellationToken cancellationToken = default)
    {
        return PrepareAsync(
            customerId,
            orderId,
            false,
            cancellationToken);
    }

    private async Task<PhonePePreparedCheckout>
        PrepareAsync(
            Guid customerId,
            Guid orderId,
            bool isInstant,
            CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>(
                "PhonePe:CheckoutEnabled"))
        {
            throw new InvalidOperationException(
                "PhonePe checkout is disabled.");
        }

        if (!isInstant && !configuration.GetValue<bool>("PhonePe:GroupCheckoutEnabled"))
            throw new InvalidOperationException("PhonePe group checkout is disabled.");

        options.Value.ValidatePaymentConfiguration();

        if (customerId == Guid.Empty ||
            orderId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid checkout reference.");
        }

        var activeCustomer = await db.UsersProfile
            .AsNoTracking()
            .AnyAsync(
                u => u.Id == customerId &&
                     u.Status == AccountStatus.Active,
                cancellationToken);

        if (!activeCustomer)
        {
            throw new InvalidOperationException(
                "Active customer required.");
        }

        var initial = await ReadEligibleOrderAsync(
            customerId,
            orderId,
            isInstant,
            cancellationToken);

        _ = CalculateExpiry(initial.ExpiresAtUtc);

        var link = isInstant
            ? await paymentLinks
                .CreateForInstantOrderAsync(
                    orderId,
                    cancellationToken)
            : await paymentLinks
                .CreateForGroupOrderAsync(
                    orderId,
                    cancellationToken);

        // Re-read the order after creating or
        // retrieving the persistent payment mapping.
        var current = await ReadEligibleOrderAsync(
            customerId,
            orderId,
            isInstant,
            cancellationToken);

        if (link.ExpectedAmountMinor !=
                current.AmountMinor ||
            link.Currency != "INR" ||
            (isInstant &&
                (link.InstantOrderId != orderId ||
                 link.PaymentOrderId is not null)) ||
            (!isInstant &&
                (link.PaymentOrderId != orderId ||
                 link.InstantOrderId is not null)))
        {
            throw new InvalidOperationException(
                "Checkout payment mapping mismatch.");
        }

        return new PhonePePreparedCheckout(
            orderId,
            link.MerchantOrderId,
            link.ProviderOrderId,
            link.ExpectedAmountMinor,
            link.Currency,
            CalculateExpiry(current.ExpiresAtUtc),
            current.ExpiresAtUtc,
            isInstant);
    }

    private async Task<(
        long AmountMinor,
        DateTimeOffset ExpiresAtUtc)>
        ReadEligibleOrderAsync(
            Guid customerId,
            Guid orderId,
            bool isInstant,
            CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();

        if (isInstant)
        {
            var order = await db.InstantOrders
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    o => o.Id == orderId &&
                         o.CustomerId == customerId,
                    cancellationToken);

            if (order is null)
            {
                throw new InvalidOperationException(
                    "Checkout order not found.");
            }

            if (order.Status !=
                    InstantOrderStatus.PendingPayment ||
                order.PaidAtUtc is not null ||
                order.ExpiresAtUtc <= now ||
                order.Currency != "INR")
            {
                throw new InvalidOperationException(
                    "Instant order is not eligible for checkout.");
            }

            var amount = TierPricing.Minor(
                order.TotalAmount);

            ValidateAmount(amount);

            return (
                amount,
                order.ExpiresAtUtc);
        }

        var groupOrder = await db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                o => o.Id == orderId &&
                     o.CustomerId == customerId,
                cancellationToken);

        if (groupOrder is null)
        {
            throw new InvalidOperationException(
                "Checkout order not found.");
        }

        if (!string.Equals(
                groupOrder.Provider,
                "phonepe",
                StringComparison.OrdinalIgnoreCase) ||
            groupOrder.State != PaymentState.Creating ||
            groupOrder.CapturedAtUtc is not null ||
            groupOrder.ExpiresAtUtc <= now)
        {
            throw new InvalidOperationException(
                "Group order is not eligible for checkout.");
        }

        ValidateAmount(
            groupOrder.MaximumAmountMinor);

        return (
            groupOrder.MaximumAmountMinor,
            groupOrder.ExpiresAtUtc);
    }

    private int CalculateExpiry(
        DateTimeOffset localExpiresAtUtc)
    {
        // Leave a small buffer between provider
        // payment expiry and local stock-hold expiry.
        var remainingSeconds = Math.Floor(
            (localExpiresAtUtc -
             clock.GetUtcNow()).TotalSeconds) - 30;

        if (remainingSeconds < 300)
        {
            throw new InvalidOperationException(
                "Insufficient time remaining for checkout.");
        }

        return (int)Math.Min(
            remainingSeconds,
            options.Value.PaymentExpirySeconds);
    }

    private static void ValidateAmount(
        long amountMinor)
    {
        if (amountMinor < 100)
        {
            throw new InvalidOperationException(
                "Minimum payment amount is INR 1.");
        }
    }
}
