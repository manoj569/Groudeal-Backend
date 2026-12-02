# Screens 21–30 deployment requirements

No deployment, production SQL execution, permission change, live PhonePe transaction, commit or push was performed.

Current readiness verdict is **NO-GO FOR PHASE 3 FRONTEND INTEGRATION** pending a clean final full regression run. The 517-case invocation had two setup cancellations; final focused 37/37 and model checks passed after test-only host cleanup. Do not interpret that focused result as a release approval.

## Schema and permissions

Review `docs/screens21-30-instant-pickup.sql`, generated offline from `20261128121142_AddCatalogImages` to `20261130155328_AddInstantPickupPass`. It adds only eight instant_orders columns and the migration history entry. No table/PK/FK replacement, data backfill or index is required. Migration defaults preserve existing rows. ReadyAtUtc is null where no genuine readiness record exists. Preserve a tested backup/recovery path; Down intentionally refuses destructive removal of pickup security/history.

Normal runtime already needs SELECT/INSERT/UPDATE on instant_orders, SELECT on products/product_variants/sellers/seller_locations/users/payment/refund mappings, SELECT/UPDATE on inventories, SELECT/INSERT/UPDATE on internal_notifications, and audit INSERT with existing audit restrictions. Existing table-level grants cover new columns. Environments using column-level grants must review and add the eight columns through their controlled privilege process. No new table/sequence/role or runtime DDL permission. Migrator credentials must remain separate from runtime. Restricted first-ten read-only verifier permissions must not be expanded as a shortcut.

## Configuration and providers

- Keep existing JWT issuer/audience/signing-key and current-role checks; provision the key securely, never through source. Group code hashing is unchanged. Rotating the signing key invalidates outstanding backup codes as well as JWTs; reauthenticate/regenerate after cooldown.
- Preserve persistent encrypted Data Protection keys, production PostgreSQL TLS/least privilege, origin allowlist and forwarded-header contract.
- No new app setting is required for pickup. Existing `pickup` rate policy and persistent attempt fields are used. Review distributed HTTP throttling before horizontal scale; database attempts/locks remain authoritative.
- Commerce/PhonePe checkout flags remain deployment decisions. Do not enable live payments for integration testing. Hosted UAT verification requires authorized client/merchant configuration, exact approved HTTPS return routes and webhook connectivity. Existing isolated simulator does not prove hosted redirects/provider acceptance.
- Production delivery service areas remain intentionally unconfigured. This phase adds pickup only for instant orders. It introduces no PIN, coordinates, locality, delivery fee, driver or service entitlement policy.
- Proxy/APM/analytics must not record pickup POST bodies or secret responses. Clients must avoid local/session storage, URLs, service-worker caches and analytics for pickup material. Use HTTPS for real environments.
- In-app notifications are persisted database rows. Push/SMS/email delivery and real OTP messages are not configured or claimed.

## Safe sequence after separate deployment authorization

1. Review final source, test evidence, migration SQL, privileges and frontend contract. Resolve any validation blocker before release.
2. Verify target identity, backup/recovery and controlled migrator/runtime separation. Approve migration and privilege actions separately under the existing release process.
3. Apply additive migration through the approved migrator, then verify EF history and required runtime permissions. Do not run tests against production.
4. Deploy the reviewed backend with existing configuration and payment/service-area flags unchanged. Verify owned order reads and no-store headers using an authorized nonproduction environment first.
5. Integrate Phase 3 frontend against the documented contracts. Run customer/seller pickup, wrong-owner and response-loss/replay acceptance tests with disposable data.
6. Separately perform authorized hosted PhonePe sandbox initiation/return/reconciliation and external identity-provider tests. Production activation remains a distinct founder/operator decision.

Application rollback may retain the additive columns and security history. Do not execute a destructive schema downgrade; review any exceptional recovery plan separately.

## Founder decisions outside this implementation

Paid instant cancellation/refund eligibility, deadlines and reason choices; support order association/replies; synchronized wishlist/account deletion/password workflows; combined global order history; optional external notification delivery. Existing commission defaults and financial calculations remain unchanged.
