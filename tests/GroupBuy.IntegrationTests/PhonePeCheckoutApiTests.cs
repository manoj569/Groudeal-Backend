using System.Text.Json;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Theory]
    [InlineData("anonymous", 401)]
    [InlineData("disabled", 503)]
    [InlineData("invalid_id", 400)]
    [InlineData("missing_order", 404)]
    [InlineData("wrong_customer", 404)]
    [InlineData("expired", 409)]
    [InlineData("cancelled", 409)]
    [InlineData("success", 200)]
    [InlineData("duplicate", 200)]
    [InlineData("concurrent", 200)]
    [InlineData("timeout", 503)]
    public async Task PhonePe_checkout_api(
        string scenario,
        int expectedStatus)
    {
        var x = await Setup(
            10, true, disableWorker: true);

        using var f = x.Factory;
        using var admin = x.Admin;
        using var seller = x.Seller;
        using var customer = x.Customer;

        var orderId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var fake = new CheckoutTestClient(
            scenario, TimeProvider.System);

        await using (var scope =
            f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDb>();

            var campaign = await db.Campaigns
                .SingleAsync(c => c.Id == x.Campaign);

            var variant = await db.Variants
                .SingleAsync(v =>
                    v.Id == campaign.ProductVariantId);

            var location = await db.Locations
                .FirstAsync(l =>
                    l.SellerId == variant.SellerId &&
                    l.IsActive &&
                    l.IsPickupEnabled);

            variant.InstantUnitPrice = 100m;

            var inventory = await db.Inventories
                .SingleAsync(i =>
                    i.ProductVariantId == variant.Id);

            inventory.AvailableQuantity += 10m;

            db.InstantOrders.Add(new InstantOrder
            {
                Id = orderId,
                CustomerId = x.CustomerId,
                SellerId = variant.SellerId,
                ProductVariantId = variant.Id,
                SellerLocationId = location.Id,
                Quantity = 1m,
                UnitPriceSnapshot = 100m,
                TotalAmount = 100m,
                Currency = "INR",
                IdempotencyKey = $"api-test-{orderId:N}",

                Status = scenario == "cancelled"
                    ? InstantOrderStatus.Cancelled
                    : InstantOrderStatus.PendingPayment,

                CancelledAtUtc = scenario == "cancelled"
                    ? now : null,

                CreatedAt = scenario == "expired"
                    ? now.AddMinutes(-11) : now,

                UpdatedAt = now,

                ExpiresAtUtc = scenario == "expired"
                    ? now.AddMinutes(-1)
                    : now.AddMinutes(10)
            });

            await db.SaveChangesAsync();
        }

        var parentConfig = f.Services
            .GetRequiredService<IConfiguration>();

        using var derived = f.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Jwt:SigningKey"] =
                            parentConfig["Jwt:SigningKey"],

                        ["Jwt:Issuer"] =
                            parentConfig["Jwt:Issuer"],

                        ["Jwt:Audience"] =
                            parentConfig["Jwt:Audience"],

                        ["PhonePe:Enabled"] = "true",

                        ["PhonePe:CheckoutEnabled"] =
                            scenario == "disabled"
                                ? "false" : "true",

                        ["PhonePe:Environment"] = "UAT",

                        ["PhonePe:ClientId"] =
                            "SYNTHETIC-TEST-CLIENT",

                        ["PhonePe:ClientSecret"] =
                            "SYNTHETIC-TEST-SECRET",

                        ["PhonePe:ClientVersion"] = "1",

                        ["PhonePe:MerchantAccountId"] =
                            "SYNTHETIC-TEST-MERCHANT",

                        ["PhonePe:RedirectUrl"] =
                            "https://groudeal.example.invalid/return",

                        ["PhonePe:AllowedCheckoutHosts"] =
                            "checkout.example.invalid",

                        ["PhonePe:PaymentExpirySeconds"] =
                            "600",

                        ["PhonePe:WebhookEnabled"] = "false",

                        ["PhonePe:WorkerEnabled"] = "false",

                        ["Commerce:InstantCheckoutEnabled"] =
                            "true"
                    });
            });

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPhonePeClient>();

                services.AddSingleton<IPhonePeClient>(fake);

                services.AddHttpClient("PhonePe")
                    .ConfigurePrimaryHttpMessageHandler(
                        () => new CheckoutBlockedHttpHandler());
            });
        });

        using var client = derived.CreateClient();

        Assert.Same(
            fake,
            derived.Services.GetRequiredService<IPhonePeClient>());

        if (scenario == "wrong_customer")
        {
            var otherUser = await Register(
                client, "checkout-api-other");

            await Login(client, otherUser);
        }
        else if (scenario != "anonymous")
        {
            client.DefaultRequestHeaders.Authorization =
                customer.DefaultRequestHeaders.Authorization;
        }

        var requestedId = scenario switch
        {
            "invalid_id" => Guid.Empty,
            "missing_order" => Guid.NewGuid(),
            _ => orderId
        };

        var endpoint =
            $"/api/v1/instant-orders/{requestedId}/checkout";

        Task<HttpResponseMessage> Checkout()
            => client.PostAsync(endpoint, null);

        async Task VerifyReady(HttpResponseMessage response)
        {
            Assert.Equal(200, (int)response.StatusCode);

            Assert.True(
                response.Headers.CacheControl?.NoStore == true);

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            var root = document.RootElement;

            Assert.Equal(
                "Ready",
                root.GetProperty("state").GetString());

            Assert.Equal(
                orderId,
                root.GetProperty("localOrderId").GetGuid());

            Assert.Equal(
                CheckoutTestClient.ValidUrl,
                root.GetProperty("checkoutUrl").GetString());

            Assert.Equal(
                10000L,
                root.GetProperty("amountMinor").GetInt64());

            Assert.Equal(
                "INR",
                root.GetProperty("currency").GetString());
        }

        if (scenario == "concurrent")
        {
            var responses = await Task.WhenAll(
                Enumerable.Range(0, 6)
                    .Select(_ => Checkout()));

            foreach (var response in responses)
            {
                using (response)
                {
                    Assert.Contains(
                        (int)response.StatusCode,
                        new[] { 200, 202 });

                    if ((int)response.StatusCode == 200)
                    {
                        await VerifyReady(response);
                    }
                    else
                    {
                        using var document =
                            JsonDocument.Parse(
                                await response.Content
                                    .ReadAsStringAsync());

                        Assert.Equal(
                            JsonValueKind.Null,
                            document.RootElement
                                .GetProperty("checkoutUrl")
                                .ValueKind);
                    }
                }
            }

            using var final = await Checkout();
            await VerifyReady(final);
        }
        else
        {
            using var response = await Checkout();

            Assert.Equal(
                expectedStatus,
                (int)response.StatusCode);

            if (scenario is "success" or "duplicate")
            {
                await VerifyReady(response);
            }

            if (scenario == "duplicate")
            {
                using var retry = await Checkout();
                await VerifyReady(retry);
            }

            if (scenario == "timeout")
            {
                using var retry = await Checkout();

                Assert.Equal(
                    202, (int)retry.StatusCode);

                using var document = JsonDocument.Parse(
                    await retry.Content.ReadAsStringAsync());

                Assert.Equal(
                    "Unknown",
                    document.RootElement
                        .GetProperty("state").GetString());

                Assert.Equal(
                    JsonValueKind.Null,
                    document.RootElement
                        .GetProperty("checkoutUrl").ValueKind);
            }
        }

        var success = scenario is
            "success" or "duplicate" or "concurrent";

        var ambiguous = scenario == "timeout";

        Assert.Equal(
            success || ambiguous ? 1 : 0,
            fake.Calls);

        await using var verifyScope =
            f.Services.CreateAsyncScope();

        var verify = verifyScope.ServiceProvider
            .GetRequiredService<MarketplaceDb>();

        var order = await verify.InstantOrders
            .AsNoTracking()
            .SingleAsync(o => o.Id == orderId);

        Assert.Null(order.PaidAtUtc);

        var links = await verify.PhonePePaymentLinks
            .AsNoTracking()
            .Where(l => l.InstantOrderId == orderId)
            .ToListAsync();

        if (success || ambiguous)
        {
            var link = Assert.Single(links);

            Assert.Equal(
                10000L, link.ExpectedAmountMinor);

            Assert.Equal(
                success
                    ? PhonePeCheckoutState.Ready
                    : PhonePeCheckoutState.Unknown,
                link.CheckoutState);

            if (success)
            {
                Assert.Equal(
                    fake.ProviderOrderId,
                    link.ProviderOrderId);

                Assert.NotNull(link.CheckoutUrl);

                Assert.DoesNotContain(
                    CheckoutTestClient.ValidUrl,
                    link.CheckoutUrl!);
            }
            else
            {
                Assert.Null(link.CheckoutUrl);
            }
        }
        else
        {
            Assert.Empty(links);
        }
    }

    private sealed class CheckoutBlockedHttpHandler
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            throw new InvalidOperationException(
                "External PhonePe calls are forbidden in API tests.");
        }
    }
}
