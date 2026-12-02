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
    [InlineData("expired")]
    [InlineData("cancelled")]
    [InlineData("wrong_amount")]
    [InlineData("failed")]
    [InlineData("concurrent")]
    [InlineData("failed_after_capture")]
    public async Task PhonePe_instant_payment_reconciliation(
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

        var merchantOrderId = $"GD-I-{orderId:N}";

        var providerOrderId =
            $"TEST-{Guid.NewGuid():N}";

        const decimal quantity = 1m;
        const decimal unitPrice = 100m;
        const long amountMinor = 10000;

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

            // Additional stock for instant purchases.
            var inventory = await db.Inventories
                .SingleAsync(i =>
                    i.ProductVariantId == variantId);

            inventory.AvailableQuantity += 10m;

            await db.SaveChangesAsync();

            var initialOffer =
                await marketplace.InstantOffer(
                    variantId,
                    CancellationToken.None);

            initialAvailability =
                initialOffer.AvailableQuantity;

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
                    $"instant-test-{orderId:N}",
                Status = InstantOrderStatus.PendingPayment,
                CreatedAt = now,
                UpdatedAt = now,
                ExpiresAtUtc = now.AddMinutes(10)
            };

            if (scenario == "expired")
            {
                order.CreatedAt = now.AddMinutes(-11);
                order.ExpiresAtUtc = now.AddMinutes(-1);
            }

            db.InstantOrders.Add(order);

            db.PhonePePaymentLinks.Add(
                new PhonePePaymentLink
                {
                    InstantOrderId = orderId,
                    Environment = "UAT",
                    MerchantAccountId =
                        "SYNTHETIC-TEST-MERCHANT",
                    MerchantOrderId = merchantOrderId,
                    ProviderOrderId = providerOrderId,
                    ExpectedAmountMinor = amountMinor,
                    Currency = "INR",
                    CreatedAtUtc = now,
                    ProviderOrderCreatedAtUtc = now
                });

            await db.SaveChangesAsync();

            var heldOffer =
                await marketplace.InstantOffer(
                    variantId,
                    CancellationToken.None);

            Assert.Equal(
                scenario == "expired"
                    ? initialAvailability
                    : initialAvailability - quantity,
                heldOffer.AvailableQuantity);
        }

        if (scenario == "cancelled")
        {
            await using var scope =
                f.Services.CreateAsyncScope();

            var marketplace = scope.ServiceProvider
                .GetRequiredService<Marketplace>();

            var cancelled =
                await marketplace.CancelInstantOrder(
                    new Actor(
                        x.CustomerId,
                        false,
                        Guid.NewGuid().ToString()),
                    orderId,
                    CancellationToken.None);

            Assert.Equal(
                InstantOrderStatus.Cancelled,
                cancelled.Status);
        }

        async Task<PhonePeWebhookVerificationResult>
            CreateVerification(
                bool failed,
                long verifiedAmount)
        {
            await using var scope =
                f.Services.CreateAsyncScope();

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
                        ? PhonePeWebhookEvents.OrderFailed
                        : PhonePeWebhookEvents.OrderCompleted,

                    Payload = new PhonePeWebhookEventData
                    {
                        MerchantOrderId = merchantOrderId,
                        OrderId = providerOrderId,
                        Amount = amountMinor,
                        State = failed
                            ? "FAILED"
                            : "COMPLETED"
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
                false,
                merchantOrderId,
                providerOrderId,
                verifiedAmount,

                failed
                    ? PhonePeVerificationState.Failed
                    : PhonePeVerificationState.Completed,

                failed
                    ? "FAILED"
                    : "COMPLETED");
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

            var links =
                new PhonePePaymentLinkService(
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
                .ReconcilePhonePeInstantPaymentAsync(
                    verification,
                    transaction,
                    links);
        }

        var verification = await CreateVerification(
            scenario == "failed",
            scenario == "wrong_amount"
                ? amountMinor + 100
                : amountMinor);

        PhonePeWebhookVerificationResult?
            subsequentVerification = null;

        if (scenario == "wrong_amount")
        {
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => Reconcile(verification));
        }
        else if (scenario == "concurrent")
        {
            var results = await Task.WhenAll(
                Enumerable.Range(0, 5)
                    .Select(_ =>
                        Reconcile(verification)));

            Assert.Single(results, result => result);
        }
        else
        {
            Assert.True(
                await Reconcile(verification));

            if (scenario == "duplicate")
            {
                Assert.False(
                    await Reconcile(verification));
            }

            if (scenario == "failed_after_capture")
            {
                subsequentVerification =
                    await CreateVerification(
                        true,
                        amountMinor);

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

        var finalOffer =
            await checkMarketplace.InstantOffer(
                variantId,
                CancellationToken.None);

        var inboxRow = await check.PhonePeWebhookEvents
            .AsNoTracking()
            .SingleAsync(e =>
                e.Id == verification.InboxId);

        Assert.Equal(quantity, saved.Quantity);
        Assert.Equal(unitPrice, saved.UnitPriceSnapshot);
        Assert.Equal(100m, saved.TotalAmount);
        Assert.Equal("INR", saved.Currency);

        if (scenario is
            "success" or
            "duplicate" or
            "concurrent" or
            "failed_after_capture")
        {
            Assert.Equal(
                InstantOrderStatus.Paid,
                saved.Status);

            Assert.NotNull(saved.PaidAtUtc);

            Assert.Equal(
                initialAvailability - quantity,
                finalOffer.AvailableQuantity);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else if (scenario is "expired" or "cancelled")
        {
            Assert.Equal(
                InstantOrderStatus.RefundPending,
                saved.Status);

            Assert.NotNull(saved.PaidAtUtc);

            Assert.Equal(
                initialAvailability,
                finalOffer.AvailableQuantity);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else if (scenario == "failed")
        {
            Assert.Equal(
                InstantOrderStatus.Cancelled,
                saved.Status);

            Assert.Null(saved.PaidAtUtc);
            Assert.NotNull(saved.CancelledAtUtc);

            Assert.Equal(
                initialAvailability,
                finalOffer.AvailableQuantity);

            Assert.Equal(
                PhonePeWebhookProcessingStatus.Completed,
                inboxRow.ProcessingStatus);
        }
        else
        {
            Assert.Equal(
                InstantOrderStatus.PendingPayment,
                saved.Status);

            Assert.Null(saved.PaidAtUtc);

            Assert.Equal(
                initialAvailability - quantity,
                finalOffer.AvailableQuantity);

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
        Assert.Equal(saved.Status == InstantOrderStatus.Paid ? 1 : 0,
            await check.Notifications.CountAsync(n => n.EntityId == orderId && n.Type == NotificationType.InstantPaymentCaptured));
        Assert.Equal(scenario == "failed" ? 1 : 0,
            await check.Notifications.CountAsync(n => n.EntityId == orderId && n.Type == NotificationType.InstantPaymentFailed));
        var ownedStatus = await Read<InstantPaymentStatus>(await customer.GetAsync($"/api/v1/me/instant-orders/{orderId}/payment-status"));
        Assert.Equal("PhonePe", ownedStatus.Provider);
        Assert.Equal(providerOrderId, ownedStatus.TransactionReference);
        Assert.Equal(saved.PaidAtUtc, ownedStatus.PaidAtUtc);
    }
}
