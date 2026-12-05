using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GroupBuy.Infrastructure.Migrations;

[DbContext(typeof(MarketplaceDb))]
[Migration("20261203215000_SellerMvpIntegrity")]
public sealed class SellerMvpIntegrity:Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql("""
        CREATE FUNCTION seller_inventory_movement() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog AS $$
        DECLARE before_qty numeric; movement_kind text;
        BEGIN
          before_qty:=CASE WHEN TG_OP='INSERT' THEN 0 ELSE OLD."AvailableQuantity" END;
          IF TG_OP='INSERT' OR NEW."AvailableQuantity" IS DISTINCT FROM before_qty THEN
            movement_kind:=coalesce(nullif(current_setting('groudeal.inventory_kind',true),''),CASE WHEN TG_OP='INSERT' THEN 'OpeningBalance' ELSE 'LegacyAdjustmentOrFulfillment' END);
            INSERT INTO public.inventory_movements ("Id","SellerId","VariantId","ActorUserId","ReferenceId","Kind","BeforeQuantity","Delta","AfterQuantity","Version","CreatedAtUtc")
            VALUES(gen_random_uuid(),NEW."SellerId",NEW."ProductVariantId",nullif(current_setting('groudeal.inventory_actor',true),'')::uuid,nullif(current_setting('groudeal.inventory_reference',true),'')::uuid,movement_kind,before_qty,NEW."AvailableQuantity"-before_qty,NEW."AvailableQuantity",NEW."Version",clock_timestamp());
          END IF;
          RETURN NEW;
        END $$;
        INSERT INTO inventory_movements ("Id","SellerId","VariantId","ActorUserId","ReferenceId","Kind","BeforeQuantity","Delta","AfterQuantity","Version","CreatedAtUtc")
        SELECT gen_random_uuid(),"SellerId","ProductVariantId",NULL,"Id",'MigrationOpeningBalance',0,"AvailableQuantity","AvailableQuantity","Version",clock_timestamp() FROM inventory;
        CREATE TRIGGER seller_inventory_history AFTER INSERT OR UPDATE OF "AvailableQuantity" ON inventory FOR EACH ROW EXECUTE FUNCTION seller_inventory_movement();
        CREATE TRIGGER seller_inventory_history_immutable BEFORE UPDATE OR DELETE ON inventory_movements FOR EACH ROW EXECUTE FUNCTION commercial_immutable_revision();
        CREATE TRIGGER seller_counter_receipt_immutable BEFORE UPDATE OR DELETE ON seller_counter_receipts FOR EACH ROW EXECUTE FUNCTION commercial_immutable_revision();
        CREATE UNIQUE INDEX seller_counter_upi_reference ON seller_counter_receipts("SellerId","PaymentReference") WHERE "Evidence"=2 AND "PaymentReference" IS NOT NULL;
        ALTER TABLE group_buy_campaigns ADD CONSTRAINT ck_mvp_fixed_campaign CHECK(NOT "SellerMvpFixedPrice" OR ("UsesTierPricing" AND "SellerMvpFulfillByUtc" IS NOT NULL AND "SellerMvpFulfillByUtc">"ExpiresAtUtc"));
        ALTER TABLE seller_mvp_shops ADD CONSTRAINT ck_mvp_open_dates CHECK(NOT "IsOpen" OR ("OpenFromUtc" IS NOT NULL AND "OpenUntilUtc" IS NOT NULL AND "OpenUntilUtc">"OpenFromUtc"));
        ALTER TABLE seller_activations ADD CONSTRAINT ck_mvp_active_dates CHECK("State"<>1 OR ("VerifiedAtUtc" IS NOT NULL AND "StartsAtUtc" IS NOT NULL AND "EndsAtUtc" IS NOT NULL AND "EndsAtUtc">"StartsAtUtc"));
        ALTER TABLE seller_activations ADD CONSTRAINT ck_mvp_activation_source CHECK(("Source"=0 AND "AmountMinor">0) OR ("Source" IN (1,2) AND "AmountMinor"=0));
        CREATE UNIQUE INDEX seller_activation_one_trial ON seller_activations("SellerId") WHERE "Source"=1;
        CREATE FUNCTION seller_counter_binding() RETURNS trigger LANGUAGE plpgsql AS $$
        DECLARE target uuid;
        BEGIN
          IF TG_TABLE_NAME='payment_orders' THEN target:=NEW."Id";
          ELSIF TG_TABLE_NAME='seller_counter_receipts' THEN target:=NEW."PaymentOrderId";
          ELSE target:=NULL; END IF;
          IF target IS NOT NULL AND EXISTS(SELECT 1 FROM payment_orders o WHERE o."Id"=target AND o."CustomerId" IS NULL) AND NOT EXISTS(
            SELECT 1 FROM seller_counter_receipts r JOIN payment_orders o ON o."Id"=r."PaymentOrderId" JOIN group_buy_campaigns c ON c."Id"=o."CampaignId"
            JOIN group_buy_reservations v ON v."Id"=o."ReservationId"
            WHERE o."Id"=target AND c."SellerMvpFixedPrice" AND r."CampaignId"=c."Id" AND r."SellerId"=c."SellerId" AND r."VariantId"=c."ProductVariantId"
            AND r."CustomerId" IS NULL AND r."Quantity"=o."Quantity" AND r."AmountMinor"=o."MaximumAmountMinor" AND r."UnitPriceMinor"=o."MaximumUnitPrice"*100
            AND o."CapturedAtUtc" IS NOT NULL AND o."FulfillmentMode"=0 AND v."CustomerUserId" IS NULL AND v."CampaignId"=c."Id" AND v."Quantity"=o."Quantity"
            AND ((r."Evidence"=1 AND o."Provider"='seller_cash') OR (r."Evidence"=2 AND o."Provider"='seller_upi' AND r."PaymentReference" IS NOT NULL))) THEN
            RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='seller_counter_binding_required';
          END IF;
          RETURN NEW;
        END $$;
        CREATE CONSTRAINT TRIGGER seller_guest_payment_binding AFTER INSERT OR UPDATE ON payment_orders DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION seller_counter_binding();
        CREATE CONSTRAINT TRIGGER seller_counter_payment_binding AFTER INSERT ON seller_counter_receipts DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION seller_counter_binding();
        CREATE FUNCTION seller_activation_identity() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
          IF ROW(OLD."SellerId",OLD."RequestedByUserId",OLD."Source",OLD."AmountMinor",OLD."DurationMinutes",OLD."PaymentExpiresAtUtc",OLD."CreatedAt") IS DISTINCT FROM
             ROW(NEW."SellerId",NEW."RequestedByUserId",NEW."Source",NEW."AmountMinor",NEW."DurationMinutes",NEW."PaymentExpiresAtUtc",NEW."CreatedAt") OR
             (OLD."VerifiedAtUtc" IS NOT NULL AND ROW(OLD."VerifiedAtUtc",OLD."StartsAtUtc",OLD."EndsAtUtc") IS DISTINCT FROM ROW(NEW."VerifiedAtUtc",NEW."StartsAtUtc",NEW."EndsAtUtc")) THEN
            RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='seller_activation_identity_immutable'; END IF;
          RETURN NEW;
        END $$;
        CREATE TRIGGER seller_activation_immutable_terms BEFORE UPDATE ON seller_activations FOR EACH ROW EXECUTE FUNCTION seller_activation_identity();
        DO $$ BEGIN
          EXECUTE replace(pg_get_functiondef('commercial_slab_guard()'::regprocedure),'unit IN (2,3)','unit IN (2,3,6,7)');
        END $$;
        CREATE FUNCTION seller_guest_reservation_guard() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
          IF NEW."CustomerUserId" IS NULL AND NOT EXISTS(SELECT 1 FROM payment_orders o JOIN seller_counter_receipts r ON r."PaymentOrderId"=o."Id" WHERE o."ReservationId"=NEW."Id" AND o."CustomerId" IS NULL AND r."Evidence" IN (1,2)) THEN
            RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='seller_guest_reservation_requires_receipt'; END IF;
          RETURN NEW;
        END $$;
        CREATE CONSTRAINT TRIGGER seller_guest_reservation AFTER INSERT OR UPDATE ON group_buy_reservations DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION seller_guest_reservation_guard();
        """);
    protected override void Down(MigrationBuilder migrationBuilder)=>throw new NotSupportedException("Seller MVP receipt, guest payment and inventory history require a reviewed forward migration.");
}
