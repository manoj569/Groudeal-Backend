-- Disposable integration-role proof only. Never an operator/production grant script.
SELECT set_config('groudeal.admin_mvp_test_role', :'test_role', false);
DO $policy$
DECLARE runtime_role text := current_setting('groudeal.admin_mvp_test_role');
BEGIN
 IF current_database() !~ '^groupbuy_test_[a-f0-9]{32}$' OR runtime_role !~ '^seller_mvp_runtime_[a-f0-9]{32}$'
 OR runtime_role=current_user OR NOT EXISTS(SELECT 1 FROM pg_roles WHERE rolname=runtime_role AND rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolbypassrls) THEN
   RAISE EXCEPTION 'Admin MVP grants are restricted to disposable fixtures';
 END IF;
 EXECUTE format('GRANT SELECT,INSERT ON support_responses TO %I',runtime_role);
 EXECUTE format('GRANT UPDATE ("Status","UpdatedAt") ON users TO %I',runtime_role);
 EXECUTE format('GRANT UPDATE ("IsActive","AdminVisibilityVersion") ON categories TO %I',runtime_role);
END $policy$;
