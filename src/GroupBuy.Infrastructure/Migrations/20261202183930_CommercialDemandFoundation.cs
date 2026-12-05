using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CommercialDemandFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CommercialEnabled",
                table: "sellers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CommercialEvidenceReference",
                table: "sellers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CommercialReviewedAtUtc",
                table: "sellers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CommercialReviewedByUserId",
                table: "sellers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CommercialVersion",
                table: "sellers",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "CommercialVersion",
                table: "seller_locations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid>(
                name: "CoordinatesReviewedByUserId",
                table: "seller_locations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoordinatesVerificationDigest",
                table: "seller_locations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CoordinatesVerifiedAtUtc",
                table: "seller_locations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AvailabilityWindowId",
                table: "instant_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CommercialDemandId",
                table: "instant_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PreparationStartedAtUtc",
                table: "instant_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "QuotationRevisionId",
                table: "instant_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RequiredAtUtc",
                table: "instant_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceKind",
                table: "instant_orders",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_instant_orders_Id_CustomerId_SellerId",
                table: "instant_orders",
                columns: new[] { "Id", "CustomerId", "SellerId" });

            migrationBuilder.CreateTable(
                name: "commercial_availability_windows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    AcceptFromUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AcceptUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FulfillFromUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FulfillUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PreparationMinutes = table.Column<int>(type: "integer", nullable: false),
                    CapacityQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    AttestedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ValidUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_availability_windows", x => x.Id);
                    table.CheckConstraint("ck_commercial_window", "\"CapacityQuantity\" >= 0 AND \"CapacityQuantity\" <= 1000000 AND \"PreparationMinutes\" BETWEEN 0 AND 1440 AND \"AcceptUntilUtc\" > \"AcceptFromUtc\" AND \"FulfillUntilUtc\" > \"FulfillFromUtc\" AND \"ValidUntilUtc\" >= \"AcceptUntilUtc\" AND \"Version\" >= 1");
                    table.ForeignKey(
                        name: "FK_commercial_availability_windows_product_variants_SellerId_V~",
                        columns: x => new { x.SellerId, x.VariantId },
                        principalTable: "product_variants",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_availability_windows_seller_locations_SellerId_L~",
                        columns: x => new { x.SellerId, x.LocationId },
                        principalTable: "seller_locations",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_availability_windows_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_command_receipts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Operation = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ResultId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_command_receipts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_commercial_command_receipts_users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_demands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommunityDemandId = table.Column<Guid>(type: "uuid", nullable: true),
                    State = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CurrentRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ManualDeadlineUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    MatchingState = table.Column<int>(type: "integer", nullable: false),
                    OutcomeJson = table.Column<string>(type: "jsonb", nullable: false),
                    LastMatchedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_demands", x => x.Id);
                    table.UniqueConstraint("AK_commercial_demands_Id_CustomerId", x => new { x.Id, x.CustomerId });
                    table.CheckConstraint("ck_commercial_demand", "\"State\" BETWEEN 0 AND 4 AND \"Version\" >= 1 AND \"RevisionNumber\" >= 1 AND \"MatchingState\" BETWEEN 0 AND 4");
                    table.ForeignKey(
                        name: "FK_commercial_demands_discovery_demands_CommunityDemandId",
                        column: x => x.CommunityDemandId,
                        principalTable: "discovery_demands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_demands_users_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Brand = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Unit = table.Column<int>(type: "integer", nullable: false),
                    UnitQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    SpecificationJson = table.Column<string>(type: "jsonb", nullable: false),
                    SpecificationDigest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_products", x => x.Id);
                    table.CheckConstraint("ck_commercial_product", "\"UnitQuantity\" > 0 AND \"Unit\" BETWEEN 0 AND 3 AND \"Version\" >= 0");
                    table.ForeignKey(
                        name: "FK_commercial_products_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_products_users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_demand_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DemandId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductVariantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SpecificationJson = table.Column<string>(type: "jsonb", nullable: false),
                    BrandPreference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Unit = table.Column<int>(type: "integer", nullable: false),
                    UnitQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    RadiusKm = table.Column<int>(type: "integer", nullable: true),
                    ServiceArea = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    RequiredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FulfillmentPreference = table.Column<int>(type: "integer", nullable: true),
                    PrivateCiphertext = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    NotifyWhenAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    NotifyBeforeExpiry = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_demand_revisions", x => x.Id);
                    table.UniqueConstraint("AK_commercial_demand_revisions_Id_DemandId", x => new { x.Id, x.DemandId });
                    table.CheckConstraint("ck_commercial_demand_revision", "\"Quantity\" > 0 AND \"Quantity\" <= 1000000 AND \"UnitQuantity\" > 0 AND \"Unit\" BETWEEN 0 AND 3 AND (\"Unit\" NOT IN (2,3) OR \"Quantity\" = trunc(\"Quantity\")) AND (\"RadiusKm\" IS NULL OR \"RadiusKm\" IN (1,2,5,10)) AND (\"FulfillmentPreference\" IS NULL OR \"FulfillmentPreference\" IN (0,1))");
                    table.ForeignKey(
                        name: "FK_commercial_demand_revisions_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_demand_revisions_commercial_demands_DemandId",
                        column: x => x.DemandId,
                        principalTable: "commercial_demands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_demand_revisions_commercial_products_DefinitionId",
                        column: x => x.DefinitionId,
                        principalTable: "commercial_products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_demand_revisions_product_variants_ProductVariant~",
                        column: x => x.ProductVariantId,
                        principalTable: "product_variants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_demand_revisions_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_pricing_rules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CurrentRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_pricing_rules", x => x.Id);
                    table.CheckConstraint("ck_commercial_pricing_rule", "\"Version\" >= 1 AND \"RevisionNumber\" >= 1");
                    table.ForeignKey(
                        name: "FK_commercial_pricing_rules_commercial_products_DefinitionId",
                        column: x => x.DefinitionId,
                        principalTable: "commercial_products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_pricing_rules_product_variants_SellerId_VariantId",
                        columns: x => new { x.SellerId, x.VariantId },
                        principalTable: "product_variants",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_pricing_rules_seller_locations_SellerId_Location~",
                        columns: x => new { x.SellerId, x.LocationId },
                        principalTable: "seller_locations",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_pricing_rules_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_quotations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DemandRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CurrentRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_quotations", x => x.Id);
                    table.CheckConstraint("ck_commercial_quote", "\"State\" BETWEEN 0 AND 4 AND \"Version\" >= 1 AND \"RevisionNumber\" >= 1");
                    table.ForeignKey(
                        name: "FK_commercial_quotations_commercial_demand_revisions_DemandRev~",
                        column: x => x.DemandRevisionId,
                        principalTable: "commercial_demand_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotations_product_variants_SellerId_VariantId",
                        columns: x => new { x.SellerId, x.VariantId },
                        principalTable: "product_variants",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotations_seller_locations_SellerId_LocationId",
                        columns: x => new { x.SellerId, x.LocationId },
                        principalTable: "seller_locations",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotations_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_pricing_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    SlabsJson = table.Column<string>(type: "jsonb", nullable: false),
                    EffectiveFromUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    QuoteTtlMinutes = table.Column<int>(type: "integer", nullable: false),
                    PricesIncludeApplicableTaxes = table.Column<bool>(type: "boolean", nullable: false),
                    AuthorizedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_pricing_revisions", x => x.Id);
                    table.CheckConstraint("ck_commercial_pricing_revision", "\"Number\" >= 1 AND \"PricesIncludeApplicableTaxes\" AND \"QuoteTtlMinutes\" BETWEEN 10 AND 60 AND (\"EffectiveUntilUtc\" IS NULL OR \"EffectiveUntilUtc\" > \"EffectiveFromUtc\")");
                    table.ForeignKey(
                        name: "FK_commercial_pricing_revisions_commercial_pricing_rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "commercial_pricing_rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_pricing_revisions_users_AuthorizedByUserId",
                        column: x => x.AuthorizedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_quotation_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuotationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DemandRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    PricingRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    AvailabilityWindowId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPriceGrossMinor = table.Column<long>(type: "bigint", nullable: false),
                    TotalMinor = table.Column<long>(type: "bigint", nullable: false),
                    TermsJson = table.Column<string>(type: "jsonb", nullable: false),
                    TermsDigest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AuthorizedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_quotation_revisions", x => x.Id);
                    table.CheckConstraint("ck_commercial_quote_revision", "\"Quantity\" > 0 AND \"UnitPriceGrossMinor\" > 0 AND \"TotalMinor\" BETWEEN 100 AND 9007199254740991 AND \"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"Source\" IN (0,1) AND (\"Source\" <> 0 OR \"PricingRevisionId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_commercial_quotation_revisions_commercial_availability_wind~",
                        column: x => x.AvailabilityWindowId,
                        principalTable: "commercial_availability_windows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotation_revisions_commercial_demand_revisions_~",
                        column: x => x.DemandRevisionId,
                        principalTable: "commercial_demand_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotation_revisions_commercial_pricing_revisions~",
                        column: x => x.PricingRevisionId,
                        principalTable: "commercial_pricing_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotation_revisions_commercial_quotations_Quotat~",
                        column: x => x.QuotationId,
                        principalTable: "commercial_quotations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotation_revisions_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_quotation_revisions_users_AuthorizedByUserId",
                        column: x => x.AuthorizedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_selections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DemandId = table.Column<Guid>(type: "uuid", nullable: false),
                    DemandRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuotationRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstantOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_selections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_commercial_selections_commercial_demand_revisions_DemandRev~",
                        columns: x => new { x.DemandRevisionId, x.DemandId },
                        principalTable: "commercial_demand_revisions",
                        principalColumns: new[] { "Id", "DemandId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_selections_commercial_demands_DemandId_CustomerId",
                        columns: x => new { x.DemandId, x.CustomerId },
                        principalTable: "commercial_demands",
                        principalColumns: new[] { "Id", "CustomerId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_selections_commercial_quotation_revisions_Quotat~",
                        column: x => x.QuotationRevisionId,
                        principalTable: "commercial_quotation_revisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_selections_instant_orders_InstantOrderId_Custome~",
                        columns: x => new { x.InstantOrderId, x.CustomerId, x.SellerId },
                        principalTable: "instant_orders",
                        principalColumns: new[] { "Id", "CustomerId", "SellerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sellers_CommercialReviewedByUserId",
                table: "sellers",
                column: "CommercialReviewedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_commercial_activation",
                table: "sellers",
                sql: "NOT \"CommercialEnabled\" OR (\"CommercialReviewedAtUtc\" IS NOT NULL AND \"CommercialReviewedByUserId\" IS NOT NULL AND COALESCE(length(\"CommercialEvidenceReference\"), 0) > 0)");

            migrationBuilder.CreateIndex(
                name: "IX_seller_locations_CoordinatesReviewedByUserId",
                table: "seller_locations",
                column: "CoordinatesReviewedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_commercial_coordinates",
                table: "seller_locations",
                sql: "\"CoordinatesVerifiedAtUtc\" IS NULL OR (\"Latitude\" IS NOT NULL AND \"Longitude\" IS NOT NULL AND COALESCE(length(\"CoordinatesVerificationDigest\"), 0) = 64 AND \"CoordinatesReviewedByUserId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_AvailabilityWindowId_Status_ExpiresAtUtc",
                table: "instant_orders",
                columns: new[] { "AvailabilityWindowId", "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_CommercialDemandId",
                table: "instant_orders",
                column: "CommercialDemandId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_QuotationRevisionId",
                table: "instant_orders",
                column: "QuotationRevisionId",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_commercial_order_source",
                table: "instant_orders",
                sql: "(\"SourceKind\" = 0 AND \"CommercialDemandId\" IS NULL AND \"QuotationRevisionId\" IS NULL AND \"AvailabilityWindowId\" IS NULL) OR (\"SourceKind\" = 1 AND \"CommercialDemandId\" IS NOT NULL AND \"QuotationRevisionId\" IS NOT NULL AND \"AvailabilityWindowId\" IS NOT NULL AND \"RequiredAtUtc\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_availability_windows_SellerId_LocationId",
                table: "commercial_availability_windows",
                columns: new[] { "SellerId", "LocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_availability_windows_SellerId_VariantId_Location~",
                table: "commercial_availability_windows",
                columns: new[] { "SellerId", "VariantId", "LocationId", "FulfillFromUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_command_receipts_ActorUserId_CreatedAtUtc",
                table: "commercial_command_receipts",
                columns: new[] { "ActorUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_command_receipts_ActorUserId_Operation_Idempoten~",
                table: "commercial_command_receipts",
                columns: new[] { "ActorUserId", "Operation", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demand_revisions_CategoryId",
                table: "commercial_demand_revisions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demand_revisions_DefinitionId",
                table: "commercial_demand_revisions",
                column: "DefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demand_revisions_DemandId_Number",
                table: "commercial_demand_revisions",
                columns: new[] { "DemandId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demand_revisions_ProductId",
                table: "commercial_demand_revisions",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demand_revisions_ProductVariantId",
                table: "commercial_demand_revisions",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demands_CommunityDemandId",
                table: "commercial_demands",
                column: "CommunityDemandId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demands_CustomerId_CreatedAt",
                table: "commercial_demands",
                columns: new[] { "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_demands_State_ExpiresAtUtc",
                table: "commercial_demands",
                columns: new[] { "State", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_pricing_revisions_AuthorizedByUserId",
                table: "commercial_pricing_revisions",
                column: "AuthorizedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_pricing_revisions_RuleId_Number",
                table: "commercial_pricing_revisions",
                columns: new[] { "RuleId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_pricing_rules_DefinitionId",
                table: "commercial_pricing_rules",
                column: "DefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_pricing_rules_SellerId_LocationId_VariantId_Defi~",
                table: "commercial_pricing_rules",
                columns: new[] { "SellerId", "LocationId", "VariantId", "DefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_pricing_rules_SellerId_VariantId",
                table: "commercial_pricing_rules",
                columns: new[] { "SellerId", "VariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_products_CategoryId_IsActive_Title",
                table: "commercial_products",
                columns: new[] { "CategoryId", "IsActive", "Title" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_products_CreatedByUserId",
                table: "commercial_products",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotation_revisions_AuthorizedByUserId",
                table: "commercial_quotation_revisions",
                column: "AuthorizedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotation_revisions_AvailabilityWindowId",
                table: "commercial_quotation_revisions",
                column: "AvailabilityWindowId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotation_revisions_DemandRevisionId",
                table: "commercial_quotation_revisions",
                column: "DemandRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotation_revisions_ExpiresAtUtc",
                table: "commercial_quotation_revisions",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotation_revisions_PricingRevisionId",
                table: "commercial_quotation_revisions",
                column: "PricingRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotation_revisions_QuotationId_Number",
                table: "commercial_quotation_revisions",
                columns: new[] { "QuotationId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotation_revisions_SellerId",
                table: "commercial_quotation_revisions",
                column: "SellerId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotations_DemandRevisionId_SellerId_LocationId_~",
                table: "commercial_quotations",
                columns: new[] { "DemandRevisionId", "SellerId", "LocationId", "VariantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotations_SellerId_CreatedAt",
                table: "commercial_quotations",
                columns: new[] { "SellerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotations_SellerId_LocationId",
                table: "commercial_quotations",
                columns: new[] { "SellerId", "LocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_quotations_SellerId_VariantId",
                table: "commercial_quotations",
                columns: new[] { "SellerId", "VariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_selections_DemandId",
                table: "commercial_selections",
                column: "DemandId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_selections_DemandId_CustomerId",
                table: "commercial_selections",
                columns: new[] { "DemandId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_selections_DemandRevisionId_DemandId",
                table: "commercial_selections",
                columns: new[] { "DemandRevisionId", "DemandId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_selections_InstantOrderId",
                table: "commercial_selections",
                column: "InstantOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_selections_InstantOrderId_CustomerId_SellerId",
                table: "commercial_selections",
                columns: new[] { "InstantOrderId", "CustomerId", "SellerId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_selections_QuotationRevisionId",
                table: "commercial_selections",
                column: "QuotationRevisionId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_instant_orders_commercial_availability_windows_Availability~",
                table: "instant_orders",
                column: "AvailabilityWindowId",
                principalTable: "commercial_availability_windows",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_instant_orders_commercial_demands_CommercialDemandId",
                table: "instant_orders",
                column: "CommercialDemandId",
                principalTable: "commercial_demands",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_instant_orders_commercial_quotation_revisions_QuotationRevi~",
                table: "instant_orders",
                column: "QuotationRevisionId",
                principalTable: "commercial_quotation_revisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_seller_locations_users_CoordinatesReviewedByUserId",
                table: "seller_locations",
                column: "CoordinatesReviewedByUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sellers_users_CommercialReviewedByUserId",
                table: "sellers",
                column: "CommercialReviewedByUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_instant_orders_commercial_availability_windows_Availability~",
                table: "instant_orders");

            migrationBuilder.DropForeignKey(
                name: "FK_instant_orders_commercial_demands_CommercialDemandId",
                table: "instant_orders");

            migrationBuilder.DropForeignKey(
                name: "FK_instant_orders_commercial_quotation_revisions_QuotationRevi~",
                table: "instant_orders");

            migrationBuilder.DropForeignKey(
                name: "FK_seller_locations_users_CoordinatesReviewedByUserId",
                table: "seller_locations");

            migrationBuilder.DropForeignKey(
                name: "FK_sellers_users_CommercialReviewedByUserId",
                table: "sellers");

            migrationBuilder.DropTable(
                name: "commercial_command_receipts");

            migrationBuilder.DropTable(
                name: "commercial_selections");

            migrationBuilder.DropTable(
                name: "commercial_quotation_revisions");

            migrationBuilder.DropTable(
                name: "commercial_availability_windows");

            migrationBuilder.DropTable(
                name: "commercial_pricing_revisions");

            migrationBuilder.DropTable(
                name: "commercial_quotations");

            migrationBuilder.DropTable(
                name: "commercial_pricing_rules");

            migrationBuilder.DropTable(
                name: "commercial_demand_revisions");

            migrationBuilder.DropTable(
                name: "commercial_demands");

            migrationBuilder.DropTable(
                name: "commercial_products");

            migrationBuilder.DropIndex(
                name: "IX_sellers_CommercialReviewedByUserId",
                table: "sellers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_commercial_activation",
                table: "sellers");

            migrationBuilder.DropIndex(
                name: "IX_seller_locations_CoordinatesReviewedByUserId",
                table: "seller_locations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_commercial_coordinates",
                table: "seller_locations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_instant_orders_Id_CustomerId_SellerId",
                table: "instant_orders");

            migrationBuilder.DropIndex(
                name: "IX_instant_orders_AvailabilityWindowId_Status_ExpiresAtUtc",
                table: "instant_orders");

            migrationBuilder.DropIndex(
                name: "IX_instant_orders_CommercialDemandId",
                table: "instant_orders");

            migrationBuilder.DropIndex(
                name: "IX_instant_orders_QuotationRevisionId",
                table: "instant_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_commercial_order_source",
                table: "instant_orders");

            migrationBuilder.DropColumn(
                name: "CommercialEnabled",
                table: "sellers");

            migrationBuilder.DropColumn(
                name: "CommercialEvidenceReference",
                table: "sellers");

            migrationBuilder.DropColumn(
                name: "CommercialReviewedAtUtc",
                table: "sellers");

            migrationBuilder.DropColumn(
                name: "CommercialReviewedByUserId",
                table: "sellers");

            migrationBuilder.DropColumn(
                name: "CommercialVersion",
                table: "sellers");

            migrationBuilder.DropColumn(
                name: "CommercialVersion",
                table: "seller_locations");

            migrationBuilder.DropColumn(
                name: "CoordinatesReviewedByUserId",
                table: "seller_locations");

            migrationBuilder.DropColumn(
                name: "CoordinatesVerificationDigest",
                table: "seller_locations");

            migrationBuilder.DropColumn(
                name: "CoordinatesVerifiedAtUtc",
                table: "seller_locations");

            migrationBuilder.DropColumn(
                name: "AvailabilityWindowId",
                table: "instant_orders");

            migrationBuilder.DropColumn(
                name: "CommercialDemandId",
                table: "instant_orders");

            migrationBuilder.DropColumn(
                name: "PreparationStartedAtUtc",
                table: "instant_orders");

            migrationBuilder.DropColumn(
                name: "QuotationRevisionId",
                table: "instant_orders");

            migrationBuilder.DropColumn(
                name: "RequiredAtUtc",
                table: "instant_orders");

            migrationBuilder.DropColumn(
                name: "SourceKind",
                table: "instant_orders");
        }
    }
}
