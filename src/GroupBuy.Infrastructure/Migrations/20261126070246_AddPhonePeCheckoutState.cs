using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhonePeCheckoutState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CheckoutExpiresAtUtc",
                table: "phonepe_payment_links",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CheckoutState",
                table: "phonepe_payment_links",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CheckoutUrl",
                table: "phonepe_payment_links",
                type: "character varying(4096)",
                maxLength: 4096,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InitiationCompletedAtUtc",
                table: "phonepe_payment_links",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InitiationStartedAtUtc",
                table: "phonepe_payment_links",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_payment_links_CheckoutState_CheckoutExpiresAtUtc",
                table: "phonepe_payment_links",
                columns: new[] { "CheckoutState", "CheckoutExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_payment_links_CheckoutState_InitiationStartedAtUtc",
                table: "phonepe_payment_links",
                columns: new[] { "CheckoutState", "InitiationStartedAtUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_phonepe_link_checkout_ready",
                table: "phonepe_payment_links",
                sql: "\"CheckoutState\" <> 2\r\nOR\r\n(\r\n    \"ProviderOrderId\" IS NOT NULL\r\n    AND\r\n    \"CheckoutUrl\" IS NOT NULL\r\n    AND\r\n    length(trim(\"CheckoutUrl\")) > 0\r\n    AND\r\n    \"CheckoutExpiresAtUtc\" IS NOT NULL\r\n    AND\r\n    \"InitiationCompletedAtUtc\" IS NOT NULL\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_phonepe_link_checkout_state",
                table: "phonepe_payment_links",
                sql: "\"CheckoutState\" BETWEEN 0 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "ck_phonepe_link_checkout_url_expiry",
                table: "phonepe_payment_links",
                sql: "(\"CheckoutUrl\" IS NULL) =\r\n(\"CheckoutExpiresAtUtc\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_phonepe_link_initiation_chronology",
                table: "phonepe_payment_links",
                sql: "\"InitiationCompletedAtUtc\" IS NULL\r\nOR\r\n(\r\n    \"InitiationStartedAtUtc\" IS NOT NULL\r\n    AND\r\n    \"InitiationCompletedAtUtc\" >=\r\n        \"InitiationStartedAtUtc\"\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_phonepe_link_initiation_started",
                table: "phonepe_payment_links",
                sql: "\"CheckoutState\" NOT IN (1, 2, 3)\r\nOR\r\n\"InitiationStartedAtUtc\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_phonepe_payment_links_CheckoutState_CheckoutExpiresAtUtc",
                table: "phonepe_payment_links");

            migrationBuilder.DropIndex(
                name: "IX_phonepe_payment_links_CheckoutState_InitiationStartedAtUtc",
                table: "phonepe_payment_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_phonepe_link_checkout_ready",
                table: "phonepe_payment_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_phonepe_link_checkout_state",
                table: "phonepe_payment_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_phonepe_link_checkout_url_expiry",
                table: "phonepe_payment_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_phonepe_link_initiation_chronology",
                table: "phonepe_payment_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_phonepe_link_initiation_started",
                table: "phonepe_payment_links");

            migrationBuilder.DropColumn(
                name: "CheckoutExpiresAtUtc",
                table: "phonepe_payment_links");

            migrationBuilder.DropColumn(
                name: "CheckoutState",
                table: "phonepe_payment_links");

            migrationBuilder.DropColumn(
                name: "CheckoutUrl",
                table: "phonepe_payment_links");

            migrationBuilder.DropColumn(
                name: "InitiationCompletedAtUtc",
                table: "phonepe_payment_links");

            migrationBuilder.DropColumn(
                name: "InitiationStartedAtUtc",
                table: "phonepe_payment_links");
        }
    }
}
