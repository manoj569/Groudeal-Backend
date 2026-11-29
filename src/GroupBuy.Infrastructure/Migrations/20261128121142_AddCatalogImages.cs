using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "catalog_images",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AltText = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Width = table.Column<int>(type: "integer", nullable: false),
                    Height = table.Column<int>(type: "integer", nullable: false),
                    ByteLength = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_images", x => x.Id);
                    table.CheckConstraint("ck_image_bounds", "\"SortOrder\" BETWEEN 0 AND 9 AND \"Width\" BETWEEN 1 AND 4096 AND \"Height\" BETWEEN 1 AND 4096 AND \"ByteLength\" BETWEEN 1 AND 2097152");
                    table.CheckConstraint("ck_image_owner", "(\"Kind\" = 'product' AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NOT NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" IN ('logo','banner') AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" = 'category' AND \"CategoryId\" IS NOT NULL AND \"SellerId\" IS NULL AND \"ProductId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_catalog_images_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_catalog_images_products_SellerId_ProductId",
                        columns: x => new { x.SellerId, x.ProductId },
                        principalTable: "products",
                        principalColumns: new[] { "SellerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_catalog_images_sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_images_CategoryId",
                table: "catalog_images",
                column: "CategoryId",
                unique: true,
                filter: "\"IsActive\" AND \"Kind\" = 'category'");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_images_ProductId_SortOrder",
                table: "catalog_images",
                columns: new[] { "ProductId", "SortOrder" },
                unique: true,
                filter: "\"IsActive\" AND \"Kind\" = 'product'");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_images_SellerId_Kind",
                table: "catalog_images",
                columns: new[] { "SellerId", "Kind" },
                unique: true,
                filter: "\"IsActive\" AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_images_SellerId_ProductId",
                table: "catalog_images",
                columns: new[] { "SellerId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_images_StorageKey",
                table: "catalog_images",
                column: "StorageKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Earlier migrations are forward-only. Refuse before EF can apply
            // intermediate Down operations and partially remove newer schema.
            throw new NotSupportedException("Catalog image metadata is forward-only. Disable media and retain its metadata during application rollback.");
        }
    }
}
