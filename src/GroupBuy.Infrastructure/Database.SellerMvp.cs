using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public bool SellerMvpMode => sellerConfiguration?.GetValue<bool>("SellerMvp:Enabled") ?? false;
    public DateTimeOffset SellerMvpNow => (sellerClock??TimeProvider.System).GetUtcNow();
    public DbSet<SellerShop> SellerShops => Set<SellerShop>();
    public DbSet<SellerMvpSettings> SellerSettings => Set<SellerMvpSettings>();
    public DbSet<SellerFeature> SellerFeatures => Set<SellerFeature>();
    public DbSet<SellerActivation> SellerActivations => Set<SellerActivation>();
    public DbSet<SellerVariantPolicy> SellerVariantPolicies => Set<SellerVariantPolicy>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<SellerCounterReceipt> CounterReceipts => Set<SellerCounterReceipt>();
    public DbSet<SellerSupportIssue> SellerIssues => Set<SellerSupportIssue>();
    private static void ConfigureSellerMvp(ModelBuilder b)
    {
        b.Entity<PhonePePaymentLink>(e=>{e.HasOne<SellerActivation>().WithMany().HasForeignKey(x=>x.SellerActivationId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>x.SellerActivationId).IsUnique();});
        b.Entity<SellerShop>(e=>{
            e.ToTable("seller_mvp_shops",t=>t.HasCheckConstraint("ck_mvp_shop","\"Version\">0 AND \"Mobility\" BETWEEN 0 AND 1 AND \"Publication\" BETWEEN 0 AND 4 AND (NOT \"IsOpen\" OR (\"OpenFromUtc\" IS NOT NULL AND \"OpenUntilUtc\">\"OpenFromUtc\"))"));
            e.HasOne<Seller>().WithMany().HasForeignKey(x=>x.SellerId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>x.SellerId).IsUnique();e.Property(x=>x.Version).IsConcurrencyToken();
            e.Property(x=>x.BusinessType).HasMaxLength(80);e.Property(x=>x.PreferredLanguage).HasMaxLength(10);e.Property(x=>x.TermsVersion).HasMaxLength(40);e.Property(x=>x.VerificationCiphertext).HasMaxLength(16000);e.Property(x=>x.ReviewedEvidenceReference).HasMaxLength(200);
        });
        b.Entity<SellerMvpSettings>(e=>{
            e.ToTable("seller_mvp_settings",t=>t.HasCheckConstraint("ck_mvp_settings","(\"DailyFeeMinor\"=0 OR \"DailyFeeMinor\" BETWEEN 100 AND 10000000) AND \"DurationMinutes\" BETWEEN 1 AND 44640 AND \"TrialMinutes\" BETWEEN 1 AND 44640 AND \"Version\">=0"));
            e.Property(x=>x.Version).IsConcurrencyToken();e.HasData(new SellerMvpSettings{Id=SellerMvpSettings.Singleton,DailyFeeMinor=10000,DurationMinutes=1440,TrialMinutes=1440,Version=0});
        });
        b.Entity<SellerFeature>(e=>{e.ToTable("seller_mvp_features");e.Property(x=>x.Key).HasMaxLength(60);e.HasIndex(x=>x.Key).IsUnique();e.Property(x=>x.Version).IsConcurrencyToken();});
        b.Entity<SellerActivation>(e=>{
            e.ToTable("seller_activations",t=>t.HasCheckConstraint("ck_seller_activation","\"Source\" BETWEEN 0 AND 2 AND \"State\" BETWEEN 0 AND 4 AND \"AmountMinor\">=0 AND \"DurationMinutes\" BETWEEN 1 AND 44640 AND (\"State\"<>1 OR (\"VerifiedAtUtc\" IS NOT NULL AND \"StartsAtUtc\" IS NOT NULL AND \"EndsAtUtc\">\"StartsAtUtc\"))"));
            e.HasOne<Seller>().WithMany().HasForeignKey(x=>x.SellerId).OnDelete(DeleteBehavior.Restrict);e.HasOne<User>().WithMany().HasForeignKey(x=>x.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x=>new{x.SellerId,x.State,x.EndsAtUtc});e.Property(x=>x.ReviewReference).HasMaxLength(200);
        });
        b.Entity<SellerVariantPolicy>(e=>{
            e.ToTable("seller_variant_policies",t=>t.HasCheckConstraint("ck_seller_variant_policy","\"Version\">0 AND \"Publication\" BETWEEN 0 AND 3 AND \"MinimumQuantity\">0 AND \"QuantityIncrement\">0 AND (\"ExpiresAtUtc\" IS NULL OR \"ManufacturedAtUtc\" IS NULL OR \"ExpiresAtUtc\">\"ManufacturedAtUtc\")"));
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x=>new{x.SellerId,Id=x.VariantId}).HasPrincipalKey(x=>new{x.SellerId,x.Id}).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>x.VariantId).IsUnique();e.Property(x=>x.Version).IsConcurrencyToken();
            e.Property(x=>x.PrivateCostCiphertext).HasMaxLength(2000);e.Property(x=>x.Grade).HasMaxLength(100);e.Property(x=>x.Quality).HasMaxLength(500);e.Property(x=>x.Storage).HasMaxLength(500);
        });
        b.Entity<InventoryMovement>(e=>{
            e.ToTable("inventory_movements",t=>t.HasCheckConstraint("ck_inventory_movement","\"AfterQuantity\"=\"BeforeQuantity\"+\"Delta\" AND \"AfterQuantity\">=0"));
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x=>new{x.SellerId,Id=x.VariantId}).HasPrincipalKey(x=>new{x.SellerId,x.Id}).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ActorUserId).OnDelete(DeleteBehavior.Restrict);e.Property(x=>x.Kind).HasMaxLength(50);e.HasIndex(x=>new{x.SellerId,x.CreatedAtUtc,x.Id});
        });
        b.Entity<SellerCounterReceipt>(e=>{
            e.ToTable("seller_counter_receipts",t=>t.HasCheckConstraint("ck_counter_receipt","\"Quantity\">0 AND \"UnitPriceMinor\">0 AND \"AmountMinor\">0 AND \"Evidence\" BETWEEN 0 AND 3 AND NOT(\"PaymentOrderId\" IS NOT NULL AND \"InstantOrderId\" IS NOT NULL)"));
            e.HasOne<Seller>().WithMany().HasForeignKey(x=>x.SellerId).OnDelete(DeleteBehavior.Restrict);e.HasOne<User>().WithMany().HasForeignKey(x=>x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<GroupBuyCampaign>().WithMany().HasForeignKey(x=>x.CampaignId).OnDelete(DeleteBehavior.Restrict);e.HasOne<PaymentOrder>().WithMany().HasForeignKey(x=>x.PaymentOrderId).OnDelete(DeleteBehavior.Restrict);e.HasOne<InstantOrder>().WithMany().HasForeignKey(x=>x.InstantOrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x=>new{x.SellerId,Id=x.VariantId}).HasPrincipalKey(x=>new{x.SellerId,x.Id}).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x=>x.PaymentOrderId).IsUnique();e.HasIndex(x=>x.InstantOrderId).IsUnique();e.HasIndex(x=>x.AccessTokenHash).IsUnique();e.Property(x=>x.AccessTokenHash).HasMaxLength(64);e.Property(x=>x.AccessTokenCiphertext).HasMaxLength(2000);e.Property(x=>x.PrivateReferenceCiphertext).HasMaxLength(2000);e.Property(x=>x.PaymentReference).HasMaxLength(100);e.Property(x=>x.PickupSnapshotJson).HasColumnType("jsonb");e.Property(x=>x.Version).IsConcurrencyToken();
        });
        b.Entity<SellerSupportIssue>(e=>{e.ToTable("seller_support_issues");e.HasOne<Seller>().WithMany().HasForeignKey(x=>x.SellerId).OnDelete(DeleteBehavior.Restrict);e.Property(x=>x.Type).HasMaxLength(50);e.Property(x=>x.State).HasMaxLength(30);e.Property(x=>x.DescriptionCiphertext).HasMaxLength(12000);e.HasIndex(x=>new{x.SellerId,x.CreatedAt});});
    }
}
