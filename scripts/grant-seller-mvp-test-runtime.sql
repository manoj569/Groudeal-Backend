-- ISOLATED TEST DATABASE ONLY. Not a production grant script.
-- Extends the existing test-applied runtime template for Seller MVP validation.
SELECT set_config('groudeal.seller_mvp_test_role', :'test_role', false);
DO $policy$
DECLARE runtime_role text:=current_setting('groudeal.seller_mvp_test_role');
BEGIN
 IF current_database() !~ '^groupbuy_test_[0-9a-f]{32}$' OR runtime_role !~ '^seller_mvp_runtime_[0-9a-f]{32}$'
 OR NOT EXISTS(SELECT 1 FROM pg_roles WHERE rolname=runtime_role AND rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolbypassrls)
 OR runtime_role=current_user THEN RAISE EXCEPTION 'Seller MVP runtime proof requires an explicitly disposable test database and role'; END IF;
 EXECUTE format('GRANT SELECT ON seller_mvp_shops,seller_mvp_settings,seller_mvp_features,seller_activations,seller_variant_policies,inventory_movements,seller_counter_receipts,seller_support_issues,commercial_command_receipts TO %I',runtime_role);
 EXECUTE format('GRANT INSERT,UPDATE ON seller_mvp_shops,seller_mvp_settings,seller_mvp_features,seller_activations,seller_variant_policies,seller_support_issues TO %I',runtime_role);
 EXECUTE format('GRANT INSERT ON seller_counter_receipts,commercial_command_receipts TO %I',runtime_role);
 -- Movement rows are produced only by the schema-qualified stock trigger.
 EXECUTE format('REVOKE INSERT,UPDATE,DELETE ON inventory_movements FROM %I',runtime_role);
 EXECUTE format('REVOKE UPDATE,DELETE ON seller_counter_receipts,commercial_command_receipts FROM %I',runtime_role);
END $policy$;
