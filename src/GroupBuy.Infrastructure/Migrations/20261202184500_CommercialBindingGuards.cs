using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GroupBuy.Infrastructure.Migrations;

[DbContext(typeof(MarketplaceDb))]
[Migration("20261202184500_CommercialBindingGuards")]
public sealed class CommercialBindingGuards : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE FUNCTION commercial_immutable_revision() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_revision_immutable'; END $$;
        CREATE TRIGGER commercial_demand_revision_immutable BEFORE UPDATE OR DELETE ON commercial_demand_revisions FOR EACH ROW EXECUTE FUNCTION commercial_immutable_revision();
        CREATE TRIGGER commercial_pricing_revision_immutable BEFORE UPDATE OR DELETE ON commercial_pricing_revisions FOR EACH ROW EXECUTE FUNCTION commercial_immutable_revision();
        CREATE TRIGGER commercial_quote_revision_immutable BEFORE UPDATE OR DELETE ON commercial_quotation_revisions FOR EACH ROW EXECUTE FUNCTION commercial_immutable_revision();
        CREATE TRIGGER commercial_selection_immutable BEFORE UPDATE OR DELETE ON commercial_selections FOR EACH ROW EXECUTE FUNCTION commercial_immutable_revision();

        CREATE FUNCTION commercial_cursor_guard() RETURNS trigger LANGUAGE plpgsql AS $$
        DECLARE valid boolean;
        BEGIN
          IF TG_TABLE_NAME='commercial_demands' THEN
            SELECT EXISTS(SELECT 1 FROM commercial_demand_revisions r JOIN commercial_demands h ON h."Id"=r."DemandId"
              WHERE h."Id"=NEW."Id" AND h."CurrentRevisionId"=r."Id" AND h."RevisionNumber"=r."Number") INTO valid;
          ELSIF TG_TABLE_NAME='commercial_pricing_rules' THEN
            SELECT EXISTS(SELECT 1 FROM commercial_pricing_revisions r JOIN commercial_pricing_rules h ON h."Id"=r."RuleId"
              WHERE h."Id"=NEW."Id" AND h."CurrentRevisionId"=r."Id" AND h."RevisionNumber"=r."Number") INTO valid;
          ELSE
            SELECT EXISTS(SELECT 1 FROM commercial_quotation_revisions r JOIN commercial_quotations h ON h."Id"=r."QuotationId"
              WHERE h."Id"=NEW."Id" AND h."CurrentRevisionId"=r."Id" AND h."RevisionNumber"=r."Number"
                AND r."DemandRevisionId"=h."DemandRevisionId" AND r."SellerId"=h."SellerId") INTO valid;
          END IF;
          IF NOT valid THEN RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_revision_cursor_mismatch'; END IF;
          RETURN NULL;
        END $$;
        CREATE CONSTRAINT TRIGGER commercial_demand_cursor AFTER INSERT OR UPDATE ON commercial_demands DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION commercial_cursor_guard();
        CREATE CONSTRAINT TRIGGER commercial_pricing_cursor AFTER INSERT OR UPDATE ON commercial_pricing_rules DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION commercial_cursor_guard();
        CREATE CONSTRAINT TRIGGER commercial_quote_cursor AFTER INSERT OR UPDATE ON commercial_quotations DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION commercial_cursor_guard();

        CREATE FUNCTION commercial_selection_guard() RETURNS trigger LANGUAGE plpgsql AS $$
        DECLARE target uuid; valid boolean;
        BEGIN
          IF TG_TABLE_NAME='instant_orders' THEN
            IF NEW."SourceKind"=0 THEN RETURN NULL; END IF; target:=NEW."Id";
          ELSE target:=NEW."InstantOrderId"; END IF;
          SELECT EXISTS(SELECT 1 FROM instant_orders o
            JOIN commercial_selections s ON s."InstantOrderId"=o."Id"
            JOIN commercial_demands d ON d."Id"=s."DemandId"
            JOIN commercial_quotation_revisions r ON r."Id"=s."QuotationRevisionId"
            JOIN commercial_quotations q ON q."Id"=r."QuotationId"
            JOIN commercial_availability_windows w ON w."Id"=r."AvailabilityWindowId"
            WHERE o."Id"=target AND o."SourceKind"=1 AND o."CustomerId"=s."CustomerId" AND o."SellerId"=s."SellerId"
              AND o."CommercialDemandId"=d."Id" AND d."CustomerId"=s."CustomerId" AND d."State"=2
              AND d."CurrentRevisionId"=s."DemandRevisionId" AND r."DemandRevisionId"=s."DemandRevisionId"
              AND o."QuotationRevisionId"=r."Id" AND q."CurrentRevisionId"=r."Id" AND q."State"=1
              AND q."SellerId"=s."SellerId" AND r."SellerId"=s."SellerId" AND q."VariantId"=o."ProductVariantId"
              AND q."LocationId"=o."SellerLocationId" AND w."SellerId"=s."SellerId" AND w."LocationId"=q."LocationId" AND w."VariantId"=q."VariantId"
              AND o."AvailabilityWindowId"=w."Id" AND o."Quantity"=r."Quantity"
              AND o."TotalAmount"*100=r."TotalMinor" AND o."UnitPriceSnapshot"*100=r."UnitPriceGrossMinor") INTO valid;
          IF NOT valid THEN RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_order_binding_mismatch'; END IF;
          RETURN NULL;
        END $$;
        CREATE CONSTRAINT TRIGGER commercial_order_binding AFTER INSERT OR UPDATE ON instant_orders DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION commercial_selection_guard();
        CREATE CONSTRAINT TRIGGER commercial_selection_binding AFTER INSERT ON commercial_selections DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION commercial_selection_guard();

        CREATE FUNCTION commercial_order_identity_guard() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
          IF OLD."SourceKind"=1 AND ROW(OLD."SourceKind",OLD."CommercialDemandId",OLD."QuotationRevisionId",OLD."AvailabilityWindowId",OLD."RequiredAtUtc",OLD."CustomerId",OLD."SellerId",OLD."ProductVariantId",OLD."SellerLocationId",OLD."Quantity",OLD."UnitPriceSnapshot",OLD."TotalAmount",OLD."ExpiresAtUtc")
            IS DISTINCT FROM ROW(NEW."SourceKind",NEW."CommercialDemandId",NEW."QuotationRevisionId",NEW."AvailabilityWindowId",NEW."RequiredAtUtc",NEW."CustomerId",NEW."SellerId",NEW."ProductVariantId",NEW."SellerLocationId",NEW."Quantity",NEW."UnitPriceSnapshot",NEW."TotalAmount",NEW."ExpiresAtUtc") THEN
            RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_order_identity_immutable'; END IF;
          IF OLD."SourceKind"=0 AND NEW."SourceKind"<>0 THEN RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_order_identity_immutable'; END IF;
          RETURN NEW;
        END $$;
        CREATE TRIGGER commercial_order_identity BEFORE UPDATE ON instant_orders FOR EACH ROW EXECUTE FUNCTION commercial_order_identity_guard();

        CREATE FUNCTION commercial_slab_guard() RETURNS trigger LANGUAGE plpgsql AS $$
        DECLARE slab jsonb; lower_bound numeric; upper_bound numeric; previous_end numeric:=0; amount numeric; unit integer;
        BEGIN
          IF jsonb_typeof(NEW."SlabsJson")<>'array' OR jsonb_array_length(NEW."SlabsJson") NOT BETWEEN 1 AND 30 THEN
            RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_invalid_slabs'; END IF;
          SELECT v."UnitOfMeasure" INTO unit FROM commercial_pricing_rules r JOIN product_variants v ON v."Id"=r."VariantId" WHERE r."Id"=NEW."RuleId";
          FOR slab IN SELECT value FROM jsonb_array_elements(NEW."SlabsJson") LOOP
            lower_bound:=(slab->>'minimumInclusive')::numeric; upper_bound:=(slab->>'maximumExclusive')::numeric; amount:=(slab->>'unitPriceMinor')::numeric;
            IF lower_bound IS NULL OR lower_bound<=0 OR lower_bound>1000000 OR lower_bound<>round(lower_bound,3)
              OR amount IS NULL OR amount<1 OR amount>9007199254740991 OR amount<>trunc(amount)
              OR previous_end IS NULL OR lower_bound<previous_end
              OR upper_bound IS NOT NULL AND (upper_bound<=lower_bound OR upper_bound>1000000 OR upper_bound<>round(upper_bound,3))
              OR unit IN (2,3) AND (lower_bound<>trunc(lower_bound) OR upper_bound IS NOT NULL AND upper_bound<>trunc(upper_bound)) THEN
              RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_invalid_slabs'; END IF;
            previous_end:=upper_bound;
          END LOOP;
          RETURN NEW;
        END $$;
        CREATE TRIGGER commercial_pricing_slabs BEFORE INSERT ON commercial_pricing_revisions FOR EACH ROW EXECUTE FUNCTION commercial_slab_guard();

        CREATE FUNCTION commercial_definition_guard() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
          IF (to_jsonb(OLD)-'IsActive'-'Version'-'UpdatedAt') IS DISTINCT FROM (to_jsonb(NEW)-'IsActive'-'Version'-'UpdatedAt') THEN
            RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='commercial_definition_immutable'; END IF;
          RETURN NEW;
        END $$;
        CREATE TRIGGER commercial_product_identity BEFORE UPDATE ON commercial_products FOR EACH ROW EXECUTE FUNCTION commercial_definition_guard();
        """);

    protected override void Down(MigrationBuilder m) => m.Sql("""
        DROP TRIGGER commercial_order_identity ON instant_orders;
        DROP FUNCTION commercial_order_identity_guard();
        DROP TRIGGER commercial_product_identity ON commercial_products;
        DROP FUNCTION commercial_definition_guard();
        DROP TRIGGER commercial_pricing_slabs ON commercial_pricing_revisions;
        DROP FUNCTION commercial_slab_guard();
        DROP TRIGGER commercial_selection_binding ON commercial_selections;
        DROP TRIGGER commercial_order_binding ON instant_orders;
        DROP FUNCTION commercial_selection_guard();
        DROP TRIGGER commercial_quote_cursor ON commercial_quotations;
        DROP TRIGGER commercial_pricing_cursor ON commercial_pricing_rules;
        DROP TRIGGER commercial_demand_cursor ON commercial_demands;
        DROP FUNCTION commercial_cursor_guard();
        DROP TRIGGER commercial_selection_immutable ON commercial_selections;
        DROP TRIGGER commercial_quote_revision_immutable ON commercial_quotation_revisions;
        DROP TRIGGER commercial_pricing_revision_immutable ON commercial_pricing_revisions;
        DROP TRIGGER commercial_demand_revision_immutable ON commercial_demand_revisions;
        DROP FUNCTION commercial_immutable_revision();
        """);
}
