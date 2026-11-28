using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<CatalogImage> CatalogImages => Set<CatalogImage>();
    private static void ConfigureCatalogImages(ModelBuilder b)
    {
        b.Entity<CatalogImage>(e => {
            e.ToTable("catalog_images", t => {
                t.HasCheckConstraint("ck_image_owner", "(\"Kind\" = 'product' AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NOT NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" IN ('logo','banner') AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" = 'category' AND \"CategoryId\" IS NOT NULL AND \"SellerId\" IS NULL AND \"ProductId\" IS NULL)");
                t.HasCheckConstraint("ck_image_bounds", "\"SortOrder\" BETWEEN 0 AND 9 AND \"Width\" BETWEEN 1 AND 4096 AND \"Height\" BETWEEN 1 AND 4096 AND \"ByteLength\" BETWEEN 1 AND 2097152");
            });
            e.Property(x => x.Kind).HasMaxLength(16); e.Property(x => x.StorageKey).HasMaxLength(40);
            e.Property(x => x.AltText).HasMaxLength(200); e.HasIndex(x => x.StorageKey).IsUnique();
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Product>().WithMany().HasForeignKey(x => new { x.SellerId, x.ProductId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ProductId, x.SortOrder }).IsUnique().HasFilter("\"IsActive\" AND \"Kind\" = 'product'");
            e.HasIndex(x => new { x.SellerId, x.Kind }).IsUnique().HasFilter("\"IsActive\" AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL");
            e.HasIndex(x => x.CategoryId).IsUnique().HasFilter("\"IsActive\" AND \"Kind\" = 'category'");
        });
    }
}
