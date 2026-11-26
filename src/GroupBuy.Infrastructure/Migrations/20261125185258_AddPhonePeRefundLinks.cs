using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhonePeRefundLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "phonepe_refund_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PhonePePaymentLinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentRefundId = table.Column<Guid>(type: "uuid", nullable: true),
                    MerchantRefundId = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    ProviderRefundId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phonepe_refund_links", x => x.Id);
                    table.CheckConstraint("ck_phonepe_refund_amount", "\"AmountMinor\" > 0");
                    table.CheckConstraint("ck_phonepe_refund_completed", "(\"Status\" = 2) =\r\n(\"CompletedAtUtc\" IS NOT NULL)");
                    table.CheckConstraint("ck_phonepe_refund_completed_reference", "\"Status\" <> 2\r\nOR\r\n(\r\n    \"ProviderRefundId\" IS NOT NULL\r\n    AND\r\n    length(trim(\"ProviderRefundId\")) > 0\r\n)");
                    table.CheckConstraint("ck_phonepe_refund_reference", "length(trim(\"MerchantRefundId\")) > 0\r\nAND\r\nlength(trim(\"IdempotencyKey\")) > 0");
                    table.CheckConstraint("ck_phonepe_refund_status", "\"Status\" BETWEEN 0 AND 3");
                    table.ForeignKey(
                        name: "FK_phonepe_refund_links_payment_refunds_PaymentRefundId",
                        column: x => x.PaymentRefundId,
                        principalTable: "payment_refunds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phonepe_refund_links_phonepe_payment_links_PhonePePaymentLi~",
                        column: x => x.PhonePePaymentLinkId,
                        principalTable: "phonepe_payment_links",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_refund_links_MerchantRefundId",
                table: "phonepe_refund_links",
                column: "MerchantRefundId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_refund_links_PaymentRefundId",
                table: "phonepe_refund_links",
                column: "PaymentRefundId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_refund_links_PhonePePaymentLinkId_IdempotencyKey",
                table: "phonepe_refund_links",
                columns: new[] { "PhonePePaymentLinkId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_refund_links_PhonePePaymentLinkId_ProviderRefundId",
                table: "phonepe_refund_links",
                columns: new[] { "PhonePePaymentLinkId", "ProviderRefundId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_refund_links_Status_CreatedAtUtc",
                table: "phonepe_refund_links",
                columns: new[] { "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "phonepe_refund_links");
        }
    }
}
