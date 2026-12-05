using System.Text.RegularExpressions;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePePaymentLinkService(
    MarketplaceDb db,
    TimeProvider clock,
    IConfiguration configuration,
    IOptions<PhonePeOptions> options)
    : IPhonePePaymentLinkService
{
    private const string ProviderName = "phonepe";
    public Task<PhonePePaymentLink> CreateForSellerActivationAsync(Guid id,CancellationToken ct=default)
        => CreateAsync(id,false,ct,true);

    public Task<PhonePePaymentLink> CreateForInstantOrderAsync(
        Guid instantOrderId,
        CancellationToken cancellationToken = default)
    {
        return CreateAsync(
            instantOrderId,
            true,
            cancellationToken);
    }

    public Task<PhonePePaymentLink> CreateForGroupOrderAsync(
        Guid paymentOrderId,
        CancellationToken cancellationToken = default)
    {
        return CreateAsync(
            paymentOrderId,
            false,
            cancellationToken);
    }

    private async Task<PhonePePaymentLink> CreateAsync(
        Guid localOrderId,
        bool isInstant,
        CancellationToken cancellationToken, bool isActivation=false)
    {
        if (localOrderId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid local order reference.");
        }

        var scope = GetScope();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Payment link creation requires its own transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        var merchantOrderId = isActivation ? $"GD-S-{localOrderId:N}" : isInstant
            ? $"GD-I-{localOrderId:N}"
            : $"GD-G-{localOrderId:N}";

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT pg_advisory_xact_lock(
                hashtextextended({merchantOrderId}, 0)
            )
            """,
            cancellationToken);

        var existing = await db.PhonePePaymentLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => isActivation ? x.SellerActivationId==localOrderId : isInstant
                    ? x.InstantOrderId == localOrderId
                    : x.PaymentOrderId == localOrderId,
                cancellationToken);

        if (existing is not null)
        {
            if (existing.Environment != scope.Environment ||
                existing.MerchantAccountId != scope.MerchantAccountId ||
                existing.MerchantOrderId != merchantOrderId)
            {
                throw new InvalidOperationException(
                    "Existing payment belongs to another provider scope.");
            }

            await transaction.CommitAsync(
                cancellationToken);

            return existing;
        }

        long amountMinor;

        var now = clock.GetUtcNow();

        if(isActivation)
        {
            var activation=await db.SellerActivations.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==localOrderId,cancellationToken)??throw new InvalidOperationException("Activation not found.");
            if(activation.State!=SellerActivationState.PendingPayment || activation.Source!=SellerActivationSource.Paid || activation.PaymentExpiresAtUtc<=now)
                throw new InvalidOperationException("Activation payment is unavailable.");
            amountMinor=activation.AmountMinor;
        }
        else if (isInstant)
        {
            var order = await db.Set<InstantOrder>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == localOrderId,
                    cancellationToken);

            if (order is null)
            {
                throw new InvalidOperationException(
                    "Instant order not found.");
            }

            if (order.Status !=
                    InstantOrderStatus.PendingPayment ||
                order.ExpiresAtUtc <= now ||
                order.Currency != "INR")
            {
                throw new InvalidOperationException(
                    "Instant order is not eligible for payment.");
            }

            amountMinor = TierPricing.Minor(
                order.TotalAmount);
        }
        else
        {
            var order = await db.Set<PaymentOrder>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == localOrderId,
                    cancellationToken);

            if (order is null)
            {
                throw new InvalidOperationException(
                    "Group payment order not found.");
            }

            if (!string.Equals(
                    order.Provider,
                    ProviderName,
                    StringComparison.OrdinalIgnoreCase) ||
                order.State != PaymentState.Creating ||
                order.ExpiresAtUtc <= now)
            {
                throw new InvalidOperationException(
                    "Group order is not eligible for PhonePe payment.");
            }

            amountMinor = order.MaximumAmountMinor;
        }

        if (amountMinor < 100)
        {
            throw new InvalidOperationException(
                "Payment amount must be at least 100 paise.");
        }

        var link = new PhonePePaymentLink
        {
            Id = Guid.NewGuid(),

            InstantOrderId = isInstant
                ? localOrderId
                : null,

            SellerActivationId = isActivation?localOrderId:null,
            PaymentOrderId = isInstant || isActivation
                ? null
                : localOrderId,

            Environment = scope.Environment,

            MerchantAccountId =
                scope.MerchantAccountId,

            MerchantOrderId = merchantOrderId,

            ExpectedAmountMinor = amountMinor,

            Currency = "INR",

            CreatedAtUtc = now
        };

        db.PhonePePaymentLinks.Add(link);

        await db.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        return link;
    }

    public async Task<PhonePePaymentLink?> FindAsync(
        string merchantOrderId,
        CancellationToken cancellationToken = default)
    {
        ValidateMerchantOrderId(merchantOrderId);

        var scope = GetScope();

        return await db.PhonePePaymentLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.Environment == scope.Environment &&
                    x.MerchantAccountId ==
                        scope.MerchantAccountId &&
                    x.MerchantOrderId == merchantOrderId,
                cancellationToken);
    }

    public async Task BindProviderOrderAsync(
        string merchantOrderId,
        string providerOrderId,
        CancellationToken cancellationToken = default)
    {
        ValidateMerchantOrderId(merchantOrderId);

        if (string.IsNullOrWhiteSpace(providerOrderId) ||
            providerOrderId.Length > 128 ||
            providerOrderId != providerOrderId.Trim())
        {
            throw new ArgumentException(
                "Invalid provider order reference.");
        }

        var scope = GetScope();
        if (db.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Provider binding requires its own transaction.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var link = await FindAsync(merchantOrderId, cancellationToken)
            ?? throw new InvalidOperationException("PhonePe payment link not found.");

        if (link.ProviderOrderId is not null && link.ProviderOrderId != providerOrderId)
            throw new InvalidOperationException("PhonePe provider order reference mismatch.");

        if (link.PaymentOrderId is Guid orderId)
        {
            // Update only the reference, preserving concurrent financial state transitions.
            var updated = await db.PaymentOrders.Where(o => o.Id == orderId &&
                o.Provider == ProviderName && o.MaximumAmountMinor == link.ExpectedAmountMinor &&
                (o.ProviderOrderId == null || o.ProviderOrderId == providerOrderId))
                .ExecuteUpdateAsync(setters => setters.SetProperty(o => o.ProviderOrderId, providerOrderId), cancellationToken);
            if (updated != 1)
                throw new InvalidOperationException("Local payment order mismatch.");
        }

        var now = clock.GetUtcNow();
        var affected = await db.PhonePePaymentLinks.Where(x => x.Id == link.Id && x.ProviderOrderId == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.ProviderOrderId, providerOrderId)
                .SetProperty(x => x.ProviderOrderCreatedAtUtc, (DateTimeOffset?)now), cancellationToken);
        if (affected != 1)
        {
            var existing = await FindAsync(merchantOrderId, cancellationToken);
            if (existing?.ProviderOrderId != providerOrderId)
                throw new InvalidOperationException("PhonePe provider order reference mismatch.");
        }
        await transaction.CommitAsync(cancellationToken);
    }

    private (
        string Environment,
        string MerchantAccountId) GetScope()
    {
        if (!options.Value.Enabled)
        {
            throw new InvalidOperationException(
                "PhonePe integration is disabled.");
        }

        options.Value.Validate();

        var environment = options.Value.Environment
            .Trim()
            .ToUpperInvariant();

        var merchantAccountId =
            configuration["PhonePe:MerchantAccountId"]
                ?.Trim();

        if (environment is not ("UAT" or "PRODUCTION"))
        {
            throw new InvalidOperationException(
                "Invalid PhonePe environment.");
        }

        if (string.IsNullOrWhiteSpace(merchantAccountId) ||
            merchantAccountId.Length > 128 ||
            string.Equals(
                merchantAccountId,
                "PENDING",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "PhonePe merchant account is not configured.");
        }

        return (environment, merchantAccountId);
    }

    private static void ValidateMerchantOrderId(
        string merchantOrderId)
    {
        if (string.IsNullOrWhiteSpace(merchantOrderId) ||
            !Regex.IsMatch(
                merchantOrderId,
                @"\A[A-Za-z0-9_-]{1,63}\z"))
        {
            throw new ArgumentException(
                "Invalid PhonePe merchant order reference.");
        }
    }
}
