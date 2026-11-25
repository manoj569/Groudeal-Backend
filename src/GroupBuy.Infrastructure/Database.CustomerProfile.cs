using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();

    private static void ConfigureCustomerProfile(ModelBuilder b)
    {
        b.Entity<CustomerAddress>(e =>
        {
            e.ToTable("customer_addresses");

            e.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.Property(x => x.CustomLabel)
                .HasMaxLength(40);

            e.Property(x => x.AddressCiphertext)
                .HasColumnType("text");

            e.HasIndex(x => new { x.CustomerId, x.CreatedAt, x.Id });

            e.HasIndex(x => new { x.CustomerId, x.IsDefault });

            e.HasIndex(x => x.CustomerId)
                .HasFilter("\"IsDefault\" = TRUE")
                .IsUnique();
        });

        b.Entity<SupportTicket>(e =>
        {
            e.ToTable("support_tickets");

            e.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.Property(x => x.Category)
                .HasMaxLength(50);

            e.Property(x => x.Subject)
                .HasMaxLength(120);

            e.Property(x => x.Message)
                .HasMaxLength(2000);

            e.HasIndex(x => new { x.CustomerId, x.CreatedAt, x.Id });

            e.HasIndex(x => new { x.Status, x.CreatedAt, x.Id });
        });
    }
}