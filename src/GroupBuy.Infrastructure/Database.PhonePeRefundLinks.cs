using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<PhonePeRefundLink> PhonePeRefundLinks
        => Set<PhonePeRefundLink>();

    private static void ConfigurePhonePeRefundLinks(
        ModelBuilder b)
    {
        b.Entity<PhonePeRefundLink>(e =>
        {
            e.ToTable("phonepe_refund_links", t =>
            {
                t.HasCheckConstraint(
                    "ck_phonepe_refund_amount",
                    "\"AmountMinor\" > 0");

                t.HasCheckConstraint(
                    "ck_phonepe_refund_status",
                    "\"Status\" BETWEEN 0 AND 3");

                t.HasCheckConstraint(
                    "ck_phonepe_refund_completed",
                    """
                    ("Status" = 2) =
                    ("CompletedAtUtc" IS NOT NULL)
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_refund_reference",
                    """
                    length(trim("MerchantRefundId")) > 0
                    AND
                    length(trim("IdempotencyKey")) > 0
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_refund_completed_reference",
                    """
                    "Status" <> 2
                    OR
                    (
                        "ProviderRefundId" IS NOT NULL
                        AND
                        length(trim("ProviderRefundId")) > 0
                    )
                    """);
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.MerchantRefundId)
                .HasMaxLength(63)
                .IsRequired();

            e.Property(x => x.ProviderRefundId)
                .HasMaxLength(128);

            e.Property(x => x.Reason)
                .HasMaxLength(200)
                .IsRequired();

            e.Property(x => x.IdempotencyKey)
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.Status)
                .IsConcurrencyToken();

            e.HasOne<PhonePePaymentLink>()
                .WithMany()
                .HasForeignKey(
                    x => x.PhonePePaymentLinkId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<PaymentRefund>()
                .WithMany()
                .HasForeignKey(
                    x => x.PaymentRefundId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.MerchantRefundId)
                .IsUnique();

            e.HasIndex(x => x.PaymentRefundId)
                .IsUnique();

            e.HasIndex(x => new
            {
                x.PhonePePaymentLinkId,
                x.IdempotencyKey
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.PhonePePaymentLinkId,
                x.ProviderRefundId
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.Status,
                x.CreatedAtUtc
            });
        });
    }
}