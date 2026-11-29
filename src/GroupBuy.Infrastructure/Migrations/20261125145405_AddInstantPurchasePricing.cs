using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    public partial class AddInstantPurchasePricing : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "InstantUnitPrice",
                table: "product_variants",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_variant_instant_price",
                table: "product_variants",
                sql: "\"InstantUnitPrice\" IS NULL OR \"InstantUnitPrice\" > 0");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.NotSupportedException(
                "Instant purchase pricing requires a forward fix; destructive downgrade is prohibited.");
        }
    }
}