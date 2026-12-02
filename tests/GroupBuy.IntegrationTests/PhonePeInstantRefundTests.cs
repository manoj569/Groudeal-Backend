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
    [InlineData("failed")]
    [InlineData("wrong_amount")]
    [InlineData("wrong_reference")]
    [InlineData("concurrent")]
    [InlineData("unpaid")]
    [InlineData("partial")]
    [InlineData("failed_after_refund")]
    public async Task PhonePe_instant_refund_reconciliation(
        string scenario)
    {
        await using var scenarioDatabase = await fixture.CreateScenarioAsync();
        var x = await new BackendTests(scenarioDatabase).Setup(
            10,
            true,
            disableWorker: true);

        using var f = x.Factory;
        using var customer = x.Customer;
        using var seller = x.Seller;
        using var admin = x.Admin;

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

        var orderId = Guid.NewGuid();
        var paymentLinkId = Guid.NewGuid();
        var refundLinkId = Guid.NewGuid();

        var merchantOrderId =
            $"GD-I-{orderId:N}";

        var providerOrderId =
            $"TEST-{Guid.NewGuid():N}";

        var merchantRefundId =
            $"GD-R-{refundLinkId:N}";

        var providerRefundId =
            $"TEST-R-{Guid.NewGuid():N}";

        const decimal quantity = 1m;
        const decimal unitPrice = 100m;
        const long amountMinor = 10000L;

        var refundAmount =
            scenario == "partial"
                ? amountMinor / 2
                : amountMinor;

        Guid variantId;
        decimal initialAvailability;

        await using (var scope =
            f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var marketplace = scope.ServiceProvider
                .GetRequiredService<Marketplace>();

            var campaign = await db.Campaigns
                .SingleAsync(c => c.Id == x.Campaign);

            var variant = await db.Variants
                .SingleAsync(v =>
                    v.Id == campaign.ProductVariantId);

            variantId = variant.Id;

            var location = await db.Locations
                .FirstAsync(l =>
                    l.SellerId == variant.SellerId &&
                    l.IsActive &&
                    l.IsPickupEnabled);

            variant.InstantUnitPrice = unitPrice;

            var inventory = await db.Inventories
                .SingleAsync(i =>
                    i.ProductVariantId == variantId);

            inventory.AvailableQuantity += 10m;

            await db.SaveChangesAsync();

            var offer = await marketplace.InstantOffer(
                variantId,
                CancellationToken.None);

            initialAvailability =
                offer.AvailableQuantity;

            Assert.True(
                initialAvailability >= quantity,
                "Test requires available inventory.");

            var now = DateTimeOffset.UtcNow;

            var order = new InstantOrder
            {
                Id = orderId,
                CustomerId = x.CustomerId,
                SellerId = variant.SellerId,
                ProductVariantId = variantId,
                SellerLocationId = location.Id,

                Quantity = quantity,
                UnitPriceSnapshot = unitPrice,
                TotalAmount = unitPrice * quantity,

                Currency = "INR",

                IdempotencyKey =
                    $"instant-refund-test-{orderId:N}",

                Status = scenario == "unpaid"
                    ? InstantOrderStatus.Cancelled
                    : InstantOrderStatus.RefundPending,

                PaidAtUtc = scenario == "unpaid"
                    ? null
                    : now,

                CancelledAtUtc = now,

                CreatedAt = now.AddMinutes(-15),
                UpdatedAt = now,
                ExpiresAtUtc = now.AddMinutes(-5)
            };

            db.InstantOrders.Add(order);

            db.PhonePePaymentLinks.Add(
                new PhonePePaymentLink
                {
                    Id = paymentLinkId,

                    InstantOrderId = orderId,

                    Environment = "UAT",

                    MerchantAccountId =
                        "SYNTHETIC-TEST-MERCHANT",

                    MerchantOrderId =
                        merchantOrderId,

                    ProviderOrderId =
                        providerOrderId,

                    ExpectedAmountMinor =
                        amountMinor,

                    Currency = "INR",

                    CreatedAtUtc = now,

                    ProviderOrderCreatedAtUtc =
                        now
                });

            db.PhonePeRefundLinks.Add(
                new PhonePeRefundLink
                {
                    Id = refundLinkId,

                    PhonePePaymentLinkId =
                        paymentLinkId,

                    PaymentRefundId = null,

                    MerchantRefundId =
                        merchantRefundId,

                    ProviderRefundId =
                        providerRefundId,

                    AmountMinor = refundAmount,

                    Reason =
                        "instant_order_refund",

                    IdempotencyKey =
                        $"instant-{orderId:N}",

                    Status =
                        PhonePeRefundLinkStatus.Pending,

                    CreatedAtUtc = now
                });

            await db.SaveChangesAsync();

            var refundPendingOffer =
                await marketplace.InstantOffer(
                    variantId,
                    CancellationToken.None);

            Assert.Equal(
                initialAvailability,
                refundPendingOffer.AvailableQuantity);
        }

        async Task<PhonePeWebhookVerificationResult>
            CreateVerification(
                bool failed,
                long verifiedAmount,
                string verifiedReference)
        {
            await using var scope =
                f.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var inbox =
                new PhonePeWebhookInboxService(
                    db,
                    TimeProvider.System);

            var providerState = failed
                ? "FAILED"
                : "COMPLETED";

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
                            verifiedReference,

                        Amount = refundAmount,

                        State = providerState
                    }
                });

            Assert.False(enqueued.IsDuplicate);

            var leases =
                new PhonePeWebhookLeaseService(
                    db,
                    TimeProvider.System);

            var lease = await leases.AcquireAsync();

            Assert.NotNull(lease);

            Assert.Equal(
                enqueued.InboxId,
                lease!.InboxId);

            return new PhonePeWebhookVerificationResult(
                lease.InboxId,
                lease.LeaseToken,
                true,
                merchantRefundId,
                verifiedReference,
                verifiedAmount,

                failed
                    ? PhonePeVerificationState.Failed
                    : PhonePeVerificationState.Completed,

                providerState);
        }

        async Task<bool> Reconcile(
            PhonePeWebhookVerificationResult verification)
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

        var verification =
            await CreateVerification(
                scenario == "failed",

                scenario == "wrong_amount"
                    ? refundAmount + 100
                    : refundAmount,

                scenario == "wrong_reference"
                    ? "INCORRECT-REFUND-ID"
                    : providerRefundId);

        PhonePeWebhookVerificationResult?
            subsequentVerification = null;

        DateTimeOffset?
            originalCompletedAt = null;

        var expectedError = scenario switch
        {
            "wrong_amount" =>
                "Verified refund does not match mapping.",

            "wrong_reference" =>
                "Provider refund reference mismatch.",

            "unpaid" =>
                "Invalid instant refund mapping.",

            "partial" =>
                "Invalid instant refund mapping.",

            _ => null
        };

        if (expectedError is not null)
        {
            var error = await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => Reconcile(verification));

            Assert.Equal(
                expectedError,
                error.Message);
        }
        else if (scenario == "concurrent")
        {
            var results = await Task.WhenAll(
                Enumerable.Range(0, 5)
                    .Select(_ =>
                        Reconcile(verification)));

            Assert.Single(
                results,
                result => result);
        }
        else
        {
            Assert.True(
                await Reconcile(verification));

            if (scenario is
                "duplicate" or "failed_after_refund")
            {
                await using var completedScope =
                    f.Services.CreateAsyncScope();

                var completedDb =
                    completedScope.ServiceProvider
                        .GetRequiredService<MarketplaceDb>();

                originalCompletedAt =
                    await completedDb.PhonePeRefundLinks
                        .Where(r => r.Id == refundLinkId)
                        .Select(r => r.CompletedAtUtc)
                        .SingleAsync();

                Assert.NotNull(originalCompletedAt);
            }

            if (scenario == "duplicate")
            {
                Assert.False(
                    await Reconcile(verification));
            }

            if (scenario == "failed_after_refund")
            {
                subsequentVerification =
                    await CreateVerification(
                        true,
                        refundAmount,
                        providerRefundId);

                Assert.True(
                    await Reconcile(
                        subsequentVerification));
            }
        }

        await using var checkScope =
            f.Services.CreateAsyncScope();

        var check = checkScope.ServiceProvider
            .GetRequiredService<MarketplaceDb>();

        var checkMarketplace =
            checkScope.ServiceProvider
                .GetRequiredService<Marketplace>();

        var saved = await check.InstantOrders
            .AsNoTracking()
            .SingleAsync(o => o.Id == orderId);

        var mapping = await check.PhonePeRefundLinks
            .AsNoTracking()
            .SingleAsync(r => r.Id == refundLinkId);

        var inboxRow = await check.PhonePeWebhookEvents
            .AsNoTracking()
            .SingleAsync(e =>
                e.Id == verification.InboxId);

        var finalOffer =
            await checkMarketplace.InstantOffer(
                variantId,
                CancellationToken.None);

        Assert.Equal(
            quantity,
            saved.Quantity);

        Assert.Equal(
            unitPrice,
            saved.UnitPriceSnapshot);

        Assert.Equal(
            100m,
            saved.TotalAmount);

        Assert.Equal(
            "INR",
            saved.Currency);

        Assert.Equal(
            refundAmount,
            mapping.AmountMinor);

        Assert.Equal(
            paymentLinkId,
            mapping.PhonePePaymentLinkId);

        Assert.Null(mapping.PaymentRefundId);

        Assert.Equal(
            providerRefundId,
            mapping.ProviderRefundId);

        Assert.Equal(
            initialAvailability,
            finalOffer.AvailableQuantity);

        Assert.Equal(
            1,
            await check.PhonePeRefundLinks
                .CountAsync(r =>
                    r.PhonePePaymentLinkId ==
                        paymentLinkId));

        if (scenario is
            "success" or
            "duplicate" or
            "concurrent" or
            "failed_after_refund")
        {
            Assert.Equal(
                InstantOrderStatus.Refunded,
                saved.Status);

            Assert.NotNull(saved.PaidAtUtc);

            Assert.Equal(
                PhonePeRefundLinkStatus.Completed,
                mapping.Status);

            Assert.NotNull(
                mapping.CompletedAtUtc);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);

            Assert.NotNull(
                inboxRow.ProcessedAtUtc);

            if (originalCompletedAt.HasValue)
            {
                Assert.Equal(
                    originalCompletedAt,
                    mapping.CompletedAtUtc);
            }
        }
        else if (scenario == "failed")
        {
            Assert.Equal(
                InstantOrderStatus.RefundPending,
                saved.Status);

            Assert.NotNull(saved.PaidAtUtc);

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
                scenario == "unpaid"
                    ? InstantOrderStatus.Cancelled
                    : InstantOrderStatus.RefundPending,
                saved.Status);

            if (scenario == "unpaid")
            {
                Assert.Null(saved.PaidAtUtc);
            }
            else
            {
                Assert.NotNull(saved.PaidAtUtc);
            }

            Assert.Equal(
                PhonePeRefundLinkStatus.Pending,
                mapping.Status);

            Assert.Null(mapping.CompletedAtUtc);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Processing,
                inboxRow.ProcessingStatus);

            Assert.Null(inboxRow.ProcessedAtUtc);
        }

        if (subsequentVerification is not null)
        {
            var subsequentInbox =
                await check.PhonePeWebhookEvents
                    .AsNoTracking()
                    .SingleAsync(e =>
                        e.Id ==
                        subsequentVerification.InboxId);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                subsequentInbox.ProcessingStatus);
        }
        Assert.Equal(saved.Status == InstantOrderStatus.Refunded ? 1 : 0,
            await check.Notifications.CountAsync(n => n.EntityId == orderId && n.Type == NotificationType.InstantRefundCompleted));
        var ownedRefunds = await Read<InstantRefundResponse[]>(await customer.GetAsync($"/api/v1/me/instant-orders/{orderId}/refunds"));
        Assert.Single(ownedRefunds);
        Assert.Equal(mapping.Status, ownedRefunds[0].Status);
        Assert.Equal(mapping.AmountMinor, ownedRefunds[0].AmountMinor);
    }
}
