using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace GroupBuy.IntegrationTests;

// Compiled only in an isolated source copy. No helper is installed in the API.
public partial class BackendTests
{
    private sealed class BrowserClock : TimeProvider
    {
        private long offsetTicks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddTicks(Interlocked.Read(ref offsetTicks));
        public void Advance(TimeSpan duration) => Interlocked.Add(ref offsetTicks, duration.Ticks);
    }
    private sealed class BrowserProvider : IPhonePeClient
    {
        public Task<PhonePePaymentResponse> CreatePaymentAsync(string id, long amount, int expiry, CancellationToken cancellationToken = default)
            => Task.FromResult(new PhonePePaymentResponse { OrderId = "fixture-" + id, State = "PENDING",
                ExpireAt = DateTimeOffset.UtcNow.AddSeconds(expiry - 1).ToUnixTimeMilliseconds(),
                RedirectUrl = "https://mercury-uat.phonepe.com/phase4-simulator" });
    }

    private sealed class RejectProviderNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new InvalidOperationException("External provider traffic is forbidden in browser acceptance.");
    }

    private sealed class BrowserProxyClients(HttpClient[] clients) : IDisposable
    {
        public HttpClient this[int device] => clients[device];
        public void Dispose() { foreach (var client in clients) client.Dispose(); }
    }

    [Fact]
    public async Task Phase4CustomerBrowserAgainstPostgres()
    {
        var frontend = Environment.GetEnvironmentVariable("GROUPBUY_PHASE4_FRONTEND") ?? throw new InvalidOperationException("Frontend path required.");
        var evidence = Environment.GetEnvironmentVariable("GROUPBUY_PHASE4_EVIDENCE") ?? throw new InvalidOperationException("Evidence path required.");
        await using var isolated = await fixture.CreateScenarioAsync();
        var target = new NpgsqlConnectionStringBuilder(isolated.Connection);
        Assert.Equal("127.0.0.1", target.Host); Assert.Equal("phase4_fixture", target.Username);
        Assert.StartsWith("groupbuy_test_", target.Database); Assert.DoesNotContain(target.Port, new[] { 5432, 55432 });
        var settings = new Dictionary<string, string?> {
            ["Commerce:InstantCheckoutEnabled"] = "true", ["PhonePe:Enabled"] = "true", ["PhonePe:Environment"] = "UAT",
            ["PhonePe:ClientId"] = "fixture-client", ["PhonePe:ClientSecret"] = "fixture-secret", ["PhonePe:ClientVersion"] = "1",
            ["PhonePe:MerchantAccountId"] = "fixture-merchant", ["PhonePe:CheckoutEnabled"] = "true",
            ["PhonePe:GroupCheckoutEnabled"] = "false", ["PhonePe:WorkerEnabled"] = "false", ["PhonePe:WebhookEnabled"] = "false",
            ["PhonePe:AllowedCheckoutHosts"] = "mercury-uat.phonepe.com", ["PhonePe:RedirectUrl"] = "https://groudeal.example.invalid/return",
            ["Authentication:Consent:TermsVersion"] = "test-terms-v1", ["Authentication:Consent:PrivacyVersion"] = "test-privacy-v1"
        };
        var clock = new BrowserClock();
        var x = await new BackendTests(isolated).Setup(target: 4, tier: true, disableWorker: true, demandLinked: true,
            sellerPostalCode: "900001", setupOverrides: settings, configureServices: services => {
                services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(clock);
                services.RemoveAll<IPhonePeClient>(); services.AddSingleton<IPhonePeClient>(new BrowserProvider());
                foreach (var d in services.Where(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType?.Namespace == typeof(PhonePeWebhookWorker).Namespace).ToArray()) services.Remove(d);
                services.AddHttpClient("PhonePe").ConfigurePrimaryHttpMessageHandler(() => new RejectProviderNetwork());
            });
        using var factory = x.Factory; using var customer = x.Customer; using var seller = x.Seller; using var admin = x.Admin;
        // TestServer has no real socket peer. Model separate devices through its
        // documented transport callback, preserving the shipping IP-based limiter.
        HttpClient NetworkClient(int slot) => new(factory.Server.CreateHandler(context =>
            context.Connection.RemoteIpAddress = IPAddress.Parse($"127.0.0.{slot}"))) { BaseAddress = new Uri("http://localhost") };
        var authLimits = Assert.IsType<GroupBuy.API.AuthenticationRateLimitSettings>(factory.Services.GetRequiredService<GroupBuy.API.AuthenticationRateLimitSettings>());
        Assert.Equal(10, authLimits.CreateOptions().PermitLimit);
        Assert.DoesNotContain(factory.Services.GetServices<IHostedService>(), s => s.GetType().Name.Contains("Worker"));
        Assert.Equal("Development", factory.Services.GetRequiredService<IHostEnvironment>().EnvironmentName);
        var otp = factory.Services.GetRequiredService<IOtpDeliveryProvider>();
        Assert.False(otp.Supports("email")); Assert.False(otp.Supports("mobile"));
        var buyers = new List<HttpClient> { customer }; var users = new List<UserResponse> { await Read<UserResponse>(await customer.GetAsync("/api/v1/auth/me")) };
        try
        {
            for (var i = 1; i < 5; i++) { var c = NetworkClient(16 + i); buyers.Add(c); var u = await Register(c, "browser-" + i); users.Add(u); await Login(c, u); }
            foreach (var c in buyers) Assert.True((await c.PostAsJsonAsync("/api/v1/me/consent", new { termsVersion = "test-terms-v1", privacyVersion = "test-privacy-v1" })).IsSuccessStatusCode);
            Guid variant, location;
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                Assert.Empty(await db.Database.GetPendingMigrationsAsync());
                Assert.Contains("20261130155328_AddInstantPickupPass", await db.Database.GetAppliedMigrationsAsync());
                await db.Database.OpenConnectionAsync();
                await using var cmd = db.Database.GetDbConnection().CreateCommand(); cmd.CommandText = "SELECT current_database() || '|' || current_user || '|' || host(inet_server_addr()) || '|' || inet_server_port()::text";
                var actual = (string)(await cmd.ExecuteScalarAsync())!;
                Assert.Equal($"{target.Database}|phase4_fixture|127.0.0.1|{target.Port}", actual);
                var c = await db.Campaigns.SingleAsync(c => c.Id == x.Campaign); variant = c.ProductVariantId; location = c.SellerLocationId;
                await File.WriteAllTextAsync(Path.Combine(evidence, "database-identity.json"), JsonSerializer.Serialize(new { host = target.Host, target.Port, database = target.Database, role = target.Username, migrationsCurrent = true, actualIdentityVerified = true, workerCount = 0, simulator = "test-only UAT stub and Sandbox gateway" }));
            }
            var stock = (await Read<PageResponse<InventoryResponse>>(await seller.GetAsync("/api/v1/seller/inventory"))).Items.Single(i => i.VariantId == variant);
            await Read<InventoryResponse>(await seller.PutAsJsonAsync($"/api/v1/seller/inventory/{variant}", new InventoryRequest(stock.AvailableQuantity + 10, stock.Version)));
            Assert.True((await seller.PutAsJsonAsync($"/api/v1/seller/variants/{variant}/instant-price", new { unitPrice = 100m })).IsSuccessStatusCode);
            var baselineStock = stock.AvailableQuantity + 10;
            var capability = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            Guid? fillerOrder = null;
            async Task ProcessRefunds()
            {
                await using var scope = factory.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IPhaseOne>().Process(CancellationToken.None);
            }
            async Task ReadyGroup(Guid orderId, HttpClient owner, bool confirmChoice = true)
            {
                var order = await Read<PaymentOrderResponse>(await owner.GetAsync($"/api/v1/mvp/customer/orders/{orderId}"));
                var id = order.FulfillmentId ?? throw new InvalidOperationException("Expected owned group fulfillment after finalization.");
                if (confirmChoice) Assert.True((await owner.PostAsync($"/api/v1/mvp/customer/fulfillments/{id}/confirm-choice", null)).IsSuccessStatusCode);
                else Assert.True((await Read<FulfillmentResponse>(await owner.GetAsync($"/api/v1/mvp/customer/fulfillments/{id}"))).ChoiceConfirmed);
                foreach (var state in new[] { FulfillmentState.Preparing, FulfillmentState.ReadyForCollection })
                    await Read<FulfillmentResponse>(await seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{id}/status", new FulfillmentAction(state, null)));
            }
            var builder = WebApplication.CreateSlimBuilder(); builder.Logging.ClearProviders(); builder.Configuration["AllowedHosts"] = "127.0.0.1";
            builder.WebHost.ConfigureKestrel(s => s.Listen(IPAddress.Loopback, 0));
            await using var bridge = builder.Build(); var assets = Path.Combine(frontend, "dist");
            bridge.UseStaticFiles(new StaticFileOptions { FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(assets) });
            // Raw TestServer handlers retain no cookies. Each fresh browser context
            // represents one device; only the fixture capability can select it.
            using var downstreams = new BrowserProxyClients(Enumerable.Range(0, 8).Select(i => NetworkClient(64 + i)).ToArray());
            bridge.MapMethods("/api/v1/{**path}", ["GET", "POST", "PUT", "PATCH", "DELETE"], async (HttpContext context) => {
                var device = 0;
                if (context.Request.Headers["X-Fixture-Capability"] == capability &&
                    int.TryParse(context.Request.Headers["X-Fixture-Device"], out var selected) && selected is >= 1 and <= 7) device = selected;
                using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), context.Request.Path.Value + context.Request.QueryString.Value);
                if (context.Request.ContentLength is > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding")) request.Content = new StreamContent(context.Request.Body);
                if (context.Request.ContentType is { } type) request.Content?.Headers.TryAddWithoutValidation("Content-Type", type);
                foreach (var h in new[] { "Authorization", "Cookie" }) if (context.Request.Headers.TryGetValue(h, out var v)) request.Headers.TryAddWithoutValidation(h, v.ToString());
                using var response = await downstreams[device].SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
                if (response.Headers.TryGetValues("Set-Cookie", out var cookies)) foreach (var c in cookies) context.Response.Headers.Append("Set-Cookie", c);
                context.Response.StatusCode = (int)response.StatusCode; context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers["X-Groudeal-Test-Origin"] = "phase4-disposable-postgres"; context.Response.ContentType = response.Content.Headers.ContentType?.ToString();
                await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
            });
            bridge.MapPost("/__test/{action}", async (string action, HttpContext context) => {
                if (context.Request.Headers["X-Fixture-Capability"] != capability) return Results.NotFound();
                try
                {
                var body = await context.Request.ReadFromJsonAsync<JsonElement>();
                var buyer = body.GetProperty("buyer").GetInt32(); Assert.InRange(buyer, 0, buyers.Count - 1);
                var id = body.TryGetProperty("id", out var idValue) ? idValue.GetGuid() : Guid.Empty;
                var owner = buyers[buyer];
                await using var scope = factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                if (action == "inventory")
                {
                    var inventory = await db.Inventories.SingleAsync(i => i.ProductVariantId == variant);
                    var offer = await scope.ServiceProvider.GetRequiredService<Marketplace>().InstantOffer(variant, CancellationToken.None);
                    return Results.Ok(new { physical = inventory.AvailableQuantity, free = offer.AvailableQuantity, version = inventory.Version });
                }
                if (action == "instant-pay")
                {
                    var order = await db.InstantOrders.SingleAsync(o => o.Id == id && o.CustomerId == users[buyer].Id);
                    var link = await db.PhonePePaymentLinks.SingleAsync(l => l.InstantOrderId == id);
                    Assert.Equal(decimal.ToInt64(order.TotalAmount * 100), link.ExpectedAmountMinor);
                    var inbox = new PhonePeWebhookInboxService(db, TimeProvider.System);
                    var payload = new PhonePeWebhookPayload { Event = PhonePeWebhookEvents.OrderCompleted, Payload = new PhonePeWebhookEventData { MerchantOrderId = link.MerchantOrderId, OrderId = link.ProviderOrderId!, Amount = link.ExpectedAmountMinor, State = "COMPLETED" } };
                    var queued = await inbox.EnqueueAsync(payload); var lease = await new PhonePeWebhookLeaseService(db, TimeProvider.System).AcquireAsync(); Assert.NotNull(lease); Assert.Equal(queued.InboxId, lease.InboxId);
                    var verification = new PhonePeWebhookVerificationResult(lease.InboxId, lease.LeaseToken, false, link.MerchantOrderId, link.ProviderOrderId!, link.ExpectedAmountMinor, PhonePeVerificationState.Completed, "COMPLETED");
                    var options = scope.ServiceProvider.GetRequiredService<IOptions<PhonePeOptions>>();
                    var market = scope.ServiceProvider.GetRequiredService<Marketplace>();
                    Assert.True(await market.ReconcilePhonePeInstantPaymentAsync(verification, new PhonePeReconciliationTransaction(db, TimeProvider.System, options), new PhonePePaymentLinkService(db, TimeProvider.System, scope.ServiceProvider.GetRequiredService<IConfiguration>(), options)));
                    await inbox.EnqueueAsync(payload); // same provider event is deduplicated
                    Assert.Equal(1, await db.PhonePePaymentLinks.CountAsync(l => l.InstantOrderId == id));
                }
                else if (action == "expire-unpaid")
                {
                    Assert.Equal(CampaignStatus.Completed, await db.Campaigns.Where(c => c.Id == x.Campaign).Select(c => c.Status).SingleAsync());
                    Assert.True(await db.InstantOrders.AnyAsync(o => o.Id == id && o.CustomerId == users[buyer].Id && o.Status == InstantOrderStatus.PendingPayment && o.PaidAtUtc == null));
                    clock.Advance(TimeSpan.FromMinutes(11));
                }
                else if (action == "instant-ready")
                { Assert.True(await db.InstantOrders.AnyAsync(o => o.Id == id && o.CustomerId == users[buyer].Id)); await Read<InstantOrderResponse>(await seller.PostAsync($"/api/v1/seller/instant-orders/{id}/ready", null)); }
                else if (action == "instant-redeem")
                {
                    Assert.True(await db.InstantOrders.AnyAsync(o => o.Id == id && o.CustomerId == users[buyer].Id));
                    var secret = new SecretRequest(body.GetProperty("secret").GetString()!);
                    var first = await seller.PostAsJsonAsync($"/api/v1/seller/instant-orders/{id}/redeem", secret);
                    var replay = await seller.PostAsJsonAsync($"/api/v1/seller/instant-orders/{id}/redeem", secret);
                    Assert.Equal(HttpStatusCode.OK, first.StatusCode); Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
                }
                else if (action == "refunds") await ProcessRefunds();
                else if (action == "failed-payment")
                { Assert.True(await db.PaymentOrders.AnyAsync(o => o.Id == id && o.CustomerId == users[buyer].Id && o.CampaignId == x.Campaign)); await Read<PaymentOrderResponse>(await owner.PostAsync($"/api/v1/mvp/customer/orders/{id}/sandbox?success=false", null)); }
                else if (action == "group-finalize")
                {
                    Assert.True(await db.PaymentOrders.AnyAsync(o => o.Id == id && o.CustomerId == users[buyer].Id && o.CampaignId == x.Campaign && o.CapturedAtUtc != null));
                    var quote = await Read<CheckoutQuoteResponse>(await buyers[4].PostAsJsonAsync($"/api/v1/group-buys/{x.Campaign}/checkout/quote", new CheckoutQuoteRequest(3, OrderFulfillmentMode.SellerPickup)));
                    var created = await Read<CheckoutStatusResponse>(await buyers[4].PostAsJsonAsync($"/api/v1/group-buys/{x.Campaign}/checkout/confirm", new CheckoutConfirmRequest(quote.QuoteId)));
                    fillerOrder = created.Order.Id; await Read<PaymentOrderResponse>(await buyers[4].PostAsync($"/api/v1/mvp/customer/orders/{fillerOrder}/sandbox?success=true", null));
                    var finalized = await Read<TierCampaignResponse>(await seller.PostAsync($"/api/v1/mvp/seller/campaigns/{x.Campaign}/finalize", null));
                    Assert.Equal(60m, finalized.FinalUnitPrice); Assert.Equal(4m, finalized.FinalQuantity);
                    await ProcessRefunds(); await ReadyGroup(fillerOrder.Value, buyers[4]);
                }
                else if (action == "group-ready")
                {
                    Assert.True(await db.PaymentOrders.AnyAsync(o => o.Id == id && o.CustomerId == users[buyer].Id && o.CampaignId == x.Campaign && o.CapturedAtUtc != null));
                    await ReadyGroup(id, owner, confirmChoice: false);
                }
                else if (action == "group-redeem")
                {
                    var order = await Read<PaymentOrderResponse>(await owner.GetAsync($"/api/v1/mvp/customer/orders/{id}"));
                    var path = $"/api/v1/mvp/seller/fulfillments/{order.FulfillmentId}/handover"; var secret = new SecretRequest(body.GetProperty("secret").GetString()!);
                    Assert.Equal(HttpStatusCode.OK, (await seller.PostAsJsonAsync(path, secret)).StatusCode); Assert.Equal(HttpStatusCode.Conflict, (await seller.PostAsJsonAsync(path, secret)).StatusCode);
                    var filler = await Read<PaymentOrderResponse>(await buyers[4].GetAsync($"/api/v1/mvp/customer/orders/{fillerOrder}"));
                    var pass = await Read<FulfillmentPass>(await buyers[4].PostAsync($"/api/v1/mvp/customer/fulfillments/{filler.FulfillmentId}/pass", null));
                    await Read<FulfillmentResponse>(await seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{filler.FulfillmentId}/handover", new SecretRequest(pass.OpaqueToken)));
                }
                else if (action == "check-cancel")
                {
                    var o = await db.PaymentOrders.SingleAsync(o => o.Id == id && o.CustomerId == users[buyer].Id); Assert.Equal(x.Campaign, o.CampaignId);
                    var refunds = await db.PaymentRefunds.Where(r => r.PaymentOrderId == id).ToListAsync(); Assert.Single(refunds); Assert.Equal(o.MaximumAmountMinor, refunds[0].AmountMinor);
                    Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"/api/v1/mvp/customer/orders/{id}/cancel", null)).StatusCode);
                    Assert.Equal(1, await db.PaymentRefunds.CountAsync(r => r.PaymentOrderId == id));
                    Assert.Equal(0m, await db.Campaigns.Where(c => c.Id == x.Campaign).Select(c => c.ReservedQuantity).SingleAsync());
                    Assert.Equal(baselineStock, await db.Inventories.Where(i => i.ProductVariantId == variant).Select(i => i.AvailableQuantity).SingleAsync());
                }
                else return Results.NotFound();
                return Results.Ok(new { verified = true });
                }
                catch (Exception error)
                {
                    await File.AppendAllTextAsync(Path.Combine(evidence, "helper-errors.log"), action + ": " + SafeTestExceptionSummary.Summarize(error) + Environment.NewLine + error.StackTrace + Environment.NewLine);
                    return Results.Problem("Isolated fixture action failed; see value-free helper evidence.", statusCode: 500);
                }
            });
            bridge.MapFallback(async context => { context.Response.ContentType = "text/html"; await context.Response.SendFileAsync(Path.Combine(assets, "index.html"), context.RequestAborted); });
            await bridge.StartAsync(); var origin = bridge.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            await File.WriteAllTextAsync(Path.Combine(evidence, "backend-process-identity.json"), JsonSerializer.Serialize(new { processId = Environment.ProcessId, processPath = Environment.ProcessPath, origin, marker = "phase4-disposable-postgres", environment = "Development", proxy = "owned TestServer", otpDelivery = "unconfigured", backgroundWorkers = 0 }));
            var start = new ProcessStartInfo("node") { WorkingDirectory = frontend, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in new[] { "node_modules/@playwright/test/cli.js", "test", "--config", "playwright.real.config.ts" }) start.ArgumentList.Add(a);
            start.Environment["PHASE4_ORIGIN"] = origin; start.Environment["PHASE4_CAPABILITY"] = capability;
            // Playwright's default failure context is a DOM snapshot, which could
            // otherwise retain an active backup code even with tracing disabled.
            start.Environment["PLAYWRIGHT_NO_COPY_PROMPT"] = "1";
            start.Environment.Remove("DEBUG"); start.Environment.Remove("PWDEBUG");
            start.Environment["PHASE4_USERS"] = JsonSerializer.Serialize(users.Select(u => u.Email)); start.Environment["PHASE4_CAMPAIGN"] = x.Campaign.ToString();
            start.Environment["PHASE4_EVIDENCE"] = Path.Combine(frontend, ".local", "customer-1-30-final-validation");
            using var browser = Process.Start(start)!; var stdout = browser.StandardOutput.ReadToEndAsync(); var stderr = browser.StandardError.ReadToEndAsync();
            using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(20));
            try { await browser.WaitForExitAsync(deadline.Token); } finally { if (!browser.HasExited) browser.Kill(true); }
            await File.WriteAllTextAsync(Path.Combine(evidence, "real-browser.log"), await stdout + Environment.NewLine + await stderr); Assert.Equal(0, browser.ExitCode);
            await using var final = factory.Services.CreateAsyncScope(); var database = final.ServiceProvider.GetRequiredService<MarketplaceDb>();
            Assert.Equal(CampaignStatus.Completed, await database.Campaigns.Where(c => c.Id == x.Campaign).Select(c => c.Status).SingleAsync());
            var instant = await database.InstantOrders.Where(o => o.CustomerId == users[0].Id).ToListAsync(); Assert.Single(instant); Assert.Equal(InstantOrderStatus.Completed, instant[0].Status); Assert.Equal(200m, instant[0].TotalAmount);
            Assert.NotNull(instant[0].PaidAtUtc); Assert.NotNull(instant[0].ReadyAtUtc); Assert.NotNull(instant[0].CompletedAtUtc);
            Assert.Equal(baselineStock - 6m, await database.Inventories.Where(i => i.ProductVariantId == variant).Select(i => i.AvailableQuantity).SingleAsync());
            Assert.Equal(1, await database.PhonePePaymentLinks.CountAsync(p => p.InstantOrderId == instant[0].Id));
            Assert.Equal(1, await database.AuditLogs.CountAsync(a => a.EntityId == instant[0].Id && a.Action == "InstantPaymentCaptured"));
            Assert.Equal(1, await database.AuditLogs.CountAsync(a => a.EntityId == instant[0].Id && a.Action == "InstantPickupCompleted"));
            Assert.All(await database.PaymentRefunds.ToListAsync(), r => Assert.Equal(RefundState.Completed, r.State));
            var capturedGroup = await database.PaymentOrders.Where(o => o.CampaignId == x.Campaign && o.CapturedAtUtc != null).ToListAsync();
            Assert.Equal(3, capturedGroup.Count); Assert.Equal(40000L, capturedGroup.Sum(o => o.MaximumAmountMinor));
            var groupRefunds = await database.PaymentRefunds.Where(r => database.PaymentOrders.Any(o => o.Id == r.PaymentOrderId && o.CampaignId == x.Campaign)).ToListAsync();
            Assert.Equal(3, groupRefunds.Count); Assert.Equal(16000L, groupRefunds.Sum(r => r.AmountMinor));
            Assert.Equal(24000L, capturedGroup.Sum(o => o.MaximumAmountMinor) - groupRefunds.Sum(r => r.AmountMinor));
            await File.WriteAllTextAsync(Path.Combine(evidence, "business-assertions.json"), JsonSerializer.Serialize(new { browserPassed = true, campaignCompleted = true, instantOrders = 1, instantQuantity = 2, instantAmount = 200, stockBefore = baselineStock, stockAfter = baselineStock - 6m, groupFinalUnitPrice = 60, refundsCompleted = true, instantPaymentLinks = 1 }));
            // Rehearse recovery of the actual migrated synthetic journey records, separately
            // from the generic logical-restore regression. This proves no production recovery.
            var pgBin = Environment.GetEnvironmentVariable("GROUPBUY_TEST_PG_BIN") ?? throw new InvalidOperationException("Native PostgreSQL tools required.");
            var restoreName = "groupbuy_restore_phase4_" + Guid.NewGuid().ToString("N");
            var dump = Path.Combine(evidence, "synthetic-journey.dump");
            async Task PgTool(string name, params string[] args)
            {
                var tool = new ProcessStartInfo(Path.Combine(pgBin, name + ".exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var a in args) tool.ArgumentList.Add(a);
                tool.Environment["PGPASSWORD"] = target.Password; tool.Environment["PGHOST"] = target.Host; tool.Environment["PGPORT"] = target.Port.ToString(); tool.Environment["PGUSER"] = target.Username;
                using var p = Process.Start(tool)!; var output = p.StandardOutput.ReadToEndAsync(); var error = p.StandardError.ReadToEndAsync();
                using var toolDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(1));
                try { await p.WaitForExitAsync(toolDeadline.Token); }
                finally { if (!p.HasExited) p.Kill(true); }
                await output; await error; Assert.Equal(0, p.ExitCode);
            }
            await using var root = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(isolated.Connection) { Database = "postgres", Pooling = false }.ConnectionString);
            await root.OpenAsync();
            try
            {
                await using (var create = new NpgsqlCommand($"CREATE DATABASE {restoreName}", root)) await create.ExecuteNonQueryAsync();
                await PgTool("pg_dump", "--no-owner", "--no-privileges", "-Fc", "-f", dump, target.Database!);
                await PgTool("pg_restore", "--exit-on-error", "--no-owner", "--no-privileges", "-d", restoreName, dump);
                await using var restored = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(isolated.Connection) { Database = restoreName, Pooling = false }.ConnectionString);
                await restored.OpenAsync();
                await using var verify = new NpgsqlCommand("SELECT (SELECT count(*) FROM instant_orders WHERE \"Status\" = @completed AND \"TotalAmount\" = 200), (SELECT count(*) FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" = '20261130155328_AddInstantPickupPass'), (SELECT count(*) FROM information_schema.columns WHERE table_name='instant_orders' AND column_name IN ('ReadyAtUtc','PickupTokenHash','PickupCodeHash','PickupCodeVersion','PickupIssuedAtUtc','PickupExpiresAtUtc','PickupFailedAttempts','PickupLockedUntilUtc'))", restored);
                verify.Parameters.AddWithValue("completed", (int)InstantOrderStatus.Completed);
                await using var reader = await verify.ExecuteReaderAsync(); Assert.True(await reader.ReadAsync()); Assert.Equal(1L, reader.GetInt64(0)); Assert.Equal(1L, reader.GetInt64(1)); Assert.Equal(8L, reader.GetInt64(2));
                await File.WriteAllTextAsync(Path.Combine(evidence, "journey-backup-restore.json"), JsonSerializer.Serialize(new { restoredCompletedOrder = true, pickupColumns = 8, migrationPresent = true, productionRecoveryProven = false }));
            }
            finally
            {
                await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {restoreName} WITH (FORCE)", root); await drop.ExecuteNonQueryAsync();
                if (File.Exists(dump)) File.Delete(dump);
            }
        }
        finally { foreach (var c in buyers.Skip(1)) c.Dispose(); }
    }
}
