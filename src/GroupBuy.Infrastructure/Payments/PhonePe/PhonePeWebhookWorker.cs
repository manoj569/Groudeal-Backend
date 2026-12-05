using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeWebhookWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IOptions<PhonePeOptions> options,
    IOptions<PhonePeWebhookOptions> webhookOptions,
    ILogger<PhonePeWebhookWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan IdleDelay =
        TimeSpan.FromSeconds(5);

    private static readonly TimeSpan ErrorDelay =
        TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled ||
            !webhookOptions.Value.WebhookEnabled ||
            !configuration.GetValue<bool>(
                "PhonePe:WorkerEnabled"))
        {
            logger.LogInformation(
                "PhonePe webhook worker is disabled.");

            return;
        }

        logger.LogInformation(
            "PhonePe webhook worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            PhonePeWebhookLease? lease = null;

            try
            {
                using var scope =
                    scopeFactory.CreateScope();

                var services = scope.ServiceProvider;

                var leaseService = services
                    .GetRequiredService<
                        IPhonePeWebhookLeaseService>();

                lease = await leaseService.AcquireAsync(
                    stoppingToken);

                if (lease is null)
                {
                    await Task.Delay(
                        IdleDelay,
                        stoppingToken);

                    continue;
                }

                var verificationService = services
                    .GetRequiredService<
                        IPhonePeWebhookVerificationService>();

                var verification =
                    await verificationService.VerifyAsync(
                        lease,
                        stoppingToken);

                if (verification.State is not
                    (PhonePeVerificationState.Completed or
                     PhonePeVerificationState.Failed))
                {
                    await RetryAsync(
                        lease,
                        stoppingToken);

                    await Task.Delay(
                        IdleDelay,
                        stoppingToken);

                    continue;
                }

                var marketplace = services
                    .GetRequiredService<Marketplace>();

                var reconciliation = services
                    .GetRequiredService<
                        IPhonePeReconciliationTransaction>();

                bool completed;

                if (verification.IsRefund)
                {
                    var refundLinks = services
                        .GetRequiredService<
                            IPhonePeRefundLinkService>();

                    completed =
                        await marketplace
                            .ReconcilePhonePeRefundAsync(
                                verification,
                                reconciliation,
                                refundLinks,
                                stoppingToken);
                }
                else
                {
                    var paymentLinks = services
                        .GetRequiredService<
                            IPhonePePaymentLinkService>();

                    var link =
                        await paymentLinks.FindAsync(
                            verification.MerchantReferenceId,
                            stoppingToken)
                        ?? throw new InvalidOperationException(
                            "Payment mapping not found.");

                    if (link.ExpectedAmountMinor != verification.AmountInPaise)
                        throw new InvalidOperationException("Verified payment amount mismatch.");

                    if (link.ProviderOrderId is null)
                        await paymentLinks.BindProviderOrderAsync(
                            verification.MerchantReferenceId,
                            verification.ProviderReferenceId, stoppingToken);

                    if(link.SellerActivationId.HasValue && !link.PaymentOrderId.HasValue && !link.InstantOrderId.HasValue)
                    {
                        completed=await marketplace.ReconcilePhonePeSellerActivation(verification,reconciliation,paymentLinks,stoppingToken);
                    }
                    else if (link.PaymentOrderId.HasValue &&
                        !link.InstantOrderId.HasValue)
                    {
                        completed =
                            await marketplace
                                .ReconcilePhonePeGroupPaymentAsync(
                                    verification,
                                    reconciliation,
                                    paymentLinks,
                                    stoppingToken);
                    }
                    else if (
                        link.InstantOrderId.HasValue &&
                        !link.PaymentOrderId.HasValue)
                    {
                        completed =
                            await marketplace
                                .ReconcilePhonePeInstantPaymentAsync(
                                    verification,
                                    reconciliation,
                                    paymentLinks,
                                    stoppingToken);
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            "Invalid payment mapping.");
                    }
                }

                if (completed)
                {
                    logger.LogInformation(
                        "PhonePe inbox event {InboxId} reconciled.",
                        lease.InboxId);
                }
                else
                {
                    logger.LogWarning(
                        "PhonePe inbox event {InboxId} was not committed.",
                        lease.InboxId);

                    await RetryAsync(
                        lease,
                        stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    "PhonePe processing failed for inbox {InboxId}. Error type: {ErrorType}",
                    lease?.InboxId,
                    exception.GetType().Name);

                if (lease is not null)
                {
                    await RetryAsync(
                        lease,
                        stoppingToken);
                }

                try
                {
                    await Task.Delay(
                        ErrorDelay,
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        logger.LogInformation(
            "PhonePe webhook worker stopped.");
    }

    private async Task RetryAsync(
        PhonePeWebhookLease lease,
        CancellationToken ct)
    {
        try
        {
            // Use a fresh scope to avoid retaining
            // failed transaction or tracked entity state.
            using var scope =
                scopeFactory.CreateScope();

            var leaseService = scope.ServiceProvider
                .GetRequiredService<
                    IPhonePeWebhookLeaseService>();

            var scheduled =
                await leaseService.RetryAsync(
                    lease.InboxId,
                    lease.LeaseToken,
                    ct);

            if (!scheduled)
            {
                logger.LogWarning(
                    "PhonePe inbox {InboxId} retry was not scheduled. Lease may have expired.",
                    lease.InboxId);
            }
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            // Expired lease recovery handles shutdown.
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "PhonePe inbox {InboxId} retry scheduling failed. Error type: {ErrorType}",
                lease.InboxId,
                exception.GetType().Name);
        }
    }
}
