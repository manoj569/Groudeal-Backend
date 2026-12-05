using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AdminMvpFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaximumFulfillmentHours",
                table: "seller_mvp_settings",
                type: "integer",
                nullable: false,
                defaultValue: 168);

            migrationBuilder.AddColumn<int>(
                name: "MaximumGroupMinutes",
                table: "seller_mvp_settings",
                type: "integer",
                nullable: false,
                defaultValue: 44640);

            migrationBuilder.AddColumn<decimal>(
                name: "MaximumPurchaseQuantity",
                table: "seller_mvp_settings",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 1000000m);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AdminModeratedAtUtc",
                table: "products",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AdminModeratedByUserId",
                table: "products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AdminModerationReason",
                table: "products",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AdminModerationVersion",
                table: "products",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "AdminSaleBlocked",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "AdminVisibilityVersion",
                table: "categories",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "support_responses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerTicketId = table.Column<Guid>(type: "uuid", nullable: true),
                    SellerIssueId = table.Column<Guid>(type: "uuid", nullable: true),
                    AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Internal = table.Column<bool>(type: "boolean", nullable: false),
                    BodyCiphertext = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_support_responses", x => x.Id);
                    table.CheckConstraint("ck_support_response_target", "(\"CustomerTicketId\" IS NOT NULL)::int + (\"SellerIssueId\" IS NOT NULL)::int = 1");
                    table.ForeignKey(
                        name: "FK_support_responses_seller_support_issues_SellerIssueId",
                        column: x => x.SellerIssueId,
                        principalTable: "seller_support_issues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_support_responses_support_tickets_CustomerTicketId",
                        column: x => x.CustomerTicketId,
                        principalTable: "support_tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_support_responses_users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000001"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000002"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000003"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000004"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000005"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000006"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000007"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000008"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000009"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000010"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000011"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000012"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "categories",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000013"),
                column: "AdminVisibilityVersion",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "seller_mvp_settings",
                keyColumn: "Id",
                keyValue: new Guid("9ced2347-204e-4c71-862d-c99eb093fab0"),
                columns: new[] { "MaximumFulfillmentHours", "MaximumGroupMinutes", "MaximumPurchaseQuantity" },
                values: new object[] { 168, 44640, 1000000m });

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_mvp_limits",
                table: "seller_mvp_settings",
                sql: "\"MaximumPurchaseQuantity\">0 AND \"MaximumPurchaseQuantity\"<=1000000 AND \"MaximumGroupMinutes\" BETWEEN 1 AND 44640 AND \"MaximumFulfillmentHours\" BETWEEN 1 AND 168");

            migrationBuilder.CreateIndex(
                name: "IX_products_AdminModeratedByUserId",
                table: "products",
                column: "AdminModeratedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_product_moderation",
                table: "products",
                sql: "\"AdminModerationVersion\">=0");

            migrationBuilder.CreateIndex(
                name: "IX_support_responses_AuthorUserId",
                table: "support_responses",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_support_responses_CustomerTicketId_CreatedAtUtc",
                table: "support_responses",
                columns: new[] { "CustomerTicketId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_support_responses_SellerIssueId_CreatedAtUtc",
                table: "support_responses",
                columns: new[] { "SellerIssueId", "CreatedAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_products_users_AdminModeratedByUserId",
                table: "products",
                column: "AdminModeratedByUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                CREATE FUNCTION public.support_response_append_only() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $guard$
                BEGIN
                    RAISE EXCEPTION 'Support response history is append-only' USING ERRCODE='23514';
                END $guard$;
                CREATE TRIGGER support_response_append_only BEFORE UPDATE OR DELETE
                ON public.support_responses FOR EACH ROW EXECUTE FUNCTION public.support_response_append_only();
                CREATE FUNCTION public.admin_account_status_guard() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $guard$
                BEGIN
                    IF NEW."Status" IS DISTINCT FROM OLD."Status"
                       AND current_user <> pg_catalog.pg_get_userbyid((SELECT relowner FROM pg_catalog.pg_class WHERE oid='public.users'::regclass))
                       AND EXISTS(SELECT 1 FROM public.identity_user_roles WHERE "UserId"=OLD."Id" AND "RoleId"='00000000-0000-0000-0000-000000000003'::uuid)
                    THEN RAISE EXCEPTION 'Runtime cannot change administrator account status' USING ERRCODE='23514'; END IF;
                    RETURN NEW;
                END $guard$;
                CREATE TRIGGER admin_account_status_guard BEFORE UPDATE ON public.users
                FOR EACH ROW EXECUTE FUNCTION public.admin_account_status_guard();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
            => throw new NotSupportedException("Admin MVP migration is forward-only; preserve moderation and support history.");
    }
}
