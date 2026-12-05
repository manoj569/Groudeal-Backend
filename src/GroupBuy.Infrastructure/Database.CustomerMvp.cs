using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<CustomerMvpPreference> CustomerPreferences => Set<CustomerMvpPreference>();
    private static void ConfigureCustomerMvp(ModelBuilder b)
    {
        b.Entity<CustomerMvpPreference>(e =>
        {
            e.ToTable("customer_mvp_preferences", t => t.HasCheckConstraint("ck_customer_mvp_preference", "\"Version\">0 AND length(\"PreferredLanguage\") BETWEEN 2 AND 12"));
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CustomerId).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
            e.Property(x => x.PreferredLanguage).HasMaxLength(12);
            e.Property(x => x.LocationCiphertext).HasColumnType("text");
        });
        b.Entity<GroupBuyCampaign>(e =>
        {
            e.HasOne<GroupBuyCampaign>().WithMany().HasForeignKey(x => x.SellerMvpOfferId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CustomerCreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CustomerCreatedByUserId, x.SellerMvpOfferId, x.Status });
            e.ToTable(t => t.HasCheckConstraint("ck_customer_group_origin", "(\"SellerMvpOfferId\" IS NULL AND \"CustomerCreatedByUserId\" IS NULL) OR (\"SellerMvpOfferId\" IS NOT NULL AND \"CustomerCreatedByUserId\" IS NOT NULL AND \"SellerMvpFixedPrice\" AND \"SellerMvpOfferId\"<>\"Id\")"));
        });
        b.Entity<SupportTicket>(e =>
        {
            e.Property(x => x.OrderSource).HasMaxLength(24);
            e.ToTable(t => t.HasCheckConstraint("ck_customer_support_order", "(\"OrderId\" IS NULL AND \"OrderSource\" IS NULL) OR (\"OrderId\" IS NOT NULL AND \"OrderSource\" IS NOT NULL AND \"OrderSource\" IN ('GroupBuy','InstantBuy','Demand','LegacyReservation'))"));
        });
    }
}
