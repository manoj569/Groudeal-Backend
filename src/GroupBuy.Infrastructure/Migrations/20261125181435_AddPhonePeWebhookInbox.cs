using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhonePeWebhookInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "phonepe_webhook_inbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DeduplicationKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MerchantOrderId = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: true),
                    MerchantRefundId = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: true),
                    ProviderReferenceId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ProcessingStatus = table.Column<int>(type: "integer", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProcessedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NextRetryAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockedUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: true),
                    LastError = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phonepe_webhook_inbox", x => x.Id);
                    table.CheckConstraint("ck_phonepe_webhook_attempts", "\"AttemptCount\" >= 0");
                    table.CheckConstraint("ck_phonepe_webhook_lease", "(\"ProcessingStatus\" = 1) = (\"LeaseToken\" IS NOT NULL AND \"LockedUntilUtc\" IS NOT NULL) AND (\"LeaseToken\" IS NULL) = (\"LockedUntilUtc\" IS NULL)");
                    table.CheckConstraint("ck_phonepe_webhook_processed", "(\"ProcessingStatus\" = 2) = (\"ProcessedAtUtc\" IS NOT NULL)");
                    table.CheckConstraint("ck_phonepe_webhook_reference", "\"MerchantOrderId\" IS NOT NULL OR \"MerchantRefundId\" IS NOT NULL");
                    table.CheckConstraint("ck_phonepe_webhook_status", "\"ProcessingStatus\" BETWEEN 0 AND 3");
                });

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_webhook_inbox_DeduplicationKey",
                table: "phonepe_webhook_inbox",
                column: "DeduplicationKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_webhook_inbox_MerchantOrderId",
                table: "phonepe_webhook_inbox",
                column: "MerchantOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_webhook_inbox_MerchantRefundId",
                table: "phonepe_webhook_inbox",
                column: "MerchantRefundId");

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_webhook_inbox_ProcessingStatus_LockedUntilUtc",
                table: "phonepe_webhook_inbox",
                columns: new[] { "ProcessingStatus", "LockedUntilUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_phonepe_webhook_inbox_ProcessingStatus_NextRetryAtUtc_Recei~",
                table: "phonepe_webhook_inbox",
                columns: new[] { "ProcessingStatus", "NextRetryAtUtc", "ReceivedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "phonepe_webhook_inbox");
        }
    }
}
