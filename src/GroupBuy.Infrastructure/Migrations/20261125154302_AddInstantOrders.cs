using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstantOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "instant_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductVariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerLocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPriceSnapshot = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PaidAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CancelledAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_instant_orders", x => x.Id);
                    table.CheckConstraint("ck_instant_order_amount", "\"UnitPriceSnapshot\" > 0 AND \"TotalAmount\" > 0");
                    table.CheckConstraint("ck_instant_order_quantity", "\"Quantity\" > 0");
                    table.CheckConstraint("ck_instant_order_status", "\"Status\" BETWEEN 0 AND 7");
                    table.ForeignKey(
                        name: "FK_instant_orders_product_variants_SellerId_ProductVariantId",
                        columns: x => new { x.SellerId, x.ProductVariantId },
                        principalTable: "product_variants",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_instant_orders_seller_locations_SellerId_SellerLocationId",
                        columns: x => new { x.SellerId, x.SellerLocationId },
                        principalTable: "seller_locations",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_instant_orders_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_instant_orders_users_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_CustomerId_CreatedAt",
                table: "instant_orders",
                columns: new[] { "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_CustomerId_IdempotencyKey",
                table: "instant_orders",
                columns: new[] { "CustomerId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_ProductVariantId_Status_ExpiresAtUtc",
                table: "instant_orders",
                columns: new[] { "ProductVariantId", "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_SellerId_ProductVariantId",
                table: "instant_orders",
                columns: new[] { "SellerId", "ProductVariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_SellerId_SellerLocationId",
                table: "instant_orders",
                columns: new[] { "SellerId", "SellerLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_instant_orders_SellerId_Status_CreatedAt",
                table: "instant_orders",
                columns: new[] { "SellerId", "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Instant orders migration is forward-only.");
        }
    }
}
