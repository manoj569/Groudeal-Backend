using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.AspNetCore.DataProtection;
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
    [InlineData("concurrent")]
    [InlineData("timeout")]
    [InlineData("wrong_customer")]
    [InlineData("expired")]
    [InlineData("cancelled")]
    [InlineData("untrusted_host")]
    [InlineData("http_url")]
    [InlineData("invalid_expiry")]
    [InlineData("missing_hosts")]
    [InlineData("disabled")]
    public async Task PhonePe_checkout_initiation(string scenario)
    {
        var x = await Setup(10, true, disableWorker: true);
        using var f = x.Factory;
        using var admin = x.Admin;
        using var seller = x.Seller;
        using var customer = x.Customer;
        using var other = f.CreateClient();
        var otherUser = await Register(other, "checkout-other");
        var orderId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var clock = new CheckoutTestClock(now);
        var protection = new EphemeralDataProtectionProvider();
        var options = Options.Create(new PhonePeOptions
        {
            Enabled = true, Environment = "UAT",
            ClientId = "SYNTHETIC-TEST-CLIENT",
            ClientSecret = "SYNTHETIC-TEST-SECRET",
            ClientVersion = 1,
            RedirectUrl = "https://groudeal.example.invalid/return",
            PaymentExpirySeconds = 600
        });
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["PhonePe:CheckoutEnabled"] = scenario == "disabled" ? "false" : "true",
                ["PhonePe:MerchantAccountId"] = "SYNTHETIC-TEST-MERCHANT",
                ["PhonePe:AllowedCheckoutHosts"] = scenario == "missing_hosts" ? "" : "checkout.example.invalid"
            }).Build();
        var fake = new CheckoutTestClient(scenario, clock);

        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var campaign = await db.Campaigns.SingleAsync(c => c.Id == x.Campaign);
            var variant = await db.Variants.SingleAsync(v => v.Id == campaign.ProductVariantId);
            var location = await db.Locations.FirstAsync(l => l.SellerId == variant.SellerId && l.IsActive && l.IsPickupEnabled);
            variant.InstantUnitPrice = 100m;
            var inventory = await db.Inventories.SingleAsync(i => i.ProductVariantId == variant.Id);
            inventory.AvailableQuantity += 10m;
            db.InstantOrders.Add(new InstantOrder
            {
                Id = orderId, CustomerId = x.CustomerId,
                SellerId = variant.SellerId, ProductVariantId = variant.Id,
                SellerLocationId = location.Id, Quantity = 1m,
                UnitPriceSnapshot = 100m, TotalAmount = 100m, Currency = "INR",
                IdempotencyKey = $"checkout-test-{orderId:N}",
                Status = scenario == "cancelled" ? InstantOrderStatus.Cancelled : InstantOrderStatus.PendingPayment,
                CancelledAtUtc = scenario == "cancelled" ? now : null,
                CreatedAt = scenario == "expired" ? now.AddMinutes(-11) : now,
                UpdatedAt = now,
                ExpiresAtUtc = scenario == "expired" ? now.AddMinutes(-1) : now.AddMinutes(10)
            });
            await db.SaveChangesAsync();
        }

        async Task<PhonePeCheckoutResult> Initiate()
        {
            await using var scope = f.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var links = new PhonePePaymentLinkService(db, clock, configuration, options);
            var preparation = new PhonePeCheckoutPreparationService(db, clock, configuration, options, links);
            var service = new PhonePeCheckoutInitiationService(db, clock, configuration, protection, preparation, links, fake);
            return await service.InitiateInstantAsync(scenario == "wrong_customer" ? otherUser.Id : x.CustomerId, orderId);
        }

        var success = scenario is "success" or "duplicate" or "concurrent";
        var ambiguous = scenario is "timeout" or "untrusted_host" or "http_url" or "invalid_expiry";
        if (success)
        {
            PhonePeCheckoutResult result;
            if (scenario == "concurrent")
            {
                var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Initiate()));
                Assert.All(results, r => Assert.True(r.State is PhonePeCheckoutState.Initiating or PhonePeCheckoutState.Ready));
                Assert.All(results.Where(r => r.State == PhonePeCheckoutState.Initiating), r => Assert.Null(r.CheckoutUrl));
                result = await Initiate();
            }
            else
            {
                result = await Initiate();
                if (scenario == "duplicate") Assert.Equal(result, await Initiate());
            }
            Assert.Equal(PhonePeCheckoutState.Ready, result.State);
            Assert.Equal(CheckoutTestClient.ValidUrl, result.CheckoutUrl);
            Assert.Equal(orderId, result.LocalOrderId);
            Assert.Equal($"GD-I-{orderId:N}", result.MerchantOrderId);
            Assert.Equal(10000L, result.AmountMinor);
            Assert.Equal("INR", result.Currency);
            Assert.True(result.IsInstantOrder);
        }
        else if (ambiguous)
        {
            if (scenario == "timeout") await Assert.ThrowsAsync<TimeoutException>(() => Initiate());
            else await Assert.ThrowsAsync<InvalidOperationException>(() => Initiate());
            var retry = await Initiate();
            Assert.Equal(PhonePeCheckoutState.Unknown, retry.State);
            Assert.Null(retry.CheckoutUrl);
        }
        else
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => Initiate());
        }

        Assert.Equal(success || ambiguous ? 1 : 0, fake.Calls);
        await using var verifyScope = f.Services.CreateAsyncScope();
        var verify = verifyScope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var linksStored = await verify.PhonePePaymentLinks.AsNoTracking().Where(l => l.InstantOrderId == orderId).ToListAsync();
        var order = await verify.InstantOrders.AsNoTracking().SingleAsync(o => o.Id == orderId);
        Assert.Null(order.PaidAtUtc);
        Assert.Equal(100m, order.TotalAmount);
        if (success || ambiguous || scenario == "missing_hosts")
        {
            var link = Assert.Single(linksStored);
            Assert.Equal(10000L, link.ExpectedAmountMinor);
            Assert.Equal(success ? PhonePeCheckoutState.Ready : ambiguous ? PhonePeCheckoutState.Unknown : PhonePeCheckoutState.NotStarted, link.CheckoutState);
            if (success)
            {
                Assert.Equal(fake.ProviderOrderId, link.ProviderOrderId);
                Assert.NotNull(link.CheckoutUrl);
                Assert.DoesNotContain(CheckoutTestClient.ValidUrl, link.CheckoutUrl!);
                Assert.Equal(CheckoutTestClient.ValidUrl, protection.CreateProtector("Groudeal.PhonePe.CheckoutUrl.v1", link.Id.ToString("N")).Unprotect(link.CheckoutUrl!));
                Assert.NotNull(link.InitiationStartedAtUtc);
                Assert.NotNull(link.InitiationCompletedAtUtc);
                Assert.NotNull(link.CheckoutExpiresAtUtc);
            }
            else
            {
                Assert.Null(link.CheckoutUrl);
                Assert.Null(link.CheckoutExpiresAtUtc);
                Assert.Equal(ambiguous && scenario != "timeout" ? fake.ProviderOrderId : null, link.ProviderOrderId);
            }
        }
        else Assert.Empty(linksStored);
    }

    private sealed class CheckoutTestClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class CheckoutTestClient(string scenario, TimeProvider clock) : IPhonePeClient
    {
        public const string ValidUrl = "https://checkout.example.invalid/pay?token=synthetic";
        private int calls;
        public int Calls => Volatile.Read(ref calls);
        public string ProviderOrderId { get; } = $"TEST-{Guid.NewGuid():N}";

        public async Task<PhonePePaymentResponse> CreatePaymentAsync(string merchantOrderId, long amountInPaise, int expirySeconds, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref calls);
            Assert.StartsWith("GD-I-", merchantOrderId);
            Assert.Equal(10000L, amountInPaise);
            Assert.InRange(expirySeconds, 300, 570);
            if (scenario == "concurrent") await Task.Delay(200, cancellationToken);
            if (scenario == "timeout") throw new TimeoutException("Synthetic provider timeout.");
            return new PhonePePaymentResponse
            {
                OrderId = ProviderOrderId, State = "PENDING",
                ExpireAt = clock.GetUtcNow().AddSeconds(scenario == "invalid_expiry" ? 900 : expirySeconds).ToUnixTimeMilliseconds(),
                RedirectUrl = scenario switch
                {
                    "untrusted_host" => "https://checkout.example.invalid.attacker.invalid/pay",
                    "http_url" => "http://checkout.example.invalid/pay",
                    _ => ValidUrl
                }
            };
        }
    }
}
