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
    [InlineData("COMPLETED", false, true)]
    [InlineData("FAILED", false, true)]
    [InlineData("PENDING", false, false)]
    [InlineData("COMPLETED", true, false)]
    public async Task PhonePe_recovery_scans_unknown_checkout(string state, bool mismatch, bool expectedEvent)
    {
        var x = await Setup(10, true, disableWorker: true);
        using var f = x.Factory;
        using var admin = x.Admin;
        using var seller = x.Seller;
        using var customer = x.Customer;
        var order = await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync(
            "/api/v1/mvp/customer/orders", Checkout(x.Campaign, 1)));
        var merchant = "GD-G-" + order.Id.ToString("N");
        var account = "recovery-test-" + order.Id.ToString("N");
        var provider = "synthetic-" + order.Id.ToString("N");
        long amount;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var local = await db.PaymentOrders.SingleAsync(o => o.Id == order.Id);
            local.Provider = "phonepe";
            local.ProviderOrderId = null;
            local.State = PaymentState.Creating;
            amount = local.MaximumAmountMinor;
            db.PhonePePaymentLinks.Add(new PhonePePaymentLink
            {
                PaymentOrderId = order.Id, Environment = "UAT", MerchantAccountId = account,
                MerchantOrderId = merchant, ExpectedAmountMinor = amount, Currency = "INR",
                CreatedAtUtc = DateTimeOffset.UtcNow, CheckoutState = PhonePeCheckoutState.Unknown,
                InitiationStartedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1)
            });
            await db.SaveChangesAsync();
        }
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PhonePe:MerchantAccountId"] = account,
            ["PhonePe:RecoveryEnabled"] = "true",
            ["PhonePe:WorkerEnabled"] = "true",
            ["PhonePe:WebhookEnabled"] = "true"
        }).Build();
        var options = Options.Create(new PhonePeOptions { Enabled = true, Environment = "UAT", ClientId = "SYNTHETIC", ClientSecret = "SYNTHETIC", ClientVersion = 1 });
        var fake = new RecoveryScanStatus(provider, amount + (mismatch ? 1 : 0), state);
        var services = new ServiceCollection();
        services.AddDbContext<MarketplaceDb>(o => o.UseNpgsql(fixture.Connection));
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton<IOptions<PhonePeOptions>>(options);
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<IPhonePeOrderStatusService>(fake);
        services.AddScoped<IPhonePePaymentLinkService, PhonePePaymentLinkService>();
        services.AddScoped<IPhonePeWebhookInboxService, PhonePeWebhookInboxService>();
        await using var root = services.BuildServiceProvider();
        using var worker = new PhonePeRecoveryWorker(root.GetRequiredService<IServiceScopeFactory>(), config, options, NullLogger<PhonePeRecoveryWorker>.Instance);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await worker.StartAsync(timeout.Token);
        try
        {
            await fake.Called.Task.WaitAsync(timeout.Token);
            // Terminal cases wait for the durable inbox write, not merely the provider call.
            if (expectedEvent)
            {
                while (true)
                {
                    await using var scope = root.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                    if (await db.PhonePeWebhookEvents.AnyAsync(e => e.MerchantOrderId == merchant, timeout.Token)) break;
                    await Task.Delay(50, timeout.Token);
                }
            }
        }
        finally { await worker.StopAsync(CancellationToken.None); }
        await using var verify = root.CreateAsyncScope();
        var store = verify.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var events = await store.PhonePeWebhookEvents.Where(e => e.MerchantOrderId == merchant).ToListAsync();
        if (expectedEvent)
        {
            Assert.Equal(state == "COMPLETED" ? PhonePeWebhookEvents.OrderCompleted : PhonePeWebhookEvents.OrderFailed, Assert.Single(events).EventType);
            Assert.Equal(provider, (await store.PhonePePaymentLinks.SingleAsync(l => l.MerchantOrderId == merchant)).ProviderOrderId);
        }
        else Assert.Empty(events);
        Assert.Null((await store.PaymentOrders.SingleAsync(o => o.Id == order.Id)).CapturedAtUtc);
    }

    private sealed class RecoveryScanStatus(string provider, long amount, string state) : IPhonePeOrderStatusService
    {
        public TaskCompletionSource<bool> Called { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<PhonePeOrderStatusResponse> GetOrderStatusAsync(string merchantOrderId, CancellationToken cancellationToken = default)
        {
            Called.TrySetResult(true);
            return Task.FromResult(new PhonePeOrderStatusResponse { OrderId = provider, Amount = amount, State = state });
        }
    }
}
