using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class MarketplaceDb
{
    public DbSet<CommercialProductDefinition> CommercialProducts => Set<CommercialProductDefinition>();
    public DbSet<CommercialDemand> CommercialDemands => Set<CommercialDemand>();
    public DbSet<CommercialDemandRevision> CommercialDemandRevisions => Set<CommercialDemandRevision>();
    public DbSet<CommercialPricingRule> CommercialPricingRules => Set<CommercialPricingRule>();
    public DbSet<CommercialPricingRevision> CommercialPricingRevisions => Set<CommercialPricingRevision>();
    public DbSet<CommercialAvailabilityWindow> CommercialWindows => Set<CommercialAvailabilityWindow>();
    public DbSet<CommercialQuotation> CommercialQuotes => Set<CommercialQuotation>();
    public DbSet<CommercialQuotationRevision> CommercialQuoteRevisions => Set<CommercialQuotationRevision>();
    public DbSet<CommercialSelection> CommercialSelections => Set<CommercialSelection>();
    public DbSet<CommercialCommandReceipt> CommercialReceipts => Set<CommercialCommandReceipt>();

    private static void ConfigureCommercial(ModelBuilder b)
    {
        b.Entity<CommercialProductDefinition>(e => {
            e.ToTable("commercial_products", t => t.HasCheckConstraint("ck_commercial_product", "\"UnitQuantity\" > 0 AND \"Unit\" BETWEEN 0 AND 7 AND \"Version\" >= 0"));
            e.Property(x => x.SpecificationJson).HasColumnType("jsonb"); e.Property(x => x.SpecificationDigest).HasMaxLength(64);
            e.Property(x => x.Title).HasMaxLength(100); e.Property(x => x.Brand).HasMaxLength(100);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Version).IsConcurrencyToken(); e.HasIndex(x => new { x.CategoryId, x.IsActive, x.Title });
        });
        b.Entity<CommercialDemand>(e => {
            e.ToTable("commercial_demands", t => t.HasCheckConstraint("ck_commercial_demand", "\"State\" BETWEEN 0 AND 4 AND \"Version\" >= 1 AND \"RevisionNumber\" >= 1 AND \"MatchingState\" BETWEEN 0 AND 4"));
            e.Property(x => x.OutcomeJson).HasColumnType("jsonb"); e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DiscoveryDemand>().WithMany().HasForeignKey(x => x.CommunityDemandId).OnDelete(DeleteBehavior.Restrict);
            e.HasAlternateKey(x => new { x.Id, x.CustomerId });
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt }); e.HasIndex(x => new { x.State, x.ExpiresAtUtc });
        });
        b.Entity<CommercialDemandRevision>(e => {
            e.ToTable("commercial_demand_revisions", t => t.HasCheckConstraint("ck_commercial_demand_revision", "\"Quantity\" > 0 AND \"Quantity\" <= 1000000 AND \"UnitQuantity\" > 0 AND \"Unit\" BETWEEN 0 AND 7 AND (\"Unit\" NOT IN (2,3,6,7) OR \"Quantity\" = trunc(\"Quantity\")) AND (\"RadiusKm\" IS NULL OR \"RadiusKm\" IN (1,2,5,10)) AND (\"FulfillmentPreference\" IS NULL OR \"FulfillmentPreference\" IN (0,1))"));
            e.HasOne<CommercialDemand>().WithMany().HasForeignKey(x => x.DemandId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialProductDefinition>().WithMany().HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.SpecificationJson).HasColumnType("jsonb"); e.Property(x => x.PrivateCiphertext).HasMaxLength(12000);
            e.Property(x => x.Description).HasMaxLength(500); e.Property(x => x.ServiceArea).HasMaxLength(80); e.Property(x => x.BrandPreference).HasMaxLength(100);
            e.HasIndex(x => new { x.DemandId, x.Number }).IsUnique(); e.HasAlternateKey(x => new { x.Id, x.DemandId });
        });
        b.Entity<CommercialPricingRule>(e => {
            e.ToTable("commercial_pricing_rules", t => t.HasCheckConstraint("ck_commercial_pricing_rule", "\"Version\" >= 1 AND \"RevisionNumber\" >= 1"));
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SellerLocation>().WithMany().HasForeignKey(x => new { x.SellerId, Id = x.LocationId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x => new { x.SellerId, Id = x.VariantId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialProductDefinition>().WithMany().HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SellerId, x.LocationId, x.VariantId, x.DefinitionId }).IsUnique();
        });
        b.Entity<CommercialPricingRevision>(e => {
            e.ToTable("commercial_pricing_revisions", t => t.HasCheckConstraint("ck_commercial_pricing_revision", "\"Number\" >= 1 AND \"PricesIncludeApplicableTaxes\" AND \"QuoteTtlMinutes\" BETWEEN 10 AND 60 AND (\"EffectiveUntilUtc\" IS NULL OR \"EffectiveUntilUtc\" > \"EffectiveFromUtc\")"));
            e.Property(x => x.SlabsJson).HasColumnType("jsonb");
            e.HasOne<CommercialPricingRule>().WithMany().HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.AuthorizedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.RuleId, x.Number }).IsUnique();
        });
        b.Entity<CommercialAvailabilityWindow>(e => {
            e.ToTable("commercial_availability_windows", t => t.HasCheckConstraint("ck_commercial_window", "\"CapacityQuantity\" >= 0 AND \"CapacityQuantity\" <= 1000000 AND \"PreparationMinutes\" BETWEEN 0 AND 1440 AND \"AcceptUntilUtc\" > \"AcceptFromUtc\" AND \"FulfillUntilUtc\" > \"FulfillFromUtc\" AND \"ValidUntilUtc\" >= \"AcceptUntilUtc\" AND \"Version\" >= 1"));
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SellerLocation>().WithMany().HasForeignKey(x => new { x.SellerId, Id = x.LocationId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x => new { x.SellerId, Id = x.VariantId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SellerId, x.VariantId, x.LocationId, x.FulfillFromUtc });
        });
        b.Entity<CommercialQuotation>(e => {
            e.ToTable("commercial_quotations", t => t.HasCheckConstraint("ck_commercial_quote", "\"State\" BETWEEN 0 AND 4 AND \"Version\" >= 1 AND \"RevisionNumber\" >= 1"));
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne<CommercialDemandRevision>().WithMany().HasForeignKey(x => x.DemandRevisionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SellerLocation>().WithMany().HasForeignKey(x => new { x.SellerId, Id = x.LocationId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x => new { x.SellerId, Id = x.VariantId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DemandRevisionId, x.SellerId, x.LocationId, x.VariantId }).IsUnique(); e.HasIndex(x => new { x.SellerId, x.CreatedAt });
        });
        b.Entity<CommercialQuotationRevision>(e => {
            e.ToTable("commercial_quotation_revisions", t => t.HasCheckConstraint("ck_commercial_quote_revision", "\"Quantity\" > 0 AND \"UnitPriceGrossMinor\" > 0 AND \"TotalMinor\" BETWEEN 100 AND 9007199254740991 AND \"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"Source\" IN (0,1) AND (\"Source\" <> 0 OR \"PricingRevisionId\" IS NOT NULL)"));
            e.Property(x => x.TermsJson).HasColumnType("jsonb"); e.Property(x => x.TermsDigest).HasMaxLength(64);
            e.HasOne<CommercialQuotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialDemandRevision>().WithMany().HasForeignKey(x => x.DemandRevisionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialPricingRevision>().WithMany().HasForeignKey(x => x.PricingRevisionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialAvailabilityWindow>().WithMany().HasForeignKey(x => x.AvailabilityWindowId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.AuthorizedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.QuotationId, x.Number }).IsUnique(); e.HasIndex(x => x.ExpiresAtUtc);
        });
        b.Entity<CommercialSelection>(e => {
            e.ToTable("commercial_selections");
            e.HasOne<CommercialDemand>().WithMany().HasForeignKey(x => new { Id = x.DemandId, x.CustomerId }).HasPrincipalKey(x => new { x.Id, x.CustomerId }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialDemandRevision>().WithMany().HasForeignKey(x => new { Id = x.DemandRevisionId, x.DemandId }).HasPrincipalKey(x => new { x.Id, x.DemandId }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialQuotationRevision>().WithMany().HasForeignKey(x => x.QuotationRevisionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<InstantOrder>().WithMany().HasForeignKey(x => new { Id = x.InstantOrderId, x.CustomerId, x.SellerId }).HasPrincipalKey(x => new { x.Id, x.CustomerId, x.SellerId }).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.DemandId).IsUnique(); e.HasIndex(x => x.QuotationRevisionId).IsUnique(); e.HasIndex(x => x.InstantOrderId).IsUnique();
        });
        b.Entity<CommercialCommandReceipt>(e => {
            e.ToTable("commercial_command_receipts");
            e.Property(x => x.Operation).HasMaxLength(60); e.Property(x => x.IdempotencyKey).HasMaxLength(100); e.Property(x => x.RequestHash).HasMaxLength(64);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ActorUserId, x.Operation, x.IdempotencyKey }).IsUnique(); e.HasIndex(x => new { x.ActorUserId, x.CreatedAtUtc });
        });
        b.Entity<Seller>(e => {
            e.Property(x => x.CommercialVersion).IsConcurrencyToken(); e.Property(x => x.CommercialEnabled).HasDefaultValue(false);
            e.Property(x => x.CommercialEvidenceReference).HasMaxLength(200);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CommercialReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable("sellers", t => t.HasCheckConstraint("ck_commercial_activation", "NOT \"CommercialEnabled\" OR (\"CommercialReviewedAtUtc\" IS NOT NULL AND \"CommercialReviewedByUserId\" IS NOT NULL AND COALESCE(length(\"CommercialEvidenceReference\"), 0) > 0)"));
        });
        b.Entity<SellerLocation>(e => {
            e.Property(x => x.CommercialVersion).IsConcurrencyToken(); e.Property(x => x.CoordinatesVerificationDigest).HasMaxLength(64);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CoordinatesReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable("seller_locations", t => t.HasCheckConstraint("ck_commercial_coordinates", "\"CoordinatesVerifiedAtUtc\" IS NULL OR (\"Latitude\" IS NOT NULL AND \"Longitude\" IS NOT NULL AND COALESCE(length(\"CoordinatesVerificationDigest\"), 0) = 64 AND \"CoordinatesReviewedByUserId\" IS NOT NULL)"));
        });
        b.Entity<InstantOrder>(e => {
            e.HasAlternateKey(x => new { x.Id, x.CustomerId, x.SellerId });
            e.Property(x => x.SourceKind).HasDefaultValue(DirectOrderSource.InstantBuy);
            e.HasOne<CommercialDemand>().WithMany().HasForeignKey(x => x.CommercialDemandId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialQuotationRevision>().WithMany().HasForeignKey(x => x.QuotationRevisionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CommercialAvailabilityWindow>().WithMany().HasForeignKey(x => x.AvailabilityWindowId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CommercialDemandId).IsUnique(); e.HasIndex(x => x.QuotationRevisionId).IsUnique();
            e.HasIndex(x => new { x.AvailabilityWindowId, x.Status, x.ExpiresAtUtc });
            e.ToTable("instant_orders", t => t.HasCheckConstraint("ck_commercial_order_source", "(\"SourceKind\" = 0 AND \"CommercialDemandId\" IS NULL AND \"QuotationRevisionId\" IS NULL AND \"AvailabilityWindowId\" IS NULL) OR (\"SourceKind\" = 1 AND \"CommercialDemandId\" IS NOT NULL AND \"QuotationRevisionId\" IS NOT NULL AND \"AvailabilityWindowId\" IS NOT NULL AND \"RequiredAtUtc\" IS NOT NULL)"));
        });
    }
}
