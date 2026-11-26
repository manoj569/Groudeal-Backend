using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task Legacy_worker_excludes_PhonePe_financial_jobs()
    {
        var x = await Setup(10, true, disableWorker: true);
        using var f = x.Factory;
        using var admin = x.Admin;
        using var seller = x.Seller;
        using var customer = x.Customer;
        var order = await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync(
            "/api/v1/mvp/customer/orders", Checkout(x.Campaign, 1)));
        var refundOrder = await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync(
            "/api/v1/mvp/customer/orders", Checkout(x.Campaign, 1)));
        Guid refundId, webhookId;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var pending = await db.PaymentOrders.SingleAsync(o => o.Id == order.Id);
            pending.Provider = "phonepe";
            pending.ProviderOrderId = "synthetic-phonepe-" + order.Id.ToString("N");
            pending.State = PaymentState.Pending;
            pending.ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(10);
            pending.RetryAtUtc = null;
            var captured = await db.PaymentOrders.SingleAsync(o => o.Id == refundOrder.Id);
            captured.Provider = "phonepe";
            captured.ProviderOrderId = "synthetic-phonepe-" + refundOrder.Id.ToString("N");
            captured.ProviderPaymentId = "synthetic-payment-" + refundOrder.Id.ToString("N");
            captured.CapturedAtUtc = DateTimeOffset.UtcNow;
            captured.State = PaymentState.RefundPending;
            captured.FinalAmountMinor = 0;
            var refund = new PaymentRefund { PaymentOrderId = captured.Id, AmountMinor = captured.MaximumAmountMinor, Reason = "synthetic_isolation", State = RefundState.Pending };
            var webhook = new PaymentWebhook { Provider = "phonepe", EventId = Guid.NewGuid().ToString("N"), PayloadHash = new string('a', 64), ProviderOrderId = pending.ProviderOrderId, ReceivedAtUtc = DateTimeOffset.UtcNow };
            db.PaymentRefunds.Add(refund);
            db.PaymentWebhooks.Add(webhook);
            await db.SaveChangesAsync();
            refundId = refund.Id;
            webhookId = webhook.Id;
        }
        await using (var scope = f.Services.CreateAsyncScope())
        {
            Assert.Equal("Sandbox", scope.ServiceProvider.GetRequiredService<IPaymentGateway>().Name);
            await scope.ServiceProvider.GetRequiredService<IPhaseOne>().Process(default);
        }
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var pending = await db.PaymentOrders.SingleAsync(o => o.Id == order.Id);
            var refund = await db.PaymentRefunds.SingleAsync(r => r.Id == refundId);
            var webhook = await db.PaymentWebhooks.SingleAsync(w => w.Id == webhookId);
            Assert.Equal(PaymentState.Pending, pending.State);
            Assert.Null(pending.CapturedAtUtc);
            Assert.Equal(RefundState.Pending, refund.State);
            Assert.Null(refund.ProviderRefundId);
            Assert.Null(webhook.ProcessedAtUtc);
            Assert.False(await db.PilotJobs.AnyAsync(j =>
                (j.ItemId == order.Id && j.Stage == "payment_reconciliation") ||
                (j.ItemId == refundId && j.Stage == "refund_processing") ||
                (j.ItemId == webhookId && j.Stage == "webhook_reconciliation")));
        }
    }
}
