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
    [InlineData("valid")]
    [InlineData("duplicate")]
    [InlineData("excess_amount")]
    [InlineData("cumulative_limit")]
    [InlineData("exact_limit")]
    [InlineData("concurrent_limit")]
    [InlineData("uncaptured_provider")]
    [InlineData("wrong_provider_amount")]
    [InlineData("wrong_provider_reference")]
    public async Task PhonePe_refund_financial_limits(
        string scenario)
    {
        var x = await Setup(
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

        var paymentLinkId = Guid.NewGuid();
        var firstRefundId = Guid.NewGuid();
        var secondRefundId = Guid.NewGuid();

        var merchantOrderId =
            $"GD-G-{order.Id:N}";

        var providerOrderId =
            $"TEST-{Guid.NewGuid():N}";

        var capturedAmount =
            order.MaximumAmountMinor;

        Assert.True(capturedAmount >= 100);

        var firstAmount = scenario switch
        {
            "excess_amount" =>
                capturedAmount + 100,

            "exact_limit" =>
                capturedAmount / 2,

            "cumulative_limit" or "concurrent_limit" =>
                capturedAmount * 60 / 100,

            _ =>
                capturedAmount / 2
        };

        var secondAmount =
            scenario == "exact_limit"
                ? capturedAmount - firstAmount
                : capturedAmount * 60 / 100;

        var needsSecondRefund = scenario is
            "cumulative_limit" or
            "exact_limit" or
            "concurrent_limit";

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
            local.FinalAmountMinor = 0;
            local.UpdatedAt = now;

            db.PhonePePaymentLinks.Add(
                new PhonePePaymentLink
                {
                    Id = paymentLinkId,
                    PaymentOrderId = order.Id,

                    Environment = "UAT",

                    MerchantAccountId =
                        "SYNTHETIC-TEST-MERCHANT",

                    MerchantOrderId =
                        merchantOrderId,

                    ProviderOrderId =
                        providerOrderId,

                    ExpectedAmountMinor =
                        capturedAmount,

                    Currency = "INR",

                    CreatedAtUtc = now,

                    ProviderOrderCreatedAtUtc =
                        now
                });

            db.PaymentRefunds.Add(
                new PaymentRefund
                {
                    Id = firstRefundId,
                    PaymentOrderId = order.Id,

                    AmountMinor = firstAmount,

                    Reason = "financial_limit_first",

                    State = RefundState.Pending,

                    CreatedAt = now,
                    UpdatedAt = now
                });

            if (needsSecondRefund)
            {
                db.PaymentRefunds.Add(
                    new PaymentRefund
                    {
                        Id = secondRefundId,

                        PaymentOrderId = order.Id,

                        AmountMinor = secondAmount,

                        Reason =
                            "financial_limit_second",

                        State = RefundState.Pending,

                        CreatedAt = now,
                        UpdatedAt = now
                    });
            }

            await db.SaveChangesAsync();
        }

        async Task<PhonePeRefundLink> CreateRefund(
            Guid refundId)
        {
            await using var scope =
                f.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var paymentLinks =
                new PhonePePaymentLinkService(
                    db,
                    TimeProvider.System,
                    configuration,
                    options);

            var providerStatus =
                new FinancialLimitOrderStatusService(
                    scenario == "wrong_provider_reference"
                        ? "INCORRECT-ORDER-ID"
                        : providerOrderId,

                    scenario == "wrong_provider_amount"
                        ? capturedAmount + 100
                        : capturedAmount,

                    scenario == "uncaptured_provider"
                        ? "PENDING"
                        : "COMPLETED");

            var refundLinks =
                new PhonePeRefundLinkService(
                    db,
                    TimeProvider.System,
                    paymentLinks,
                    providerStatus);

            return await refundLinks
                .CreateForGroupRefundAsync(
                    refundId);
        }

        var expectedCount = 0;
        long expectedReserved = 0;

        if (scenario == "excess_amount")
        {
            var error = await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => CreateRefund(firstRefundId));

            Assert.Equal(
                "Invalid refund amount.",
                error.Message);
        }
        else if (scenario is
            "uncaptured_provider" or
            "wrong_provider_amount" or
            "wrong_provider_reference")
        {
            var error = await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => CreateRefund(firstRefundId));

            Assert.Equal(
                "Original payment could not be verified.",
                error.Message);
        }
        else if (scenario == "concurrent_limit")
        {
            async Task<bool> TryCreate(Guid refundId)
            {
                try
                {
                    await CreateRefund(refundId);
                    return true;
                }
                catch (InvalidOperationException error)
                    when (error.Message ==
                        "Refund exceeds available captured funds.")
                {
                    return false;
                }
            }

            var results = await Task.WhenAll(
                TryCreate(firstRefundId),
                TryCreate(secondRefundId));

            Assert.Single(
                results,
                result => result);

            expectedCount = 1;
            expectedReserved = firstAmount;
        }
        else
        {
            var first =
                await CreateRefund(firstRefundId);

            Assert.Equal(
                firstRefundId,
                first.PaymentRefundId);

            Assert.Equal(
                firstAmount,
                first.AmountMinor);

            Assert.Equal(
                PhonePeRefundLinkStatus.Created,
                first.Status);

            Assert.Null(first.ProviderRefundId);
            Assert.Null(first.CompletedAtUtc);

            expectedCount = 1;
            expectedReserved = firstAmount;

            if (scenario == "duplicate")
            {
                var repeated =
                    await CreateRefund(firstRefundId);

                Assert.Equal(
                    first.Id,
                    repeated.Id);

                Assert.Equal(
                    first.MerchantRefundId,
                    repeated.MerchantRefundId);

                Assert.Equal(
                    first.AmountMinor,
                    repeated.AmountMinor);
            }

            if (scenario == "cumulative_limit")
            {
                var error = await Assert.ThrowsAsync<
                    InvalidOperationException>(
                        () => CreateRefund(
                            secondRefundId));

                Assert.Equal(
                    "Refund exceeds available captured funds.",
                    error.Message);
            }

            if (scenario == "exact_limit")
            {
                var second =
                    await CreateRefund(secondRefundId);

                Assert.NotEqual(
                    first.Id,
                    second.Id);

                Assert.Equal(
                    secondAmount,
                    second.AmountMinor);

                expectedCount = 2;

                expectedReserved =
                    firstAmount + secondAmount;

                Assert.Equal(
                    capturedAmount,
                    expectedReserved);
            }
        }

        await using var checkScope =
            f.Services.CreateAsyncScope();

        var check = checkScope.ServiceProvider
            .GetRequiredService<MarketplaceDb>();

        var mappings = await check.PhonePeRefundLinks
            .AsNoTracking()
            .Where(r =>
                r.PhonePePaymentLinkId ==
                    paymentLinkId)
            .ToListAsync();

        Assert.Equal(
            expectedCount,
            mappings.Count);

        Assert.Equal(
            expectedReserved,
            mappings.Sum(r => r.AmountMinor));

        Assert.True(
            mappings.Sum(r => r.AmountMinor)
                <= capturedAmount);

        Assert.All(
            mappings,
            mapping =>
            {
                Assert.Equal(
                    PhonePeRefundLinkStatus.Created,
                    mapping.Status);

                Assert.Null(
                    mapping.ProviderRefundId);

                Assert.Null(
                    mapping.CompletedAtUtc);
            });

        var saved = await check.PaymentOrders
            .AsNoTracking()
            .SingleAsync(o => o.Id == order.Id);

        Assert.Equal(
            capturedAmount,
            saved.MaximumAmountMinor);

        // Creating a refund mapping does not mean
        // that money has actually been refunded.
        Assert.Equal(
            0L,
            saved.RefundedMinor);

        Assert.Equal(
            PaymentState.RefundPending,
            saved.State);
    }

    private sealed class FinancialLimitOrderStatusService(
        string providerOrderId,
        long amountMinor,
        string state)
        : IPhonePeOrderStatusService
    {
        public Task<PhonePeOrderStatusResponse>
            GetOrderStatusAsync(
                string merchantOrderId,
                CancellationToken cancellationToken = default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult(
                new PhonePeOrderStatusResponse
                {
                    OrderId = providerOrderId,
                    Amount = amountMinor,
                    State = state
                });
        }
    }
}