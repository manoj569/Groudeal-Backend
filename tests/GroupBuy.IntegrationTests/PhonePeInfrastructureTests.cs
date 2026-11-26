using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GroupBuy.IntegrationTests;

public sealed class PhonePeInfrastructureTests(
    DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    private MarketplaceDb CreateDb()
    {
        return new MarketplaceDb(
            new DbContextOptionsBuilder<MarketplaceDb>()
                .UseNpgsql(fixture.Connection)
                .Options);
    }

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan duration)
        {
            now = now.Add(duration);
        }
    }

    private static PhonePeWebhookPayload NewWebhook()
    {
        return new PhonePeWebhookPayload
        {
            Event = PhonePeWebhookEvents.OrderCompleted,
            Payload = new PhonePeWebhookEventData
            {
                MerchantOrderId = $"GD-TEST-{Guid.NewGuid():N}",
                OrderId = $"TEST-{Guid.NewGuid():N}",
                State = "COMPLETED",
                Amount = 10000
            }
        };
    }

    private static PhonePeWebhookVerificationResult Verification(
        PhonePeWebhookLease lease)
    {
        return new PhonePeWebhookVerificationResult(
            lease.InboxId,
            lease.LeaseToken,
            false,
            lease.MerchantOrderId!,
            lease.ProviderReferenceId!,
            10000,
            PhonePeVerificationState.Completed,
            "COMPLETED");
    }

    private static PhonePeReconciliationTransaction Transaction(
        MarketplaceDb db,
        TimeProvider clock)
    {
        return new PhonePeReconciliationTransaction(
            db,
            clock,
            Options.Create(new PhonePeOptions
            {
                Enabled = true,
                Environment = "UAT"
            }));
    }

    private async Task ResetInbox()
    {
        await using var db = CreateDb();

        await db.PhonePeWebhookEvents.ExecuteDeleteAsync();
    }

    [Fact]
    public async Task PhonePe_duplicate_webhook_is_stored_once()
    {
        await ResetInbox();

        await using var db = CreateDb();

        var service = new PhonePeWebhookInboxService(
            db,
            TimeProvider.System);

        var webhook = NewWebhook();

        var first = await service.EnqueueAsync(webhook);

        var second = await service.EnqueueAsync(webhook);

        Assert.False(first.IsDuplicate);
        Assert.True(second.IsDuplicate);
        Assert.Equal(first.InboxId, second.InboxId);

        Assert.Equal(
            1,
            await db.PhonePeWebhookEvents.CountAsync());
    }

    [Fact]
    public async Task PhonePe_concurrent_webhooks_are_deduplicated()
    {
        await ResetInbox();

        var webhook = NewWebhook();

        var results = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(async _ =>
            {
                await using var db = CreateDb();

                var service = new PhonePeWebhookInboxService(
                    db,
                    TimeProvider.System);

                return await service.EnqueueAsync(webhook);
            }));

        Assert.Single(results, x => !x.IsDuplicate);

        Assert.Single(
            results.Select(x => x.InboxId).Distinct());

        await using var verify = CreateDb();

        Assert.Equal(
            1,
            await verify.PhonePeWebhookEvents.CountAsync());
    }

    [Fact]
    public async Task PhonePe_invalid_reference_is_rejected()
    {
        await ResetInbox();

        await using var db = CreateDb();

        var service = new PhonePeWebhookInboxService(
            db,
            TimeProvider.System);

        var webhook = new PhonePeWebhookPayload
        {
            Event = PhonePeWebhookEvents.OrderCompleted,
            Payload = new PhonePeWebhookEventData
            {
                MerchantOrderId = "invalid reference!"
            }
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.EnqueueAsync(webhook));

        Assert.Empty(
            await db.PhonePeWebhookEvents.ToListAsync());
    }

    [Fact]
    public async Task PhonePe_only_one_worker_acquires_active_lease()
    {
        await ResetInbox();

        await using (var db = CreateDb())
        {
            await new PhonePeWebhookInboxService(
                db,
                TimeProvider.System)
                .EnqueueAsync(NewWebhook());
        }

        var results = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(async _ =>
            {
                await using var db = CreateDb();

                return await new PhonePeWebhookLeaseService(
                    db,
                    TimeProvider.System)
                    .AcquireAsync();
            }));

        Assert.Single(results, x => x is not null);

        await using var verify = CreateDb();

        var row = await verify.PhonePeWebhookEvents.SingleAsync();

        Assert.Equal(
            PhonePeWebhookProcessingStatus.Processing,
            row.ProcessingStatus);

        Assert.Equal(1, row.AttemptCount);
        Assert.NotNull(row.LeaseToken);
    }

    [Fact]
    public async Task PhonePe_expired_lease_can_be_recovered()
    {
        await ResetInbox();

        var clock = new TestClock();

        await using var db = CreateDb();

        await new PhonePeWebhookInboxService(db, clock)
            .EnqueueAsync(NewWebhook());

        var service = new PhonePeWebhookLeaseService(db, clock);

        var first = await service.AcquireAsync();

        Assert.NotNull(first);

        clock.Advance(TimeSpan.FromMinutes(3));

        var second = await service.AcquireAsync();

        Assert.NotNull(second);

        Assert.Equal(first.InboxId, second.InboxId);

        Assert.NotEqual(first.LeaseToken, second.LeaseToken);

        Assert.Equal(2, second.AttemptCount);

        Assert.False(await service.RetryAsync(
            first.InboxId,
            first.LeaseToken));
    }

    [Fact]
    public async Task PhonePe_retry_respects_backoff()
    {
        await ResetInbox();

        var clock = new TestClock();

        await using var db = CreateDb();

        await new PhonePeWebhookInboxService(db, clock)
            .EnqueueAsync(NewWebhook());

        var service = new PhonePeWebhookLeaseService(db, clock);

        var first = await service.AcquireAsync();

        Assert.NotNull(first);

        Assert.True(await service.RetryAsync(
            first.InboxId,
            first.LeaseToken));

        Assert.Null(await service.AcquireAsync());

        clock.Advance(TimeSpan.FromSeconds(16));

        var second = await service.AcquireAsync();

        Assert.NotNull(second);

        Assert.Equal(2, second.AttemptCount);
    }

    [Fact]
    public async Task PhonePe_stale_lease_cannot_apply_changes()
    {
        await ResetInbox();

        var clock = new TestClock();

        await using var db = CreateDb();

        await new PhonePeWebhookInboxService(db, clock)
            .EnqueueAsync(NewWebhook());

        var leases = new PhonePeWebhookLeaseService(db, clock);

        var first = await leases.AcquireAsync();

        Assert.NotNull(first);

        clock.Advance(TimeSpan.FromMinutes(3));

        var second = await leases.AcquireAsync();

        Assert.NotNull(second);

        var called = false;

        var result = await Transaction(db, clock).ExecuteAsync(
            Verification(first),
            _ =>
            {
                called = true;
                return Task.CompletedTask;
            });

        Assert.False(result);
        Assert.False(called);
    }

    [Fact]
    public async Task PhonePe_transaction_rolls_back_callback_failure()
    {
        await ResetInbox();

        var clock = new TestClock();

        await using var db = CreateDb();

        var inbox = new PhonePeWebhookInboxService(db, clock);

        await inbox.EnqueueAsync(NewWebhook());

        var lease = await new PhonePeWebhookLeaseService(db, clock)
            .AcquireAsync();

        Assert.NotNull(lease);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Transaction(db, clock).ExecuteAsync(
                Verification(lease),
                async ct =>
                {
                    await inbox.EnqueueAsync(NewWebhook(), ct);

                    throw new InvalidOperationException(
                        "Synthetic transaction failure.");
                }));

        await using var verify = CreateDb();

        Assert.Equal(
            1,
            await verify.PhonePeWebhookEvents.CountAsync());

        var row = await verify.PhonePeWebhookEvents.SingleAsync();

        Assert.Equal(
            PhonePeWebhookProcessingStatus.Processing,
            row.ProcessingStatus);

        Assert.Null(row.ProcessedAtUtc);
    }

    [Fact]
    public async Task PhonePe_transaction_commits_only_once()
    {
        await ResetInbox();

        var clock = new TestClock();

        await using var db = CreateDb();

        var inbox = new PhonePeWebhookInboxService(db, clock);

        await inbox.EnqueueAsync(NewWebhook());

        var lease = await new PhonePeWebhookLeaseService(db, clock)
            .AcquireAsync();

        Assert.NotNull(lease);

        var verification = Verification(lease);

        var transaction = Transaction(db, clock);

        var calls = 0;

        async Task Apply(CancellationToken ct)
        {
            calls++;

            await inbox.EnqueueAsync(NewWebhook(), ct);
        }

        Assert.True(await transaction.ExecuteAsync(
            verification,
            Apply));

        Assert.False(await transaction.ExecuteAsync(
            verification,
            Apply));

        Assert.Equal(1, calls);

        await using var verify = CreateDb();

        Assert.Equal(
            2,
            await verify.PhonePeWebhookEvents.CountAsync());

        var row = await verify.PhonePeWebhookEvents
            .SingleAsync(x => x.Id == lease.InboxId);

        Assert.Equal(
            PhonePeWebhookProcessingStatus.Completed,
            row.ProcessingStatus);

        Assert.NotNull(row.ProcessedAtUtc);
        Assert.Null(row.LeaseToken);
        Assert.Null(row.LockedUntilUtc);
    }

    [Fact]
    public async Task PhonePe_expiry_during_transaction_rolls_back()
    {
        await ResetInbox();

        var clock = new TestClock();

        await using var db = CreateDb();

        var inbox = new PhonePeWebhookInboxService(db, clock);

        await inbox.EnqueueAsync(NewWebhook());

        var lease = await new PhonePeWebhookLeaseService(db, clock)
            .AcquireAsync();

        Assert.NotNull(lease);

        var result = await Transaction(db, clock).ExecuteAsync(
            Verification(lease),
            async ct =>
            {
                await inbox.EnqueueAsync(NewWebhook(), ct);

                clock.Advance(TimeSpan.FromMinutes(3));
            });

        Assert.False(result);

        await using var verify = CreateDb();

        Assert.Equal(
            1,
            await verify.PhonePeWebhookEvents.CountAsync());

        var row = await verify.PhonePeWebhookEvents.SingleAsync();

        Assert.Null(row.ProcessedAtUtc);

        Assert.Equal(
            PhonePeWebhookProcessingStatus.Processing,
            row.ProcessingStatus);
    }
}