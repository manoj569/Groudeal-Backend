using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    private static ApiFactory ActivationCheckoutHost(SellerMvpFixture x, CommercialClock clock,
        ActivationCheckoutClient provider, string? disabled = null)
    {
        var parent = x.Factory.Services.GetRequiredService<IConfiguration>();
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = parent["Jwt:SigningKey"],
            ["Jwt:Issuer"] = parent["Jwt:Issuer"],
            ["Jwt:Audience"] = parent["Jwt:Audience"],
            ["SellerMvp:Enabled"] = "true",
            ["PhonePe:Enabled"] = "true",
            ["PhonePe:CheckoutEnabled"] = "true",
            ["PhonePe:SellerActivationCheckoutEnabled"] = "true",
            ["PhonePe:Environment"] = "UAT",
            ["PhonePe:ClientId"] = "SYNTHETIC-TEST-CLIENT",
            ["PhonePe:ClientSecret"] = "SYNTHETIC-TEST-SECRET",
            ["PhonePe:ClientVersion"] = "1",
            ["PhonePe:MerchantAccountId"] = "SYNTHETIC-TEST-MERCHANT",
            ["PhonePe:RedirectUrl"] = "https://groudeal.example.invalid/return",
            ["PhonePe:AllowedCheckoutHosts"] = "checkout.example.invalid",
            ["PhonePe:PaymentExpirySeconds"] = "600",
            ["PhonePe:WorkerEnabled"] = "false",
            ["PhonePe:WebhookEnabled"] = "false"
        };
        if (disabled != null) settings[disabled] = "false";
        return new ApiFactory(x.Database.Connection, overrides: settings, configureServices: services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.RemoveAll<IPhonePeClient>();
            services.AddSingleton<IPhonePeClient>(provider);
            services.AddHttpClient("PhonePe").ConfigurePrimaryHttpMessageHandler(() => new CheckoutBlockedHttpHandler());
        });
    }

    [Theory]
    [InlineData("PhonePe:CheckoutEnabled")]
    [InlineData("PhonePe:SellerActivationCheckoutEnabled")]
    [InlineData("PhonePe:Enabled")]
    public async Task SellerMvp_activation_checkout_disabled_returns_safe_503_without_mutation(string disabled)
    {
        var clock = new CommercialClock();
        var x = await SellerMvpSetup(clock: clock);
        try
        {
            // Issue authentication tokens before advancing only the business fixture clock.
            using var otherIdentity = x.Factory.CreateClient();
            var otherUser = await Register(otherIdentity, "activation-checkout-other"); await Login(otherIdentity, otherUser);
            await Read<SellerShopView>(await otherIdentity.PutAsJsonAsync("/api/v1/seller-mvp/me/shop",
                new SellerShopDraftRequest("other-checkout-shop", 0, "Other synthetic shop", "Fixture", "Grocery", ShopMobility.Fixed)));
            clock.Offset = TimeSpan.FromHours(25);
            var request = new SellerActivationRequest("checkout-correction-paid", SellerActivationSource.Paid);
            var activation = await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations", request));
            var provider = new ActivationCheckoutClient(clock);
            using var host = ActivationCheckoutHost(x, clock, provider, disabled);
            using var client = host.CreateClient();
            client.DefaultRequestHeaders.Authorization = x.Seller.DefaultRequestHeaders.Authorization;
            var endpoint = $"/api/v1/seller-mvp/me/activations/{activation.Id}/phonepe-checkout";
            for (var attempt = 0; attempt < 2; attempt++)
            {
                using var response = await client.PostAsync(endpoint, null);
                Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
                Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
                Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
                Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
                var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(503, problem.GetProperty("status").GetInt32());
                Assert.Equal("Checkout unavailable", problem.GetProperty("title").GetString());
                Assert.Equal("Online checkout is currently unavailable.", problem.GetProperty("detail").GetString());
                Assert.False(problem.TryGetProperty("checkoutUrl", out _));
            }
            var after = await Read<SellerActivationView>(await client.GetAsync($"/api/v1/seller-mvp/me/activations/{activation.Id}"));
            Assert.Equal(activation, after with { ServerTimeUtc = activation.ServerTimeUtc });
            var replay = await Read<SellerActivationView>(await client.PostAsJsonAsync("/api/v1/seller-mvp/me/activations", request));
            Assert.Equal(activation.Id, replay.Id);
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",
                request with { IdempotencyKey = "checkout-correction-second" })).StatusCode);
            using var anonymous = host.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(endpoint, null)).StatusCode);
            using var other = host.CreateClient();
            other.DefaultRequestHeaders.Authorization = otherIdentity.DefaultRequestHeaders.Authorization;
            Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync(endpoint, null)).StatusCode);
            await using var scope = host.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(0, provider.Calls);
            Assert.False(await db.PhonePePaymentLinks.AnyAsync(l => l.SellerActivationId == activation.Id));
            Assert.Equal(1, await db.SellerActivations.CountAsync(a => a.SellerId == x.SellerId && a.Source == SellerActivationSource.Paid));
            var saved = await db.SellerActivations.SingleAsync(a => a.Id == activation.Id);
            Assert.Equal(SellerActivationState.PendingPayment, saved.State); Assert.Equal(10000, saved.AmountMinor);
            Assert.Null(saved.VerifiedAtUtc); Assert.Null(saved.StartsAtUtc); Assert.Null(saved.EndsAtUtc);
        }
        finally { await DisposeSellerMvp(x); }
    }

    [Theory]
    [InlineData("ready")]
    [InlineData("concurrent")]
    [InlineData("unexpected")]
    public async Task SellerMvp_activation_checkout_enabled_reuses_one_payment_and_does_not_grant_activation(string scenario)
    {
        var clock = new CommercialClock(); var x = await SellerMvpSetup(clock: clock);
        try
        {
            clock.Offset = TimeSpan.FromHours(25);
            var activation = await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",
                new SellerActivationRequest("enabled-checkout-intent", SellerActivationSource.Paid)));
            var provider = new ActivationCheckoutClient(clock, scenario == "unexpected");
            using var host = ActivationCheckoutHost(x, clock, provider);
            using var client = host.CreateClient(); client.DefaultRequestHeaders.Authorization = x.Seller.DefaultRequestHeaders.Authorization;
            var endpoint = $"/api/v1/seller-mvp/me/activations/{activation.Id}/phonepe-checkout";
            if (scenario == "ready")
            {
                var document = await Read<JsonElement>(await client.GetAsync("/openapi/v1.json"));
                var responses = document.GetProperty("paths")
                    .GetProperty("/api/v1/seller-mvp/me/activations/{id}/phonepe-checkout")
                    .GetProperty("post").GetProperty("responses");
                Assert.Contains(nameof(PhonePeCheckoutResult), responses.GetProperty("200").GetProperty("content")
                    .GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());
                Assert.True(responses.GetProperty("503").GetProperty("content").TryGetProperty("application/problem+json", out _));
            }
            if (scenario == "unexpected")
            {
                using var response = await client.PostAsync(endpoint, null);
                Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
                var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal("An unexpected error occurred.", problem.GetProperty("title").GetString());
                var recovery = await Read<PhonePeCheckoutResult>(await client.PostAsync(endpoint, null));
                Assert.Equal(PhonePeCheckoutState.Unknown, recovery.State); Assert.Null(recovery.CheckoutUrl);
                Assert.Equal(1, provider.Calls);
                var pending = await Read<SellerActivationView>(await client.GetAsync($"/api/v1/seller-mvp/me/activations/{activation.Id}"));
                Assert.Equal(SellerActivationState.PendingPayment, pending.State); Assert.Null(pending.StartsAtUtc);
                return;
            }
            if (scenario == "concurrent")
            {
                var raced = await Task.WhenAll(client.PostAsync(endpoint, null), client.PostAsync(endpoint, null));
                foreach (var response in raced) { Assert.Equal(HttpStatusCode.OK, response.StatusCode); response.Dispose(); }
            }
            var first = await Read<PhonePeCheckoutResult>(await client.PostAsync(endpoint, null));
            var replay = await Read<PhonePeCheckoutResult>(await client.PostAsync(endpoint, null));
            Assert.Equal(PhonePeCheckoutState.Ready, first.State); Assert.Equal(first, replay);
            Assert.Equal(activation.Id, first.SellerActivationId); Assert.Equal("SellerActivation", first.Purpose);
            Assert.Equal(ActivationCheckoutClient.Url, first.CheckoutUrl); Assert.Equal(10000, first.AmountMinor);
            Assert.Equal(1, provider.Calls);
            await using var scope = host.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(1, await db.PhonePePaymentLinks.CountAsync(l => l.SellerActivationId == activation.Id));
            var saved = await db.SellerActivations.SingleAsync(a => a.Id == activation.Id);
            Assert.Equal(SellerActivationState.PendingPayment, saved.State); Assert.Null(saved.VerifiedAtUtc); Assert.Null(saved.StartsAtUtc);
        }
        finally { await DisposeSellerMvp(x); }
    }

    private sealed class ActivationCheckoutClient(TimeProvider clock, bool unexpected = false) : IPhonePeClient
    {
        public const string Url = "https://checkout.example.invalid/pay?token=synthetic-activation";
        private int calls;
        public int Calls => Volatile.Read(ref calls);
        public async Task<PhonePePaymentResponse> CreatePaymentAsync(string merchantOrderId, long amountInPaise, int expirySeconds, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref calls);
            Assert.StartsWith("GD-S-", merchantOrderId); Assert.Equal(10000, amountInPaise);
            if (unexpected) throw new InvalidOperationException("Synthetic unexpected provider failure.");
            await Task.Delay(150, cancellationToken);
            return new() { OrderId = "SYNTHETIC-ACTIVATION-PROVIDER", State = "PENDING", RedirectUrl = Url,
                ExpireAt = clock.GetUtcNow().AddSeconds(expirySeconds).ToUnixTimeMilliseconds() };
        }
    }
}
