using System.Net.Http.Json;
using GroupBuy.Application;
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
    public async Task PhonePe_group_checkout_api(
        string scenario,
        int expectedStatus)
    {
        var x = await Setup(
            10, true, disableWorker: true);

        using var f = x.Factory;
        using var admin = x.Admin;
        using var seller = x.Seller;
        using var customer = x.Customer;

        var order = await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync(
            "/api/v1/mvp/customer/orders", Checkout(x.Campaign, 1)));
        var orderId = order.Id;
        
        long amount;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            var local = await db.PaymentOrders.SingleAsync(o => o.Id == orderId);
            local.Provider = "phonepe";
            local.ProviderOrderId = null;
            local.State = scenario == "cancelled" ? PaymentState.Failed : PaymentState.Creating;
            if (scenario == "expired") local.ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1);
            amount = local.MaximumAmountMinor;
            await db.SaveChangesAsync();
        }

        var fake = new GroupCheckoutTestClient(scenario, amount);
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
                        ["PhonePe:GroupCheckoutEnabled"] = "true",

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
            $"/api/v1/mvp/customer/orders/{requestedId}/checkout";

        Task<HttpResponseMessage> StartCheckout()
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
                GroupCheckoutTestClient.ValidUrl,
                root.GetProperty("checkoutUrl").GetString());

            Assert.Equal(
                amount,
                root.GetProperty("amountMinor").GetInt64());

            Assert.Equal(
                "INR",
                root.GetProperty("currency").GetString());
        }

        if (scenario == "concurrent")
        {
            var responses = await Task.WhenAll(
                Enumerable.Range(0, 6)
                    .Select(_ => StartCheckout()));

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

            using var final = await StartCheckout();
            await VerifyReady(final);
        }
        else
        {
            using var response = await StartCheckout();

            Assert.Equal(
                expectedStatus,
                (int)response.StatusCode);

            if (scenario is "success" or "duplicate")
            {
                await VerifyReady(response);
            }

            if (scenario == "duplicate")
            {
                using var retry = await StartCheckout();
                await VerifyReady(retry);
            }

            if (scenario == "timeout")
            {
                using var retry = await StartCheckout();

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

        var storedOrder = await verify.PaymentOrders
            .AsNoTracking()
            .SingleAsync(o => o.Id == orderId);

        Assert.Null(storedOrder.CapturedAtUtc);

        var links = await verify.PhonePePaymentLinks
            .AsNoTracking()
            .Where(l => l.PaymentOrderId == orderId)
            .ToListAsync();

        if (success || ambiguous)
        {
            var link = Assert.Single(links);

            Assert.Equal(
                amount, link.ExpectedAmountMinor);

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
                    GroupCheckoutTestClient.ValidUrl,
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

    private sealed class GroupCheckoutTestClient(string scenario, long amount) : IPhonePeClient
    {
        public const string ValidUrl = "https://checkout.example.invalid/pay?token=synthetic";
        private int calls;
        public int Calls => Volatile.Read(ref calls);
        public string ProviderOrderId { get; } = $"TEST-{Guid.NewGuid():N}";
        public async Task<PhonePePaymentResponse> CreatePaymentAsync(string merchantOrderId, long amountInPaise, int expirySeconds, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref calls);
            Assert.StartsWith("GD-G-", merchantOrderId);
            Assert.Equal(amount, amountInPaise);
            Assert.InRange(expirySeconds, 300, 600);
            if (scenario == "concurrent") await Task.Delay(200, cancellationToken);
            if (scenario == "timeout") throw new TimeoutException("Synthetic timeout.");
            return new PhonePePaymentResponse { OrderId = ProviderOrderId, State = "PENDING", ExpireAt = DateTimeOffset.UtcNow.AddSeconds(expirySeconds).ToUnixTimeMilliseconds(), RedirectUrl = ValidUrl };
        }
    }
}
