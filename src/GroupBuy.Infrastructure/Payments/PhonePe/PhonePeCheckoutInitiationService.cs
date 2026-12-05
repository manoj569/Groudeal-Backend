using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeCheckoutInitiationService(
    MarketplaceDb db,
    TimeProvider clock,
    IConfiguration configuration,
    IDataProtectionProvider protection,
    PhonePeCheckoutPreparationService preparation,
    IPhonePePaymentLinkService paymentLinks,
    IPhonePeClient phonePeClient)
{
    private IDataProtector CheckoutProtector(Guid linkId)
        => protection.CreateProtector(
            "Groudeal.PhonePe.CheckoutUrl.v1",
            linkId.ToString("N"));
    public Task<PhonePeCheckoutResult> InitiateSellerActivationAsync(Guid ownerId,Guid activationId,CancellationToken ct=default)
        => InitiateAsync(ownerId,activationId,false,ct,true);

    public Task<PhonePeCheckoutResult> InitiateInstantAsync(
        Guid customerId, Guid orderId,
        CancellationToken cancellationToken = default)
        => InitiateAsync(customerId, orderId, true, cancellationToken);

    public Task<PhonePeCheckoutResult> InitiateGroupAsync(
        Guid customerId, Guid orderId,
        CancellationToken cancellationToken = default)
        => InitiateAsync(customerId, orderId, false, cancellationToken);

    private async Task<PhonePeCheckoutResult> InitiateAsync(
        Guid customerId, Guid orderId, bool isInstant,
        CancellationToken cancellationToken, bool isActivation=false)
    {
        Task<PhonePePreparedCheckout> PrepareAsync() => isActivation ? preparation.PrepareSellerActivationAsync(customerId,orderId,cancellationToken) : isInstant
            ? preparation.PrepareInstantAsync(customerId, orderId, cancellationToken)
            : preparation.PrepareGroupAsync(customerId, orderId, cancellationToken);

        var prepared = await PrepareAsync();

        var link = await paymentLinks.FindAsync(
            prepared.MerchantOrderId,
            cancellationToken)
            ?? throw new InvalidOperationException(
                "Payment mapping not found.");

        ValidateMapping(link, prepared);

        var allowedHosts = GetAllowedHosts();

        if (link.CheckoutState !=
                PhonePeCheckoutState.NotStarted)
        {
            return BuildResult(
                link,
                prepared,
                allowedHosts);
        }

        // An existing provider reference must never
        // trigger another payment creation request.
        if (link.ProviderOrderId is not null)
        {
            return new PhonePeCheckoutResult(
                orderId,
                link.MerchantOrderId,
                PhonePeCheckoutState.Unknown,
                null,
                null,
                link.ExpectedAmountMinor,
                link.Currency,
                isInstant){SellerActivationId=prepared.SellerActivationId};
        }

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Checkout initiation requires no ambient transaction.");
        }

        var startedAt = clock.GetUtcNow();

        // Atomic compare-and-set. Only one request
        // can acquire permission to contact PhonePe.
        var acquired = await db.PhonePePaymentLinks
            .Where(x =>
                x.Id == link.Id &&
                x.CheckoutState ==
                    PhonePeCheckoutState.NotStarted &&
                x.ProviderOrderId == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.CheckoutState,
                        PhonePeCheckoutState.Initiating)
                    .SetProperty(
                        x => x.InitiationStartedAtUtc,
                        (DateTimeOffset?)startedAt),
                cancellationToken);

        if (acquired != 1)
        {
            var existing = await paymentLinks.FindAsync(
                prepared.MerchantOrderId,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    "Payment mapping not found.");

            ValidateMapping(existing, prepared);

            return BuildResult(
                existing,
                prepared,
                allowedHosts);
        }

        try
        {
            // Revalidate the order immediately before
            // contacting the payment provider.
            var current = await PrepareAsync();

            ValidateMapping(link, current);

            if (current.ProviderOrderId is not null)
            {
                throw new InvalidOperationException(
                    "Provider payment already exists.");
            }

            var response =
                await phonePeClient.CreatePaymentAsync(
                    current.MerchantOrderId,
                    current.AmountMinor,
                    current.ExpirySeconds,
                    cancellationToken);

            if (string.IsNullOrWhiteSpace(response.OrderId) ||
                response.OrderId.Length > 128 ||
                response.OrderId != response.OrderId.Trim())
            {
                throw new InvalidOperationException(
                    "Invalid provider order reference.");
            }

            // Preserve the provider reference even if
            // checkout URL validation subsequently fails.
            await paymentLinks.BindProviderOrderAsync(
                current.MerchantOrderId,
                response.OrderId,
                cancellationToken);

            if (!string.Equals(
                    response.State,
                    "PENDING",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Provider payment requires reconciliation.");
            }

            ValidateCheckoutUrl(
                response.RedirectUrl,
                allowedHosts);

            // PhonePe expiry is expected in Unix
            // epoch milliseconds.
            var providerExpiry =
                DateTimeOffset.FromUnixTimeMilliseconds(
                    response.ExpireAt);

            var completedAt = clock.GetUtcNow();

            if (providerExpiry <= completedAt ||
                providerExpiry > current.LocalExpiresAtUtc)
            {
                throw new InvalidOperationException(
                    "Invalid provider checkout expiry.");
            }

            var encryptedUrl = CheckoutProtector(link.Id)
                .Protect(response.RedirectUrl);

            if (encryptedUrl.Length > 4096)
            {
                throw new InvalidOperationException(
                    "Protected checkout URL exceeds storage limit.");
            }

            // Save the encrypted checkout URL only
            // if this initiation still owns the state.
            var saved = await db.PhonePePaymentLinks
                .Where(x =>
                    x.Id == link.Id &&
                    x.CheckoutState ==
                        PhonePeCheckoutState.Initiating &&
                    x.ProviderOrderId == response.OrderId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            x => x.CheckoutState,
                            PhonePeCheckoutState.Ready)
                        .SetProperty(
                            x => x.CheckoutUrl,
                            encryptedUrl)
                        .SetProperty(
                            x => x.CheckoutExpiresAtUtc,
                            (DateTimeOffset?)providerExpiry)
                        .SetProperty(
                            x => x.InitiationCompletedAtUtc,
                            (DateTimeOffset?)completedAt),
                    cancellationToken);

            if (saved != 1)
            {
                throw new InvalidOperationException(
                    "Checkout initiation state changed.");
            }

            // Do not return the payment URL if the
            // local order has become ineligible.
            var finalOrder =
                await PrepareAsync();

            var finalLink = await paymentLinks.FindAsync(
                finalOrder.MerchantOrderId,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    "Payment mapping not found.");

            ValidateMapping(finalLink, finalOrder);

            return BuildResult(
                finalLink,
                finalOrder,
                allowedHosts);
        }
        catch
        {
            // A timeout does not prove that PhonePe
            // failed to create the payment.
            // Never automatically reset to NotStarted.
            using var recoveryTimeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(10));

            try
            {
                await db.PhonePePaymentLinks
                    .Where(x =>
                        x.Id == link.Id &&
                        x.CheckoutState ==
                            PhonePeCheckoutState.Initiating)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            x => x.CheckoutState,
                            PhonePeCheckoutState.Unknown),
                        recoveryTimeout.Token);
            }
            catch
            {
                // If persistence is unavailable,
                // Initiating remains non-retryable.
                // Recovery must inspect it later.
            }

            throw;
        }
    }

    private PhonePeCheckoutResult BuildResult(
        PhonePePaymentLink link,
        PhonePePreparedCheckout prepared,
        HashSet<string> allowedHosts)
    {
        string? checkoutUrl = null;

        var state = link.CheckoutState;

        if (state == PhonePeCheckoutState.Ready)
        {
            var now = clock.GetUtcNow();

            if (link.CheckoutExpiresAtUtc is null ||
                link.CheckoutExpiresAtUtc <= now ||
                prepared.LocalExpiresAtUtc <= now)
            {
                state = PhonePeCheckoutState.Closed;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(
                        link.CheckoutUrl))
                {
                    throw new InvalidOperationException(
                        "Checkout URL is unavailable.");
                }

                checkoutUrl = CheckoutProtector(link.Id)
                    .Unprotect(link.CheckoutUrl);

                ValidateCheckoutUrl(
                    checkoutUrl,
                    allowedHosts);
            }
        }

        return new PhonePeCheckoutResult(
            prepared.LocalOrderId,
            link.MerchantOrderId,
            state,
            checkoutUrl,
            link.CheckoutExpiresAtUtc,
            link.ExpectedAmountMinor,
            link.Currency,
            prepared.IsInstantOrder){SellerActivationId=prepared.SellerActivationId};
    }

    private static void ValidateMapping(
        PhonePePaymentLink link,
        PhonePePreparedCheckout prepared)
    {
        if(prepared.SellerActivationId is {} activationId)
        {
            if(link.SellerActivationId!=activationId || link.InstantOrderId!=null || link.PaymentOrderId!=null || link.MerchantOrderId!=prepared.MerchantOrderId || link.ExpectedAmountMinor!=prepared.AmountMinor || link.Currency!="INR")
                throw new InvalidOperationException("Invalid activation checkout mapping.");
            return;
        }
        if(link.SellerActivationId!=null)throw new InvalidOperationException("Activation cannot be used as a product checkout.");
        if ((prepared.IsInstantOrder &&
                (link.InstantOrderId != prepared.LocalOrderId ||
                 link.PaymentOrderId is not null)) ||
            (!prepared.IsInstantOrder &&
                (link.PaymentOrderId != prepared.LocalOrderId ||
                 link.InstantOrderId is not null)) ||
            link.MerchantOrderId != prepared.MerchantOrderId ||
            link.ExpectedAmountMinor != prepared.AmountMinor ||
            link.Currency != "INR")
        {
            throw new InvalidOperationException(
                "Invalid checkout payment mapping.");
        }
    }

    private HashSet<string> GetAllowedHosts()
    {
        var configured =
            configuration["PhonePe:AllowedCheckoutHosts"];

        var hosts = new HashSet<string>(
            (configured ?? "")
                .Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);

        if (hosts.Count == 0 ||
            hosts.Any(host =>
                Uri.CheckHostName(host) !=
                    UriHostNameType.Dns ||
                host.Contains('*')))
        {
            throw new InvalidOperationException(
                "PhonePe checkout hosts are not configured.");
        }

        return hosts;
    }

    private static void ValidateCheckoutUrl(
        string checkoutUrl,
        HashSet<string> allowedHosts)
    {
        if (string.IsNullOrWhiteSpace(checkoutUrl) ||
            !Uri.TryCreate(
                checkoutUrl,
                UriKind.Absolute,
                out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !uri.IsDefaultPort ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !allowedHosts.Contains(uri.IdnHost))
        {
            throw new InvalidOperationException(
                "Untrusted PhonePe checkout URL.");
        }
    }
}
