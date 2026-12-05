using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundDispatchWorker(
    IServiceScopeFactory scopes, IConfiguration config,
    IOptions<PhonePeOptions> options, ILogger<PhonePeRefundDispatchWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            if (options.Value.Enabled && config.GetValue<bool>("PhonePe:RefundDispatchEnabled") &&
                config.GetValue<bool>("PhonePe:WorkerEnabled") && config.GetValue<bool>("PhonePe:WebhookEnabled"))
            {
                try { await ScanAsync(ct); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
                catch (Exception ex) { logger.LogWarning("PhonePe refund scan failed: {Type}", ex.GetType().Name); }
            }
            await Task.Delay(TimeSpan.FromSeconds(60), ct);
        }
    }

    private async Task ScanAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var environment = options.Value.Environment.Trim().ToUpperInvariant();
        var account = config["PhonePe:MerchantAccountId"]?.Trim();
        var payments = db.PhonePePaymentLinks.Where(p => p.Environment == environment && p.MerchantAccountId == account && p.ProviderOrderId != null);
        var groups = await db.PaymentRefunds.AsNoTracking().Where(r => r.State == RefundState.Pending &&
            db.PaymentOrders.Any(o => o.Id == r.PaymentOrderId && o.Provider == "phonepe" && o.CapturedAtUtc != null && o.RefundedMinor >= 0 && r.AmountMinor <= o.MaximumAmountMinor - o.RefundedMinor) &&
            payments.Any(p => p.PaymentOrderId == r.PaymentOrderId) && !db.PhonePeRefundLinks.Any(l => l.PaymentRefundId == r.Id))
            .OrderBy(r => r.CreatedAt).Take(10).Select(r => r.Id).ToListAsync(ct);
        var instant = await db.InstantOrders.AsNoTracking().Where(o => o.Status == InstantOrderStatus.RefundPending && o.PaidAtUtc != null &&
            payments.Any(p => p.InstantOrderId == o.Id && !db.PhonePeRefundLinks.Any(l => l.PhonePePaymentLinkId == p.Id)))
            .OrderBy(o => o.CreatedAt).Take(10).Select(o => o.Id).ToListAsync(ct);
        foreach (var id in groups) await RunItemAsync(async (s, token) => { await s.GetRequiredService<IPhonePeRefundLinkService>().CreateForGroupRefundAsync(id, token); }, ct);
        foreach (var id in instant) await RunItemAsync(async (s, token) => { await s.GetRequiredService<IPhonePeRefundLinkService>().CreateForInstantRefundAsync(id, "instant-full-refund", token); }, ct);
        var activations=await db.SellerActivations.AsNoTracking().Where(a=>a.State==SellerActivationState.RefundRequired && a.VerifiedAtUtc!=null && payments.Any(p=>p.SellerActivationId==a.Id && !db.PhonePeRefundLinks.Any(r=>r.PhonePePaymentLinkId==p.Id))).OrderBy(a=>a.CreatedAt).Take(10).Select(a=>a.Id).ToArrayAsync(ct);
        foreach(var id in activations)await RunItemAsync(async(s,token)=>{await s.GetRequiredService<IPhonePeRefundLinkService>().CreateForSellerActivationAsync(id,token);},ct);
        var ready = await db.PhonePeRefundLinks.AsNoTracking().Where(r => r.Status == PhonePeRefundLinkStatus.Created && payments.Any(p => p.Id == r.PhonePePaymentLinkId))
            .OrderBy(r => r.CreatedAtUtc).Take(20).Select(r => r.Id).ToListAsync(ct);
        foreach (var id in ready) await RunItemAsync((s, token) => DispatchAsync(s, id, token), ct);
    }

    private async Task RunItemAsync(Func<IServiceProvider, CancellationToken, Task> action, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        try { await action(scope.ServiceProvider, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { logger.LogWarning("PhonePe refund item requires review: {Type}", ex.GetType().Name); }
    }

    private static async Task DispatchAsync(IServiceProvider services, Guid id, CancellationToken ct)
    {
        var db = services.GetRequiredService<MarketplaceDb>();
        var clock = services.GetRequiredService<TimeProvider>();
        var refund = await db.PhonePeRefundLinks.AsNoTracking().SingleAsync(r => r.Id == id, ct);
        var payment = await db.PhonePePaymentLinks.AsNoTracking().SingleAsync(p => p.Id == refund.PhonePePaymentLinkId, ct);
        var scoped = await services.GetRequiredService<IPhonePePaymentLinkService>().FindAsync(payment.MerchantOrderId, ct);
        if (scoped?.Id != payment.Id || refund.AmountMinor <= 0 || refund.AmountMinor > payment.ExpectedAmountMinor || payment.ProviderOrderId == null) throw new InvalidOperationException("Refund scope mismatch.");
        var status = await services.GetRequiredService<IPhonePeOrderStatusService>().GetOrderStatusAsync(payment.MerchantOrderId, ct);
        if (!status.IsCompleted || status.Amount != payment.ExpectedAmountMinor || status.OrderId != payment.ProviderOrderId) throw new InvalidOperationException("Original payment mismatch.");
        if (refund.PaymentRefundId is Guid rid)
        {
            if (!await db.PaymentRefunds.AnyAsync(r => r.Id == rid && r.PaymentOrderId == payment.PaymentOrderId && r.State == RefundState.Pending && r.AmountMinor == refund.AmountMinor && db.PaymentOrders.Any(o => o.Id == r.PaymentOrderId && o.Provider == "phonepe" && o.CapturedAtUtc != null && o.ProviderOrderId == payment.ProviderOrderId && o.MaximumAmountMinor == payment.ExpectedAmountMinor && r.AmountMinor <= o.MaximumAmountMinor - o.RefundedMinor), ct)) throw new InvalidOperationException("Group refund is not eligible.");
        }
        else if(payment.SellerActivationId is {} activationId){if(refund.Reason!="activation_payment_refund" || refund.AmountMinor!=payment.ExpectedAmountMinor || !await db.SellerActivations.AnyAsync(a=>a.Id==activationId && a.Source==SellerActivationSource.Paid && a.State==SellerActivationState.RefundRequired && a.VerifiedAtUtc!=null && a.AmountMinor==refund.AmountMinor,ct))throw new InvalidOperationException("Activation refund is not eligible.");}
        else if (!await db.InstantOrders.AnyAsync(o => o.Id == payment.InstantOrderId && o.Status == InstantOrderStatus.RefundPending && o.PaidAtUtc != null && o.Currency == "INR", ct) || refund.AmountMinor != payment.ExpectedAmountMinor) throw new InvalidOperationException("Instant refund is not eligible.");
        // Persist dispatch intent. Pending is deliberately never automatically sent again.
        var acquired = await db.PhonePeRefundLinks.Where(r => r.Id == id && r.Status == PhonePeRefundLinkStatus.Created && r.ProviderRefundId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, PhonePeRefundLinkStatus.Pending).SetProperty(r => r.UpdatedAtUtc, (DateTimeOffset?)clock.GetUtcNow()), ct);
        if (acquired != 1) return;
        var response = await services.GetRequiredService<IPhonePeRefundService>().InitiateRefundAsync(refund.MerchantRefundId, payment.MerchantOrderId, refund.AmountMinor, ct);
        if (response.Amount != refund.AmountMinor || string.IsNullOrWhiteSpace(response.RefundId) || response.RefundId.Length > 128) throw new InvalidOperationException("Refund response mismatch.");
        await db.PhonePeRefundLinks.Where(r => r.Id == id && r.Status == PhonePeRefundLinkStatus.Pending && (r.ProviderRefundId == null || r.ProviderRefundId == response.RefundId))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ProviderRefundId, response.RefundId).SetProperty(r => r.UpdatedAtUtc, (DateTimeOffset?)clock.GetUtcNow()), ct);
        // Only independently verified status may complete a refund.
    }
}
