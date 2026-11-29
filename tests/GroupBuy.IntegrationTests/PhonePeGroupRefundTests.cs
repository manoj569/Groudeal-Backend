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
    [InlineData("full")]
    [InlineData("partial")]
    [InlineData("duplicate")]
    [InlineData("failed")]
    [InlineData("wrong_amount")]
    [InlineData("wrong_reference")]
    [InlineData("concurrent")]
    public async Task PhonePe_group_refund_reconciliation(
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

        var options = Options.Create(
            new PhonePeOptions
            {
                Enabled = true,
                Environment = "UAT",
                ClientId = "SYNTHETIC-TEST-CLIENT",
                ClientSecret = "SYNTHETIC-TEST-SECRET",
                ClientVersion = 1
            });

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["PhonePe:MerchantAccountId"] =
                        "SYNTHETIC-TEST-MERCHANT"
                })
            .Build();

        var refundId = Guid.NewGuid();
        var paymentLinkId = Guid.NewGuid();
        var refundLinkId = Guid.NewGuid();

        var merchantOrderId =
            $"GD-G-{order.Id:N}";

        var providerOrderId =
            $"TEST-{Guid.NewGuid():N}";

        var merchantRefundId =
            $"GD-R-{refundId:N}";

        var providerRefundId =
            $"TEST-R-{Guid.NewGuid():N}";

        var maximumAmount =
            order.MaximumAmountMinor;

        var refundAmount =
            scenario == "partial"
                ? maximumAmount / 2
                : maximumAmount;

        Assert.True(refundAmount > 0);

        const string reason = "test_refund";

        await using (var scope =
            f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var local = await db.PaymentOrders
                .SingleAsync(o => o.Id == order.Id);

            var now = DateTimeOffset.UtcNow;

            local.Provider = "phonepe";

            local.ProviderOrderId =
                providerOrderId;

            local.ProviderPaymentId =
                $"phonepe-order:{providerOrderId}";

            local.CapturedAtUtc = now;
            local.ReconciledAtUtc = now;

            local.State =
                PaymentState.RefundPending;

            local.RefundedMinor = 0;

            local.FinalAmountMinor =
                maximumAmount - refundAmount;

            local.UpdatedAt = now;

            db.PhonePePaymentLinks.Add(
                new PhonePePaymentLink
                {
                    Id = paymentLinkId,
                    PaymentOrderId = order.Id,
                    Environment = "UAT",
                    MerchantAccountId =
                        "SYNTHETIC-TEST-MERCHANT",
                    MerchantOrderId = merchantOrderId,
                    ProviderOrderId = providerOrderId,
                    ExpectedAmountMinor = maximumAmount,
                    Currency = "INR",
                    CreatedAtUtc = now,
                    ProviderOrderCreatedAtUtc = now
                });

            db.PaymentRefunds.Add(
                new PaymentRefund
                {
                    Id = refundId,
                    PaymentOrderId = order.Id,
                    AmountMinor = refundAmount,
                    Reason = reason,
                    State = RefundState.Pending,
                    CreatedAt = now,
                    UpdatedAt = now
                });

            db.PhonePeRefundLinks.Add(
                new PhonePeRefundLink
                {
                    Id = refundLinkId,
                    PhonePePaymentLinkId =
                        paymentLinkId,

                    PaymentRefundId = refundId,

                    MerchantRefundId =
                        merchantRefundId,

                    ProviderRefundId =
                        providerRefundId,

                    AmountMinor = refundAmount,
                    Reason = reason,

                    IdempotencyKey =
                        $"group-{refundId:N}",

                    Status =
                        PhonePeRefundLinkStatus.Pending,

                    CreatedAtUtc = now
                });

            await db.SaveChangesAsync();
        }

        var failed = scenario == "failed";

        var providerState = failed
            ? "FAILED"
            : "COMPLETED";

        PhonePeWebhookLease lease;

        await using (var scope =
            f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var inbox =
                new PhonePeWebhookInboxService(
                    db,
                    TimeProvider.System);

            var enqueued = await inbox.EnqueueAsync(
                new PhonePeWebhookPayload
                {
                    Event = failed
                        ? PhonePeWebhookEvents.RefundFailed
                        : PhonePeWebhookEvents.RefundCompleted,

                    Payload = new PhonePeWebhookEventData
                    {
                        MerchantRefundId =
                            merchantRefundId,

                        OriginalMerchantOrderId =
                            merchantOrderId,

                        RefundId =
                            scenario == "wrong_reference"
                                ? "INCORRECT-REFUND-ID"
                                : providerRefundId,

                        Amount = refundAmount,
                        State = providerState
                    }
                });

            Assert.False(enqueued.IsDuplicate);

            var leases =
                new PhonePeWebhookLeaseService(
                    db,
                    TimeProvider.System);

            var acquired =
                await leases.AcquireAsync();

            Assert.NotNull(acquired);

            lease = acquired!;

            Assert.Equal(
                enqueued.InboxId,
                lease.InboxId);
        }

        var verification =
            new PhonePeWebhookVerificationResult(
                lease.InboxId,
                lease.LeaseToken,
                true,
                merchantRefundId,

                scenario == "wrong_reference"
                    ? "INCORRECT-REFUND-ID"
                    : providerRefundId,

                scenario == "wrong_amount"
                    ? refundAmount + 100
                    : refundAmount,

                failed
                    ? PhonePeVerificationState.Failed
                    : PhonePeVerificationState.Completed,

                providerState);

        async Task<bool> Reconcile()
        {
            await using var scope =
                f.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var marketplace = scope.ServiceProvider
                .GetRequiredService<Marketplace>();

            var paymentLinks =
                new PhonePePaymentLinkService(
                    db,
                    TimeProvider.System,
                    configuration,
                    options);

            var refundLinks =
                new PhonePeRefundLinkService(
                    db,
                    TimeProvider.System,
                    paymentLinks,
                    new RefundTestOrderStatusService());

            var transaction =
                new PhonePeReconciliationTransaction(
                    db,
                    TimeProvider.System,
                    options);

            return await marketplace
                .ReconcilePhonePeRefundAsync(
                    verification,
                    transaction,
                    refundLinks);
        }

        if (scenario == "wrong_amount")
        {
            var error = await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => Reconcile());

            Assert.Equal(
                "Verified refund does not match mapping.",
                error.Message);
        }
        else if (scenario == "wrong_reference")
        {
            var error = await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => Reconcile());

            Assert.Equal(
                "Provider refund reference mismatch.",
                error.Message);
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

        var refund = await check.PaymentRefunds
            .AsNoTracking()
            .SingleAsync(r => r.Id == refundId);

        var mapping = await check.PhonePeRefundLinks
            .AsNoTracking()
            .SingleAsync(r => r.Id == refundLinkId);

        var inboxRow = await check.PhonePeWebhookEvents
            .AsNoTracking()
            .SingleAsync(e => e.Id == lease.InboxId);

        Assert.Equal(
            refundAmount,
            refund.AmountMinor);

        Assert.Equal(
            refundAmount,
            mapping.AmountMinor);

        Assert.Equal(
            maximumAmount,
            saved.MaximumAmountMinor);

        Assert.Equal(
            providerRefundId,
            mapping.ProviderRefundId);

        if (scenario is
            "full" or "partial" or
            "duplicate" or "concurrent")
        {
            Assert.Equal(
                scenario == "partial"
                    ? PaymentState.Captured
                    : PaymentState.Refunded,
                saved.State);

            Assert.Equal(
                refundAmount,
                saved.RefundedMinor);

            Assert.Equal(
                RefundState.Completed,
                refund.State);

            Assert.Equal(
                PhonePeRefundLinkStatus.Completed,
                mapping.Status);

            Assert.Equal(
                providerRefundId,
                refund.ProviderRefundId);

            Assert.NotNull(mapping.CompletedAtUtc);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else if (scenario == "failed")
        {
            Assert.Equal(
                PaymentState.RefundPending,
                saved.State);

            Assert.Equal(0L, saved.RefundedMinor);

            Assert.Equal(
                RefundState.Exhausted,
                refund.State);

            Assert.Equal(
                "phonepe_refund_failed",
                refund.ErrorCode);

            Assert.Equal(
                PhonePeRefundLinkStatus.Failed,
                mapping.Status);

            Assert.Null(mapping.CompletedAtUtc);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else
        {
            Assert.Equal(
                PaymentState.RefundPending,
                saved.State);

            Assert.Equal(0L, saved.RefundedMinor);

            Assert.Equal(
                RefundState.Pending,
                refund.State);

            Assert.Equal(
                PhonePeRefundLinkStatus.Pending,
                mapping.Status);

            Assert.Null(mapping.CompletedAtUtc);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Processing,
                inboxRow.ProcessingStatus);

            Assert.Null(inboxRow.ProcessedAtUtc);
        }
    }

    private sealed class RefundTestOrderStatusService
        : IPhonePeOrderStatusService
    {
        public Task<PhonePeOrderStatusResponse>
            GetOrderStatusAsync(
                string merchantOrderId,
                CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException(
                "External provider calls are forbidden " +
                "in refund reconciliation tests.");
        }
    }
}
