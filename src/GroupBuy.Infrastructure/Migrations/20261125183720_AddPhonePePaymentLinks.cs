using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhonePePaymentLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "phonepe_payment_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    InstantOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    Environment = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    MerchantAccountId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    MerchantOrderId = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    ProviderOrderId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ExpectedAmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProviderOrderCreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phonepe_payment_links", x => x.Id);
                    table.CheckConstraint("ck_phonepe_link_amount", "\"ExpectedAmountMinor\" >= 100");
                    table.CheckConstraint("ck_phonepe_link_currency", "\"Currency\" = 'INR'");
                    table.CheckConstraint("ck_phonepe_link_environment", "\"Environment\" IN ('UAT', 'PRODUCTION')");
                    table.CheckConstraint("ck_phonepe_link_order_type", "(\r\n    (\"PaymentOrderId\" IS NOT NULL AND\r\n     \"InstantOrderId\" IS NULL)\r\n    OR\r\n    (\"PaymentOrderId\" IS NULL AND\r\n     \"InstantOrderId\" IS NOT NULL)\r\n)");
                    table.CheckConstraint("ck_phonepe_link_provider_creation", "(\"ProviderOrderId\" IS NULL) =\r\n(\"ProviderOrderCreatedAtUtc\" IS NULL)");
                    table.CheckConstraint("ck_phonepe_link_references", "length(trim(\"MerchantAccountId\")) > 0\r\nAND\r\nlength(trim(\"MerchantOrderId\")) > 0");
                    table.ForeignKey(
                        name: "FK_phonepe_payment_links_instant_orders_InstantOrderId",
                        column: x => x.InstantOrderId,
                        principalTable: "instant_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phonepe_payment_links_payment_orders_PaymentOrderId",
                        column: x => x.PaymentOrderId,
                        principalTable: "payment_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_payment_links_Environment_MerchantAccountId_Merchan~",
                table: "phonepe_payment_links",
                columns: new[] { "Environment", "MerchantAccountId", "MerchantOrderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_payment_links_Environment_MerchantAccountId_Provide~",
                table: "phonepe_payment_links",
                columns: new[] { "Environment", "MerchantAccountId", "ProviderOrderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_payment_links_InstantOrderId",
                table: "phonepe_payment_links",
                column: "InstantOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_payment_links_PaymentOrderId",
                table: "phonepe_payment_links",
                column: "PaymentOrderId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "phonepe_payment_links");
        }
    }
}
