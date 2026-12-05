using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<SupportResponse> SupportResponses => Set<SupportResponse>();
    private static void ConfigureAdminMvp(ModelBuilder b)
    {
        b.Entity<Category>().Property(c => c.AdminVisibilityVersion).IsConcurrencyToken();
        b.Entity<SellerMvpSettings>().Property(s => s.MaximumPurchaseQuantity).HasDefaultValue(1000000m);
        b.Entity<SellerMvpSettings>().Property(s => s.MaximumGroupMinutes).HasDefaultValue(44640);
        b.Entity<SellerMvpSettings>().Property(s => s.MaximumFulfillmentHours).HasDefaultValue(168);
        b.Entity<SellerMvpSettings>().ToTable(t => t.HasCheckConstraint("ck_admin_mvp_limits", "\"MaximumPurchaseQuantity\">0 AND \"MaximumPurchaseQuantity\"<=1000000 AND \"MaximumGroupMinutes\" BETWEEN 1 AND 44640 AND \"MaximumFulfillmentHours\" BETWEEN 1 AND 168"));
        b.Entity<Product>(e => {
            e.Property(p => p.AdminModerationVersion).IsConcurrencyToken();
            e.Property(p => p.AdminModerationReason).HasMaxLength(300);
            e.HasOne<User>().WithMany().HasForeignKey(p => p.AdminModeratedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("ck_admin_product_moderation", "\"AdminModerationVersion\">=0"));
        });
        b.Entity<SupportResponse>(e => {
            e.ToTable("support_responses", t => t.HasCheckConstraint("ck_support_response_target", "(\"CustomerTicketId\" IS NOT NULL)::int + (\"SellerIssueId\" IS NOT NULL)::int = 1"));
            e.HasOne<SupportTicket>().WithMany().HasForeignKey(r => r.CustomerTicketId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SellerSupportIssue>().WithMany().HasForeignKey(r => r.SellerIssueId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(r => r.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(r => r.BodyCiphertext).HasColumnType("text");
            e.HasIndex(r => new { r.CustomerTicketId, r.CreatedAtUtc });
            e.HasIndex(r => new { r.SellerIssueId, r.CreatedAtUtc });
        });
    }
}
