using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Theory]
    [InlineData("success")]
    [InlineData("duplicate")]
    [InlineData("wrong_amount")]
    [InlineData("wrong_reference")]
    [InlineData("expired")]
    [InlineData("failed")]
    [InlineData("concurrent")]
    public async Task PhonePe_group_payment_reconciliation(
        string scenario)
    {
        await using var scenarioDatabase = await fixture.CreateScenarioAsync();
        var x = await new BackendTests(scenarioDatabase).Setup(
            4,
            true,
            disableWorker: true);

        using var f = x.Factory;
        using var customer = x.Customer;
        using var seller = x.Seller;
        using var admin = x.Admin;

        var order = await Read<PaymentOrderResponse>(
            await customer.PostAsJsonAsync(
                "/api/v1/mvp/customer/orders",
                Checkout(x.Campaign, 1)));

        var merchantOrderId = $"GD-G-{order.Id:N}";
        var providerOrderId = $"TEST-{Guid.NewGuid():N}";

        var options = Options.Create(
            new PhonePeOptions
            {
                Enabled = true,
                Environment = "UAT",
                ClientId = "SYNTHETIC-TEST-CLIENT",
                ClientSecret = "SYNTHETIC-TEST-SECRET",
                ClientVersion = 1});

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["PhonePe:MerchantAccountId"] =
                        "SYNTHETIC-TEST-MERCHANT"
                })
            .Build();

        await using (var scope =
            f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var local = await db.PaymentOrders
                .SingleAsync(o => o.Id == order.Id);

            local.Provider = "phonepe";
            local.ProviderOrderId = providerOrderId;

            if (scenario == "expired")
            {
                local.ExpiresAtUtc =
                    DateTimeOffset.UtcNow.AddMinutes(-1);
            }

            db.PhonePePaymentLinks.Add(
                new PhonePePaymentLink
                {
                    PaymentOrderId = order.Id,
                    Environment = "UAT",
                    MerchantAccountId =
                        "SYNTHETIC-TEST-MERCHANT",
                    MerchantOrderId = merchantOrderId,
                    ProviderOrderId = providerOrderId,
                    ExpectedAmountMinor =
                        local.MaximumAmountMinor,
                    Currency = "INR",
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    ProviderOrderCreatedAtUtc =
                        DateTimeOffset.UtcNow
                });

            await db.SaveChangesAsync();
        }

        var isFailed = scenario == "failed";

        var state = isFailed
            ? PhonePeVerificationState.Failed
            : PhonePeVerificationState.Completed;

        var providerState = isFailed
            ? "FAILED"
            : "COMPLETED";

        PhonePeWebhookLease lease;

        await using (var scope =
            f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var inbox = new PhonePeWebhookInboxService(
                db,
                TimeProvider.System);

            var enqueued = await inbox.EnqueueAsync(
                new PhonePeWebhookPayload
                {
                    Event = isFailed
                        ? PhonePeWebhookEvents.OrderFailed
                        : PhonePeWebhookEvents.OrderCompleted,

                    Payload = new PhonePeWebhookEventData
                    {
                        MerchantOrderId = merchantOrderId,
                        OrderId = providerOrderId,
                        Amount = order.MaximumAmountMinor,
                        State = providerState
                    }
                });

            var leases = new PhonePeWebhookLeaseService(
                db,
                TimeProvider.System);

            lease = (await leases.AcquireAsync())!;

            Assert.NotNull(lease);
            Assert.False(enqueued.IsDuplicate);
            Assert.Equal(enqueued.InboxId, lease.InboxId);
        }

        var verification =
            new PhonePeWebhookVerificationResult(
                lease.InboxId,
                lease.LeaseToken,
                false,
                merchantOrderId,

                scenario == "wrong_reference"
                    ? "INCORRECT-PROVIDER-ID"
                    : providerOrderId,

                scenario == "wrong_amount"
                    ? order.MaximumAmountMinor + 100
                    : order.MaximumAmountMinor,

                state,
                providerState);

        async Task<bool> Reconcile()
        {
            await using var scope =
                f.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var marketplace = scope.ServiceProvider
                .GetRequiredService<Marketplace>();

            var links = new PhonePePaymentLinkService(
                db,
                TimeProvider.System,
                configuration,
                options);

            var transaction =
                new PhonePeReconciliationTransaction(
                    db,
                    TimeProvider.System,
                    options);

            return await marketplace
                .ReconcilePhonePeGroupPaymentAsync(
                    verification,
                    transaction,
                    links);
        }

        if (scenario is
            "wrong_amount" or "wrong_reference")
        {
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => Reconcile());
        }
        else if (scenario == "concurrent")
        {
            var results = await Task.WhenAll(
                Enumerable.Range(0, 5)
                    .Select(_ => Reconcile()));

            Assert.Single(results, result => result);
        }
        else
        {
            Assert.True(await Reconcile());

            if (scenario == "duplicate")
            {
                Assert.False(await Reconcile());
            }
        }

        await using var checkScope =
            f.Services.CreateAsyncScope();

        var check = checkScope.ServiceProvider
            .GetRequiredService<MarketplaceDb>();

        var saved = await check.PaymentOrders
            .AsNoTracking()
            .SingleAsync(o => o.Id == order.Id);

        var campaign = await check.Campaigns
            .AsNoTracking()
            .SingleAsync(c => c.Id == x.Campaign);

        var reservations = await check.Reservations
            .AsNoTracking()
            .CountAsync(r => r.CampaignId == x.Campaign);

        var refunds = await check.PaymentRefunds
            .AsNoTracking()
            .Where(r => r.PaymentOrderId == order.Id)
            .ToListAsync();

        var inboxRow = await check.PhonePeWebhookEvents
            .AsNoTracking()
            .SingleAsync(e => e.Id == lease.InboxId);

        if (scenario is
            "success" or "duplicate" or "concurrent")
        {
            Assert.Equal(
                PaymentState.Captured,
                saved.State);

            Assert.NotNull(saved.CapturedAtUtc);
            Assert.NotNull(saved.ReservationId);

            Assert.Equal(1, reservations);
            Assert.Equal(1m, campaign.ReservedQuantity);

            Assert.Empty(refunds);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else if (scenario == "expired")
        {
            Assert.Equal(
                PaymentState.RefundPending,
                saved.State);

            Assert.NotNull(saved.CapturedAtUtc);
            Assert.Null(saved.ReservationId);

            Assert.Equal(0, reservations);
            Assert.Equal(0m, campaign.ReservedQuantity);

            var refund = Assert.Single(refunds);

            Assert.Equal(
                saved.MaximumAmountMinor,
                refund.AmountMinor);

            Assert.Equal(
                RefundState.Pending,
                refund.State);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else if (scenario == "failed")
        {
            Assert.Equal(
                PaymentState.Failed,
                saved.State);

            Assert.Null(saved.CapturedAtUtc);
            Assert.Null(saved.ReservationId);

            Assert.Equal(0, reservations);
            Assert.Equal(0m, campaign.ReservedQuantity);

            Assert.Empty(refunds);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else
        {
            Assert.Null(saved.CapturedAtUtc);
            Assert.Null(saved.ReservationId);

            Assert.Equal(0, reservations);
            Assert.Equal(0m, campaign.ReservedQuantity);

            Assert.Empty(refunds);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Processing,
                inboxRow.ProcessingStatus);

            Assert.Null(inboxRow.ProcessedAtUtc);
        }
    }
}
