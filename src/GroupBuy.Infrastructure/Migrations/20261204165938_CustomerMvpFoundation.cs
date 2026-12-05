using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupBuy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CustomerMvpFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrderId",
                table: "support_tickets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrderSource",
                table: "support_tickets",
                type: "character varying(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerCreatedByUserId",
                table: "group_buy_campaigns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SellerMvpOfferId",
                table: "group_buy_campaigns",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "customer_mvp_preferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    PreferredLanguage = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    LocationCiphertext = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_mvp_preferences", x => x.Id);
                    table.CheckConstraint("ck_customer_mvp_preference", "\"Version\">0 AND length(\"PreferredLanguage\") BETWEEN 2 AND 12");
                    table.ForeignKey(
                        name: "FK_customer_mvp_preferences_users_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_support_order",
                table: "support_tickets",
                sql: "(\"OrderId\" IS NULL AND \"OrderSource\" IS NULL) OR (\"OrderId\" IS NOT NULL AND \"OrderSource\" IS NOT NULL AND \"OrderSource\" IN ('GroupBuy','InstantBuy','Demand','LegacyReservation'))");

            migrationBuilder.CreateIndex(
                name: "IX_group_buy_campaigns_CustomerCreatedByUserId_SellerMvpOfferI~",
                table: "group_buy_campaigns",
                columns: new[] { "CustomerCreatedByUserId", "SellerMvpOfferId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_group_buy_campaigns_SellerMvpOfferId",
                table: "group_buy_campaigns",
                column: "SellerMvpOfferId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_group_origin",
                table: "group_buy_campaigns",
                sql: "(\"SellerMvpOfferId\" IS NULL AND \"CustomerCreatedByUserId\" IS NULL) OR (\"SellerMvpOfferId\" IS NOT NULL AND \"CustomerCreatedByUserId\" IS NOT NULL AND \"SellerMvpFixedPrice\" AND \"SellerMvpOfferId\"<>\"Id\")");

            migrationBuilder.CreateIndex(
                name: "IX_customer_mvp_preferences_CustomerId",
                table: "customer_mvp_preferences",
                column: "CustomerId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_group_buy_campaigns_group_buy_campaigns_SellerMvpOfferId",
                table: "group_buy_campaigns",
                column: "SellerMvpOfferId",
                principalTable: "group_buy_campaigns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_group_buy_campaigns_users_CustomerCreatedByUserId",
                table: "group_buy_campaigns",
                column: "CustomerCreatedByUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                CREATE FUNCTION public.customer_mvp_group_origin_guard() RETURNS trigger LANGUAGE plpgsql SET search_path=pg_catalog AS $$
                DECLARE offer public.group_buy_campaigns%ROWTYPE;
                BEGIN
                  IF TG_OP='UPDATE' THEN
                    IF NEW."SellerMvpOfferId" IS DISTINCT FROM OLD."SellerMvpOfferId" OR NEW."CustomerCreatedByUserId" IS DISTINCT FROM OLD."CustomerCreatedByUserId" THEN
                      RAISE EXCEPTION 'Customer group provenance is immutable' USING ERRCODE='23514';
                    END IF;
                    RETURN NEW;
                  END IF;
                  IF NEW."SellerMvpOfferId" IS NULL THEN RETURN NEW; END IF;
                  SELECT * INTO offer FROM public.group_buy_campaigns WHERE "Id"=NEW."SellerMvpOfferId";
                  IF NOT FOUND OR NOT offer."SellerMvpFixedPrice" OR offer."SellerMvpOfferId" IS NOT NULL OR
                     ROW(NEW."SellerId",NEW."ProductVariantId",NEW."SellerLocationId",NEW."GroupUnitPrice",NEW."TargetQuantity",NEW."ExpiresAtUtc",NEW."SellerMvpFulfillByUtc") IS DISTINCT FROM
                     ROW(offer."SellerId",offer."ProductVariantId",offer."SellerLocationId",offer."GroupUnitPrice",offer."TargetQuantity",offer."ExpiresAtUtc",offer."SellerMvpFulfillByUtc") THEN
                    RAISE EXCEPTION 'Customer group must copy authorized seller terms' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE TRIGGER customer_mvp_group_origin BEFORE INSERT OR UPDATE ON public.group_buy_campaigns FOR EACH ROW EXECUTE FUNCTION public.customer_mvp_group_origin_guard();
                CREATE FUNCTION public.customer_mvp_support_owner_guard() RETURNS trigger LANGUAGE plpgsql SET search_path=pg_catalog AS $$
                BEGIN
                  IF NEW."OrderId" IS NULL THEN RETURN NEW; END IF;
                  IF (NEW."OrderSource"='GroupBuy' AND EXISTS(SELECT 1 FROM public.payment_orders WHERE "Id"=NEW."OrderId" AND "CustomerId"=NEW."CustomerId")) OR
                     (NEW."OrderSource"='LegacyReservation' AND EXISTS(SELECT 1 FROM public.group_buy_reservations WHERE "Id"=NEW."OrderId" AND "CustomerUserId"=NEW."CustomerId")) OR
                     (NEW."OrderSource" IN ('InstantBuy','Demand') AND EXISTS(SELECT 1 FROM public.instant_orders WHERE "Id"=NEW."OrderId" AND "CustomerId"=NEW."CustomerId" AND "SourceKind"=CASE WHEN NEW."OrderSource"='Demand' THEN 1 ELSE 0 END)) THEN RETURN NEW; END IF;
                  RAISE EXCEPTION 'Support order must belong to customer' USING ERRCODE='23514';
                END $$;
                CREATE TRIGGER customer_mvp_support_owner BEFORE INSERT OR UPDATE ON public.support_tickets FOR EACH ROW EXECUTE FUNCTION public.customer_mvp_support_owner_guard();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => throw new NotSupportedException("Customer history and preferences require a reviewed forward migration.");
    }
}
