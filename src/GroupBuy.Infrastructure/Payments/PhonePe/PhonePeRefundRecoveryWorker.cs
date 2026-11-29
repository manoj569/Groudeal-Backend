using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundRecoveryWorker(
    IServiceScopeFactory scopes, IConfiguration configuration,
    IOptions<PhonePeOptions> options, ILogger<PhonePeRefundRecoveryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        Guid? cursor = null;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (options.Value.Enabled &&
                    configuration.GetValue<bool>("PhonePe:RefundRecoveryEnabled") &&
                    configuration.GetValue<bool>("PhonePe:WorkerEnabled") &&
                    configuration.GetValue<bool>("PhonePe:WebhookEnabled"))
                {
                    using var scope = scopes.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                    var environment = options.Value.Environment.Trim().ToUpperInvariant();
                    var account = configuration["PhonePe:MerchantAccountId"]?.Trim();
                    var query = db.PhonePeRefundLinks.AsNoTracking().Where(r =>
                        r.Status == PhonePeRefundLinkStatus.Pending &&
                        db.PhonePePaymentLinks.Any(p => p.Id == r.PhonePePaymentLinkId &&
                            p.Environment == environment && p.MerchantAccountId == account));
                    if (cursor.HasValue) query = query.Where(r => r.Id.CompareTo(cursor.Value) > 0);
                    var batch = await query.OrderBy(r => r.Id).Take(20)
                        .Select(r => new { r.Id, r.MerchantRefundId }).ToListAsync(ct);
                    if (batch.Count == 0) cursor = null;
                    foreach (var item in batch)
                    {
                        cursor = item.Id;
                        try { await RecoverAsync(item.MerchantRefundId, ct); }
                        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                        catch (Exception ex) { logger.LogWarning("PhonePe refund recovery item {Id} requires review: {Type}", item.Id, ex.GetType().Name); }
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning("PhonePe refund recovery scan failed: {Type}", ex.GetType().Name); }
            await Task.Delay(TimeSpan.FromSeconds(60), ct);
        }
    }

    private async Task RecoverAsync(string merchantRefundId, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<MarketplaceDb>();
        var refund = await services.GetRequiredService<IPhonePeRefundLinkService>().FindAsync(merchantRefundId, ct);
        if (refund is null || refund.Status != PhonePeRefundLinkStatus.Pending) return;
        var payment = await db.PhonePePaymentLinks.AsNoTracking().SingleAsync(p => p.Id == refund.PhonePePaymentLinkId, ct);
        var status = await services.GetRequiredService<IPhonePeRefundStatusService>().GetRefundStatusAsync(merchantRefundId, ct);
        if (status.Amount != refund.AmountMinor || refund.AmountMinor <= 0 ||
            refund.AmountMinor > payment.ExpectedAmountMinor ||
            string.IsNullOrWhiteSpace(status.RefundId) || status.RefundId.Length > 128 ||
            (refund.ProviderRefundId != null && refund.ProviderRefundId != status.RefundId) ||
            (status.OriginalMerchantOrderId != null && status.OriginalMerchantOrderId != payment.MerchantOrderId))
            throw new InvalidOperationException("Refund recovery reference or amount mismatch.");
        if (!status.IsCompleted && !status.IsFailed) return;
        await services.GetRequiredService<IPhonePeWebhookInboxService>().EnqueueAsync(
            new PhonePeWebhookPayload
            {
                Event = status.IsCompleted ? PhonePeWebhookEvents.RefundCompleted : PhonePeWebhookEvents.RefundFailed,
                Payload = new PhonePeWebhookEventData
                {
                    MerchantRefundId = merchantRefundId,
                    MerchantOrderId = payment.MerchantOrderId,
                    OriginalMerchantOrderId = payment.MerchantOrderId,
                    RefundId = status.RefundId
                }
            }, ct);
    }
}
