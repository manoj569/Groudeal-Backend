using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<PhonePeWebhookInbox> PhonePeWebhookEvents
        => Set<PhonePeWebhookInbox>();

    private static void ConfigurePhonePeWebhookInbox(
        ModelBuilder b)
    {
        b.Entity<PhonePeWebhookInbox>(e =>
        {
            e.ToTable("phonepe_webhook_inbox", t =>
            {
                t.HasCheckConstraint(
                    "ck_phonepe_webhook_status",
                    "\"ProcessingStatus\" BETWEEN 0 AND 3");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_attempts",
                    "\"AttemptCount\" >= 0");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_reference",
                    "\"MerchantOrderId\" IS NOT NULL OR " +
                    "\"MerchantRefundId\" IS NOT NULL");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_lease",
                    "(\"ProcessingStatus\" = 1) = " +
                    "(\"LeaseToken\" IS NOT NULL AND " +
                    "\"LockedUntilUtc\" IS NOT NULL) AND " +
                    "(\"LeaseToken\" IS NULL) = " +
                    "(\"LockedUntilUtc\" IS NULL)");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_processed",
                    "(\"ProcessingStatus\" = 2) = " +
                    "(\"ProcessedAtUtc\" IS NOT NULL)");
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.EventType)
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.DeduplicationKey)
                .HasMaxLength(64)
                .IsRequired();

            e.Property(x => x.MerchantOrderId)
                .HasMaxLength(63);

            e.Property(x => x.MerchantRefundId)
                .HasMaxLength(63);

            e.Property(x => x.ProviderReferenceId)
                .HasMaxLength(128);

            e.Property(x => x.LastError)
                .HasMaxLength(200);

            e.Property(x => x.LeaseToken)
                .IsConcurrencyToken();

            e.HasIndex(x => x.DeduplicationKey)
                .IsUnique();

            e.HasIndex(x => new
            {
                x.ProcessingStatus,
                x.NextRetryAtUtc,
                x.ReceivedAtUtc
            });

            e.HasIndex(x => new
            {
                x.ProcessingStatus,
                x.LockedUntilUtc
            });

            e.HasIndex(x => x.MerchantOrderId);

            e.HasIndex(x => x.MerchantRefundId);
        });
    }
}