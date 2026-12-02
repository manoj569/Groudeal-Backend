using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<InstantOrder> InstantOrders => Set<InstantOrder>();

    private static void ConfigureInstantOrders(ModelBuilder b)
    {
        b.Entity<InstantOrder>(e =>
        {
            e.ToTable("instant_orders", t =>
            {
                t.HasCheckConstraint(
                    "ck_instant_order_quantity",
                    "\"Quantity\" > 0");

                t.HasCheckConstraint(
                    "ck_instant_order_amount",
                    "\"UnitPriceSnapshot\" > 0 AND \"TotalAmount\" > 0");

                t.HasCheckConstraint(
                    "ck_instant_order_status",
                    "\"Status\" BETWEEN 0 AND 7");
            });

            e.HasKey(x => x.Id);
            e.Property(x => x.PickupTokenHash).HasMaxLength(64);
            e.Property(x => x.PickupCodeHash).HasMaxLength(64);

            e.Property(x => x.Currency)
                .HasMaxLength(3)
                .IsRequired();

            e.Property(x => x.IdempotencyKey)
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.Quantity)
                .HasPrecision(18, 3);

            e.Property(x => x.UnitPriceSnapshot)
                .HasPrecision(18, 2);

            e.Property(x => x.TotalAmount)
                .HasPrecision(18, 2);

            e.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<Seller>()
                .WithMany()
                .HasForeignKey(x => x.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<ProductVariant>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.SellerId,
                    Id = x.ProductVariantId
                })
                .HasPrincipalKey(x => new
                {
                    x.SellerId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<SellerLocation>()
                .WithMany()
                .HasForeignKey(x => new { x.SellerId, x.SellerLocationId }).HasPrincipalKey(x => new { x.SellerId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new
            {
                x.CustomerId,
                x.IdempotencyKey
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.ProductVariantId,
                x.Status,
                x.ExpiresAtUtc
            });

            e.HasIndex(x => new
            {
                x.CustomerId,
                x.CreatedAt
            });

            e.HasIndex(x => new
            {
                x.SellerId,
                x.Status,
                x.CreatedAt
            });
        });
    }
}
