using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SellerMvpFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_pickup_status",
                table: "pickup_records");

            migrationBuilder.DropCheckConstraint(
                name: "ck_phonepe_link_order_type",
                table: "phonepe_payment_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_refund_values",
                table: "payment_refunds");

            migrationBuilder.DropCheckConstraint(
                name: "ck_campaign_capacity",
                table: "group_buy_campaigns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_campaign_commitments",
                table: "group_buy_campaigns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_campaign_limits",
                table: "group_buy_campaigns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_commercial_product",
                table: "commercial_products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_commercial_demand_revision",
                table: "commercial_demand_revisions");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerUserId",
                table: "pickup_records",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "SellerActivationId",
                table: "phonepe_payment_links",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                table: "payment_orders",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerUserId",
                table: "group_buy_reservations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<bool>(
                name: "SellerMvpFixedPrice",
                table: "group_buy_campaigns",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SellerMvpFulfillByUtc",
                table: "group_buy_campaigns",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "inventory_movements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReferenceId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BeforeQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Delta = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    AfterQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_movements", x => x.Id);
                    table.CheckConstraint("ck_inventory_movement", "\"AfterQuantity\"=\"BeforeQuantity\"+\"Delta\" AND \"AfterQuantity\">=0");
                    table.ForeignKey(
                        name: "FK_inventory_movements_product_variants_SellerId_VariantId",
                        columns: x => new { x.SellerId, x.VariantId },
                        principalTable: "product_variants",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_movements_users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "seller_activations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    PaymentExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    StartsAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EndsAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_activations", x => x.Id);
                    table.CheckConstraint("ck_seller_activation", "\"Source\" BETWEEN 0 AND 2 AND \"State\" BETWEEN 0 AND 4 AND \"AmountMinor\">=0 AND \"DurationMinutes\" BETWEEN 1 AND 44640 AND (\"State\"<>1 OR (\"VerifiedAtUtc\" IS NOT NULL AND \"StartsAtUtc\" IS NOT NULL AND \"EndsAtUtc\">\"StartsAtUtc\"))");
                    table.ForeignKey(
                        name: "FK_seller_activations_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_seller_activations_users_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "seller_counter_receipts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uuid", nullable: true),
                    PaymentOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    InstantOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    VariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPriceMinor = table.Column<long>(type: "bigint", nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    Evidence = table.Column<int>(type: "integer", nullable: false),
                    PaymentReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PrivateReferenceCiphertext = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    AccessTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AccessTokenCiphertext = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    PickupSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_counter_receipts", x => x.Id);
                    table.CheckConstraint("ck_counter_receipt", "\"Quantity\">0 AND \"UnitPriceMinor\">0 AND \"AmountMinor\">0 AND \"Evidence\" BETWEEN 0 AND 3 AND NOT(\"PaymentOrderId\" IS NOT NULL AND \"InstantOrderId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_seller_counter_receipts_group_buy_campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "group_buy_campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_seller_counter_receipts_instant_orders_InstantOrderId",
                        column: x => x.InstantOrderId,
                        principalTable: "instant_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_seller_counter_receipts_payment_orders_PaymentOrderId",
                        column: x => x.PaymentOrderId,
                        principalTable: "payment_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_seller_counter_receipts_product_variants_SellerId_VariantId",
                        columns: x => new { x.SellerId, x.VariantId },
                        principalTable: "product_variants",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_seller_counter_receipts_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_seller_counter_receipts_users_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "seller_mvp_features",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_mvp_features", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "seller_mvp_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DailyFeeMinor = table.Column<long>(type: "bigint", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    TrialMinutes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_mvp_settings", x => x.Id);
                    table.CheckConstraint("ck_mvp_settings", "(\"DailyFeeMinor\"=0 OR \"DailyFeeMinor\" BETWEEN 100 AND 10000000) AND \"DurationMinutes\" BETWEEN 1 AND 44640 AND \"TrialMinutes\" BETWEEN 1 AND 44640 AND \"Version\">=0");
                });

            migrationBuilder.CreateTable(
                name: "seller_mvp_shops",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Mobility = table.Column<int>(type: "integer", nullable: false),
                    Publication = table.Column<int>(type: "integer", nullable: false),
                    BusinessType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PreferredLanguage = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    TermsVersion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    TermsAcceptedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    VerificationCiphertext = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ReviewedEvidenceReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsOpen = table.Column<bool>(type: "boolean", nullable: false),
                    OpenFromUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OpenUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SellerDeliveryEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    GroudealDeliveryEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_mvp_shops", x => x.Id);
                    table.CheckConstraint("ck_mvp_shop", "\"Version\">0 AND \"Mobility\" BETWEEN 0 AND 1 AND \"Publication\" BETWEEN 0 AND 4 AND (NOT \"IsOpen\" OR (\"OpenFromUtc\" IS NOT NULL AND \"OpenUntilUtc\">\"OpenFromUtc\"))");
                    table.ForeignKey(
                        name: "FK_seller_mvp_shops_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "seller_support_issues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DescriptionCiphertext = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_support_issues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_seller_support_issues_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "seller_variant_policies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Publication = table.Column<int>(type: "integer", nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    QuantityIncrement = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    PrivateCostCiphertext = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Grade = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Quality = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Storage = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ManufacturedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PickupEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_variant_policies", x => x.Id);
                    table.CheckConstraint("ck_seller_variant_policy", "\"Version\">0 AND \"Publication\" BETWEEN 0 AND 3 AND \"MinimumQuantity\">0 AND \"QuantityIncrement\">0 AND (\"ExpiresAtUtc\" IS NULL OR \"ManufacturedAtUtc\" IS NULL OR \"ExpiresAtUtc\">\"ManufacturedAtUtc\")");
                    table.ForeignKey(
                        name: "FK_seller_variant_policies_product_variants_SellerId_VariantId",
                        columns: x => new { x.SellerId, x.VariantId },
                        principalTable: "product_variants",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "seller_mvp_settings",
                columns: new[] { "Id", "DailyFeeMinor", "DurationMinutes", "TrialMinutes", "Version" },
                values: new object[] { new Guid("9ced2347-204e-4c71-862d-c99eb093fab0"), 10000L, 1440, 1440, 0L });

            migrationBuilder.AddCheckConstraint(
                name: "ck_pickup_status",
                table: "pickup_records",
                sql: "\"Status\" BETWEEN 0 AND 4 AND \"PaymentPolicy\" IN (0, 1, 2) AND \"FailedAttempts\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_payment_links_SellerActivationId",
                table: "phonepe_payment_links",
                column: "SellerActivationId",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_phonepe_link_order_type",
                table: "phonepe_payment_links",
                sql: "(\r\n    (\"PaymentOrderId\" IS NOT NULL AND\r\n     \"InstantOrderId\" IS NULL AND \"SellerActivationId\" IS NULL)\r\n    OR\r\n    (\"PaymentOrderId\" IS NULL AND\r\n     \"InstantOrderId\" IS NOT NULL AND \"SellerActivationId\" IS NULL)\r\n    OR (\"PaymentOrderId\" IS NULL AND \"InstantOrderId\" IS NULL AND \"SellerActivationId\" IS NOT NULL)\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_refund_values",
                table: "payment_refunds",
                sql: "\"AmountMinor\" > 0 AND \"Attempts\" >= 0 AND \"State\" BETWEEN 0 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "ck_campaign_capacity",
                table: "group_buy_campaigns",
                sql: "\"TargetQuantity\" > 0 AND \"ReservedQuantity\" >= 0 AND (\"ReservedQuantity\" <= \"TargetQuantity\" OR \"SellerMvpFixedPrice\")");

            migrationBuilder.AddCheckConstraint(
                name: "ck_campaign_commitments",
                table: "group_buy_campaigns",
                sql: "\"CommittedQuantity\" >= 0 AND \"FulfilledQuantity\" >= 0 AND (\"CommittedQuantity\" + \"FulfilledQuantity\" <= \"TargetQuantity\" OR \"SellerMvpFixedPrice\") AND \"WorkerFailureCount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_campaign_limits",
                table: "group_buy_campaigns",
                sql: "\"MinimumReservationQuantity\" > 0 AND \"MaximumReservationQuantity\" >= \"MinimumReservationQuantity\" AND (\"MaximumReservationQuantity\" <= \"TargetQuantity\" OR \"SellerMvpFixedPrice\")");

            migrationBuilder.AddCheckConstraint(
                name: "ck_commercial_product",
                table: "commercial_products",
                sql: "\"UnitQuantity\" > 0 AND \"Unit\" BETWEEN 0 AND 7 AND \"Version\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_commercial_demand_revision",
                table: "commercial_demand_revisions",
                sql: "\"Quantity\" > 0 AND \"Quantity\" <= 1000000 AND \"UnitQuantity\" > 0 AND \"Unit\" BETWEEN 0 AND 7 AND (\"Unit\" NOT IN (2,3,6,7) OR \"Quantity\" = trunc(\"Quantity\")) AND (\"RadiusKm\" IS NULL OR \"RadiusKm\" IN (1,2,5,10)) AND (\"FulfillmentPreference\" IS NULL OR \"FulfillmentPreference\" IN (0,1))");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_movements_ActorUserId",
                table: "inventory_movements",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_movements_SellerId_CreatedAtUtc_Id",
                table: "inventory_movements",
                columns: new[] { "SellerId", "CreatedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_movements_SellerId_VariantId",
                table: "inventory_movements",
                columns: new[] { "SellerId", "VariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_seller_activations_RequestedByUserId",
                table: "seller_activations",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_seller_activations_SellerId_State_EndsAtUtc",
                table: "seller_activations",
                columns: new[] { "SellerId", "State", "EndsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_seller_counter_receipts_AccessTokenHash",
                table: "seller_counter_receipts",
                column: "AccessTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_seller_counter_receipts_CampaignId",
                table: "seller_counter_receipts",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_seller_counter_receipts_CustomerId",
                table: "seller_counter_receipts",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_seller_counter_receipts_InstantOrderId",
                table: "seller_counter_receipts",
                column: "InstantOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_seller_counter_receipts_PaymentOrderId",
                table: "seller_counter_receipts",
                column: "PaymentOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_seller_counter_receipts_SellerId_VariantId",
                table: "seller_counter_receipts",
                columns: new[] { "SellerId", "VariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_seller_mvp_features_Key",
                table: "seller_mvp_features",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_seller_mvp_shops_SellerId",
                table: "seller_mvp_shops",
                column: "SellerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_seller_support_issues_SellerId_CreatedAt",
                table: "seller_support_issues",
                columns: new[] { "SellerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_seller_variant_policies_SellerId_VariantId",
                table: "seller_variant_policies",
                columns: new[] { "SellerId", "VariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_seller_variant_policies_VariantId",
                table: "seller_variant_policies",
                column: "VariantId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_phonepe_payment_links_seller_activations_SellerActivationId",
                table: "phonepe_payment_links",
                column: "SellerActivationId",
                principalTable: "seller_activations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
            => throw new NotSupportedException("Seller MVP financial and inventory history requires a reviewed forward migration.");
    }
}
