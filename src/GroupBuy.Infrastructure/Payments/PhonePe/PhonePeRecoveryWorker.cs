using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRecoveryWorker(
    IServiceScopeFactory scopes, IConfiguration configuration,
    IOptions<PhonePeOptions> options, ILogger<PhonePeRecoveryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!options.Value.Enabled ||
            !configuration.GetValue<bool>("PhonePe:RecoveryEnabled") ||
            !configuration.GetValue<bool>("PhonePe:WorkerEnabled") ||
            !configuration.GetValue<bool>("PhonePe:WebhookEnabled")) return;

        // Cursor prevents a persistent pending order from starving later orders.
        Guid? cursor = null;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var environment = options.Value.Environment.Trim().ToUpperInvariant();
                var account = configuration["PhonePe:MerchantAccountId"]?.Trim();
                var query = db.PhonePePaymentLinks.AsNoTracking().Where(x =>
                    x.Environment == environment && x.MerchantAccountId == account &&
                    (x.CheckoutState == PhonePeCheckoutState.Initiating ||
                     x.CheckoutState == PhonePeCheckoutState.Unknown ||
                     x.CheckoutState == PhonePeCheckoutState.Ready));
                if (cursor.HasValue) query = query.Where(x => x.Id.CompareTo(cursor.Value) > 0);
                var ids = await query.OrderBy(x => x.Id).Select(x => x.MerchantOrderId).Take(20).ToListAsync(ct);
                if (ids.Count == 0) cursor = null;
                foreach (var id in ids)
                {
                    using var itemScope = scopes.CreateScope();
                    var services = itemScope.ServiceProvider;
                    var links = services.GetRequiredService<IPhonePePaymentLinkService>();
                    try
                    {
                        var link = await links.FindAsync(id, ct);
                        if (link is null) continue;
                        cursor = link.Id;
                        var status = await services.GetRequiredService<IPhonePeOrderStatusService>().GetOrderStatusAsync(id, ct);
                        if (status.Amount != link.ExpectedAmountMinor ||
                            (link.ProviderOrderId != null && link.ProviderOrderId != status.OrderId))
                            throw new InvalidOperationException("Recovery payment mismatch.");
                        if (!status.IsCompleted && !status.IsFailed) continue;
                        await links.BindProviderOrderAsync(id, status.OrderId, ct);
                        await services.GetRequiredService<IPhonePeWebhookInboxService>().EnqueueAsync(
                            new PhonePeWebhookPayload { Event = status.IsCompleted ? PhonePeWebhookEvents.OrderCompleted : PhonePeWebhookEvents.OrderFailed,
                                Payload = new PhonePeWebhookEventData { MerchantOrderId = id, OrderId = status.OrderId } }, ct);
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                    catch (Exception ex) { logger.LogWarning("PhonePe recovery failed. Error type: {Type}", ex.GetType().Name); }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning("PhonePe recovery scan failed. Error type: {Type}", ex.GetType().Name); }
            await Task.Delay(TimeSpan.FromSeconds(60), ct);
        }
    }
}
