using System.Text.Json;
using System.Text.RegularExpressions;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public void ApiFactory_restores_scoped_environment_when_host_startup_fails()
    {
        var key = "GROUPBUY_SYNTHETIC_STARTUP_" + Guid.NewGuid().ToString("N");
        using var factory = new ApiFactory(fixture.Connection, "Production");
        Assert.Throws<InvalidOperationException>(() => factory.CreateClientWithEnvironmentVariables(
            new Dictionary<string, string?> { [key] = "synthetic-fixture-only" }));
        Assert.Null(Environment.GetEnvironmentVariable(key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PhonePe_scenario_databases_isolate_pending_inboxes(bool reverse)
    {
        await using var first = await fixture.CreateScenarioAsync();
        await using var second = await fixture.CreateScenarioAsync();
        await using var firstDb = new MarketplaceDb(new DbContextOptionsBuilder<MarketplaceDb>().UseNpgsql(first.Connection).Options);
        await using var secondDb = new MarketplaceDb(new DbContextOptionsBuilder<MarketplaceDb>().UseNpgsql(second.Connection).Options);
        var pendingDb = reverse ? secondDb : firstDb;
        var currentDb = reverse ? firstDb : secondDb;
        var webhook = new PhonePeWebhookPayload
        {
            Event = PhonePeWebhookEvents.OrderCompleted,
            Payload = new PhonePeWebhookEventData
            {
                MerchantOrderId = $"GD-TEST-{Guid.NewGuid():N}",
                OrderId = $"TEST-{Guid.NewGuid():N}",
                Amount = 10000,
                State = "COMPLETED"
            }
        };

        // Leave an older eligible event unprocessed, using the identical merchant
        // reference in both databases to exercise queue and deduplication isolation.
        var pending = await new PhonePeWebhookInboxService(pendingDb, TimeProvider.System).EnqueueAsync(webhook);
        var current = await new PhonePeWebhookInboxService(currentDb, TimeProvider.System).EnqueueAsync(webhook);
        Assert.False(pending.IsDuplicate);
        Assert.False(current.IsDuplicate);
        Assert.NotEqual(pending.InboxId, current.InboxId);
        var duplicate = await new PhonePeWebhookInboxService(currentDb, TimeProvider.System).EnqueueAsync(webhook);
        Assert.True(duplicate.IsDuplicate);
        Assert.Equal(current.InboxId, duplicate.InboxId);

        var lease = await new PhonePeWebhookLeaseService(currentDb, TimeProvider.System).AcquireAsync();
        Assert.NotNull(lease);
        Assert.Equal(current.InboxId, lease.InboxId);
        Assert.Equal(PhonePeWebhookProcessingStatus.Pending, (await pendingDb.PhonePeWebhookEvents.SingleAsync()).ProcessingStatus);
    }

    [Fact]
    public async Task OpenApi_includes_storefront_and_catalog_media_without_duplicate_parameters()
    {
        using var factory = new ApiFactory(fixture.Connection, disableWorker: true);
        var capture = new OpenApiFailureCapture();
        using var diagnosticFactory = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
            s.Insert(0, ServiceDescriptor.Singleton<IExceptionHandler>(capture))));
        using var client = diagnosticFactory.CreateClient();
        var response = await client.GetAsync("/openapi/v1.json");
        Assert.True(response.IsSuccessStatusCode, capture.Diagnostic);
        var document = await Read<JsonElement>(response);
        var paths = document.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/media/{id}", out _));
        Assert.True(paths.TryGetProperty("/api/v1/seller/profile/logo", out _));
        Assert.True(paths.TryGetProperty("/api/v1/seller/profile/banner", out _));
        var parameters = paths.GetProperty("/api/v1/storefronts/{sellerId}").GetProperty("get")
            .GetProperty("parameters").EnumerateArray().ToArray();
        Assert.Single(parameters, p => p.GetProperty("in").GetString() == "path" && p.GetProperty("name").GetString() == "sellerId");
        var identities = parameters.Select(p => p.GetProperty("in").GetString() + ":" + p.GetProperty("name").GetString()).ToArray();
        Assert.Equal(identities.Length, identities.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    private sealed class OpenApiFailureCapture : IExceptionHandler
    {
        public string Diagnostic { get; private set; } = "OpenAPI request failed.";
        public ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
        {
            // This endpoint generates static schema metadata. Bound diagnostic text
            // and redact quoted values; normal production error handling still runs.
            if (context.Request.Path == "/openapi/v1.json")
            {
                var message = Regex.Replace(exception.Message, "['\"].*?['\"]", "<redacted>");
                Diagnostic = exception.GetType().Name + ": " + message[..Math.Min(400, message.Length)];
            }
            return ValueTask.FromResult(false);
        }
    }
}
