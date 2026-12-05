using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<PhonePePaymentLink> PhonePePaymentLinks
        => Set<PhonePePaymentLink>();

    private static void ConfigurePhonePePaymentLinks(
        ModelBuilder b)
    {
        b.Entity<PhonePePaymentLink>(e =>
        {
            e.ToTable("phonepe_payment_links", t =>
            {
                t.HasCheckConstraint(
                    "ck_phonepe_link_order_type",
                    """
                    (
                        ("PaymentOrderId" IS NOT NULL AND
                         "InstantOrderId" IS NULL AND "SellerActivationId" IS NULL)
                        OR
                        ("PaymentOrderId" IS NULL AND
                         "InstantOrderId" IS NOT NULL AND "SellerActivationId" IS NULL)
                        OR ("PaymentOrderId" IS NULL AND "InstantOrderId" IS NULL AND "SellerActivationId" IS NOT NULL)
                    )
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_amount",
                    "\"ExpectedAmountMinor\" >= 100");

                t.HasCheckConstraint(
                    "ck_phonepe_link_currency",
                    "\"Currency\" = 'INR'");

                t.HasCheckConstraint(
                    "ck_phonepe_link_environment",
                    "\"Environment\" IN ('UAT', 'PRODUCTION')");

                t.HasCheckConstraint(
                    "ck_phonepe_link_references",
                    """
                    length(trim("MerchantAccountId")) > 0
                    AND
                    length(trim("MerchantOrderId")) > 0
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_provider_creation",
                    """
                    ("ProviderOrderId" IS NULL) =
                    ("ProviderOrderCreatedAtUtc" IS NULL)
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_checkout_state",
                    """
                    "CheckoutState" BETWEEN 0 AND 4
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_initiation_started",
                    """
                    "CheckoutState" NOT IN (1, 2, 3)
                    OR
                    "InitiationStartedAtUtc" IS NOT NULL
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_checkout_ready",
                    """
                    "CheckoutState" <> 2
                    OR
                    (
                        "ProviderOrderId" IS NOT NULL
                        AND
                        "CheckoutUrl" IS NOT NULL
                        AND
                        length(trim("CheckoutUrl")) > 0
                        AND
                        "CheckoutExpiresAtUtc" IS NOT NULL
                        AND
                        "InitiationCompletedAtUtc" IS NOT NULL
                    )
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_checkout_url_expiry",
                    """
                    ("CheckoutUrl" IS NULL) =
                    ("CheckoutExpiresAtUtc" IS NULL)
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_initiation_chronology",
                    """
                    "InitiationCompletedAtUtc" IS NULL
                    OR
                    (
                        "InitiationStartedAtUtc" IS NOT NULL
                        AND
                        "InitiationCompletedAtUtc" >=
                            "InitiationStartedAtUtc"
                    )
                    """);
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.Environment)
                .HasMaxLength(16)
                .IsRequired();

            e.Property(x => x.MerchantAccountId)
                .HasMaxLength(128)
                .IsRequired();

            e.Property(x => x.MerchantOrderId)
                .HasMaxLength(63)
                .IsRequired();

            e.Property(x => x.ProviderOrderId)
                .HasMaxLength(128);

            e.Property(x => x.Currency)
                .HasMaxLength(3)
                .IsRequired();

            e.Property(x => x.CheckoutState)
                .HasConversion<int>()
                .HasDefaultValue(
                    PhonePeCheckoutState.NotStarted)
                .IsConcurrencyToken()
                .IsRequired();

            e.Property(x => x.CheckoutUrl)
                .HasMaxLength(4096);

            e.Property(x => x.CheckoutExpiresAtUtc);

            e.Property(x => x.InitiationStartedAtUtc);

            e.Property(x => x.InitiationCompletedAtUtc);

            e.HasOne<PaymentOrder>()
                .WithMany()
                .HasForeignKey(x => x.PaymentOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<InstantOrder>()
                .WithMany()
                .HasForeignKey(x => x.InstantOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new
            {
                x.Environment,
                x.MerchantAccountId,
                x.MerchantOrderId
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.Environment,
                x.MerchantAccountId,
                x.ProviderOrderId
            }).IsUnique();

            e.HasIndex(x => x.PaymentOrderId)
                .IsUnique();

            e.HasIndex(x => x.InstantOrderId)
                .IsUnique();

            e.HasIndex(x => new
            {
                x.CheckoutState,
                x.InitiationStartedAtUtc
            });

            e.HasIndex(x => new
            {
                x.CheckoutState,
                x.CheckoutExpiresAtUtc
            });
        });
    }
}
