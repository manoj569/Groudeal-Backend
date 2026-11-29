using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Theory]
    [InlineData("dispatch-full")]
    [InlineData("dispatch-partial")]
    [InlineData("dispatch-existing")]
    [InlineData("COMPLETED")]
    [InlineData("FAILED")]
    [InlineData("PENDING")]
    [InlineData("mismatch")]
    public async Task PhonePe_refund_workers_preserve_financial_state(string scenario)
    {
        var x = await Setup(4, true, disableWorker: true);
        using var f = x.Factory;
        using var admin = x.Admin;
        using var seller = x.Seller;
        using var customer = x.Customer;
        var order = await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync(
            "/api/v1/mvp/customer/orders", Checkout(x.Campaign, 1)));
        var dispatch = scenario.StartsWith("dispatch", StringComparison.Ordinal);
        var account = "refund-worker-" + order.Id.ToString("N");
        var merchant = "GD-G-" + order.Id.ToString("N");
        var provider = "TEST-" + order.Id.ToString("N");
        var refundMerchant = "GD-R-" + Guid.NewGuid().ToString("N");
        var refundProvider = "REF-" + Guid.NewGuid().ToString("N");
        var paymentId = Guid.NewGuid();
        var refundId = Guid.NewGuid();
        var amount = scenario == "dispatch-partial" ? order.MaximumAmountMinor / 2 : order.MaximumAmountMinor;
        var now = DateTimeOffset.UtcNow;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var local = await db.PaymentOrders.SingleAsync(o => o.Id == order.Id);
            local.Provider = "phonepe";
            local.ProviderOrderId = provider;
            local.ProviderPaymentId = "phonepe-order:" + provider;
            local.CapturedAtUtc = now;
            local.ReconciledAtUtc = now;
            local.State = PaymentState.RefundPending;
            local.FinalAmountMinor = 0;
            local.RefundedMinor = 0;
            db.PhonePePaymentLinks.Add(new PhonePePaymentLink { Id = paymentId, PaymentOrderId = order.Id,
                Environment = "UAT", MerchantAccountId = account, MerchantOrderId = merchant,
                ProviderOrderId = provider, ExpectedAmountMinor = order.MaximumAmountMinor, Currency = "INR",
                CreatedAtUtc = now, ProviderOrderCreatedAtUtc = now });
            db.PaymentRefunds.Add(new PaymentRefund { Id = refundId, PaymentOrderId = order.Id,
                AmountMinor = amount, Reason = "worker-test", State = RefundState.Pending, CreatedAt = now, UpdatedAt = now });
            db.PhonePeRefundLinks.Add(new PhonePeRefundLink { PhonePePaymentLinkId = paymentId,
                PaymentRefundId = refundId, MerchantRefundId = refundMerchant, AmountMinor = amount,
                Reason = "worker-test", IdempotencyKey = "worker-test", CreatedAtUtc = now,
                Status = dispatch && scenario != "dispatch-existing" ? PhonePeRefundLinkStatus.Created : PhonePeRefundLinkStatus.Pending });
            await db.SaveChangesAsync();
        }
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["PhonePe:MerchantAccountId"] = account, ["PhonePe:WorkerEnabled"] = "true",
            ["PhonePe:WebhookEnabled"] = "true", ["PhonePe:RefundDispatchEnabled"] = "true",
            ["PhonePe:RefundRecoveryEnabled"] = "true" }).Build();
        var options = Options.Create(new PhonePeOptions { Enabled = true, Environment = "UAT", ClientId = "SYNTHETIC", ClientSecret = "SYNTHETIC", ClientVersion = 1 });
        var fake = new RefundWorkerFake(provider, order.MaximumAmountMinor, refundProvider, merchant, amount, scenario);
        var services = new ServiceCollection();
        services.AddDbContext<MarketplaceDb>(o => o.UseNpgsql(fixture.Connection));
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton<IOptions<PhonePeOptions>>(options);
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<IPhonePeOrderStatusService>(fake);
        services.AddSingleton<IPhonePeRefundService>(fake);
        services.AddSingleton<IPhonePeRefundStatusService>(fake);
        services.AddScoped<IPhonePePaymentLinkService, PhonePePaymentLinkService>();
        services.AddScoped<IPhonePeRefundLinkService, PhonePeRefundLinkService>();
        services.AddScoped<IPhonePeWebhookInboxService, PhonePeWebhookInboxService>();
        await using var root = services.BuildServiceProvider();
        using Microsoft.Extensions.Hosting.BackgroundService worker = dispatch
            ? new PhonePeRefundDispatchWorker(root.GetRequiredService<IServiceScopeFactory>(), config, options, NullLogger<PhonePeRefundDispatchWorker>.Instance)
            : new PhonePeRefundRecoveryWorker(root.GetRequiredService<IServiceScopeFactory>(), config, options, NullLogger<PhonePeRefundRecoveryWorker>.Instance);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await worker.StartAsync(timeout.Token);
        try
        {
            if (scenario == "dispatch-existing") await Task.Delay(1000, timeout.Token);
            else await fake.Called.Task.WaitAsync(timeout.Token);
            if (scenario is "dispatch-full" or "dispatch-partial" or "COMPLETED" or "FAILED")
            {
                while (true)
                {
                    await using var scope = root.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                    var done = dispatch
                        ? await db.PhonePeRefundLinks.AnyAsync(r => r.MerchantRefundId == refundMerchant && r.ProviderRefundId == refundProvider, timeout.Token)
                        : await db.PhonePeWebhookEvents.AnyAsync(e => e.MerchantRefundId == refundMerchant, timeout.Token);
                    if (done) break;
                    await Task.Delay(50, timeout.Token);
                }
            }
        }
        finally { await worker.StopAsync(CancellationToken.None); }
        await using var verify = root.CreateAsyncScope();
        var store = verify.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var link = await store.PhonePeRefundLinks.SingleAsync(r => r.MerchantRefundId == refundMerchant);
        Assert.Equal(PhonePeRefundLinkStatus.Pending, link.Status);
        Assert.Equal(scenario is "dispatch-full" or "dispatch-partial" ? 1 : 0, fake.DispatchCalls);
        var events = await store.PhonePeWebhookEvents.Where(e => e.MerchantRefundId == refundMerchant).ToListAsync();
        if (scenario is "COMPLETED" or "FAILED")
            Assert.Equal(scenario == "COMPLETED" ? PhonePeWebhookEvents.RefundCompleted : PhonePeWebhookEvents.RefundFailed, Assert.Single(events).EventType);
        else Assert.Empty(events);
        Assert.Equal(0L, (await store.PaymentOrders.SingleAsync(o => o.Id == order.Id)).RefundedMinor);
        Assert.Equal(RefundState.Pending, (await store.PaymentRefunds.SingleAsync(r => r.Id == refundId)).State);
    }

    private sealed class RefundWorkerFake(string provider, long captured, string refundProvider, string merchant, long amount, string scenario)
        : IPhonePeOrderStatusService, IPhonePeRefundService, IPhonePeRefundStatusService
    {
        public TaskCompletionSource<bool> Called { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int DispatchCalls;
        public Task<PhonePeOrderStatusResponse> GetOrderStatusAsync(string merchantOrderId, CancellationToken cancellationToken = default)
            => Task.FromResult(new PhonePeOrderStatusResponse { OrderId = provider, Amount = captured, State = "COMPLETED" });
        public Task<PhonePeRefundResponse> InitiateRefundAsync(string merchantRefundId, string originalMerchantOrderId, long amountInPaise, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref DispatchCalls);
            Called.TrySetResult(true);
            return Task.FromResult(new PhonePeRefundResponse { RefundId = refundProvider, Amount = amountInPaise, State = "PENDING" });
        }
        public Task<PhonePeRefundStatusResponse> GetRefundStatusAsync(string merchantRefundId, CancellationToken cancellationToken = default)
        {
            Called.TrySetResult(true);
            return Task.FromResult(new PhonePeRefundStatusResponse { RefundId = refundProvider, OriginalMerchantOrderId = merchant,
                Amount = amount + (scenario == "mismatch" ? 1 : 0), State = scenario == "mismatch" ? "COMPLETED" : scenario });
        }
    }
}
