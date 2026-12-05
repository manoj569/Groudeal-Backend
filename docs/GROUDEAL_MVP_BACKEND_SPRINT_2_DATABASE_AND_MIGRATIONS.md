# Backend Sprint 2 database and migrations

Status: **PASSED for isolated Sprint 2 acceptance**, 3 December 2026 IST. Additive migrations were applied by DatabaseFixture on fresh disposable PostgreSQL 17 clusters across the retained attempts. Final accepted coverage is 70 integration cases with no outstanding failures. All test databases were dropped; nine owned stopped cluster data directories were removed. No production/protected resource was connected.

Migrations:
- `20261202183930_CommercialDemandFoundation`: ten commercial tables, default-off seller activation, verified-coordinate metadata, existing InstantOrder source/binding/preparation fields, restrictive FKs and unique/concurrency/check constraints. Existing rows default to InstantBuy; no amount/status backfill.
- `20261202184500_CommercialBindingGuards`: immutable request/pricing/quotation revisions and selections; deferred owner/current-revision/converted-order consistency; immutable source/accepted order identity; native slab boundaries; definition material immutability.

Slabs are stored as validated immutable JSON within a pricing revision instead of a separate eleventh table. No separate inventory reservation table, payment ledger, order engine, PostgreSQL extension or financial cascade deletion is introduced. Existing InventoryAvailability counts Demand-source direct rows once.

Migration Up is additive. Down is destructive to new commercial data and is not a financial rollback plan. Production application, roles/grants and rollback remain separately reviewed release activities. Old direct-order amount/status/identity preservation, source defaults, native negative owner/slab/source/immutability tests and EF model checks passed. Historical forward-only pickup migration was preserved; its old-schema upgrade uses synthetic compatible seed copying, not an unsafe downgrade. Production least-privilege role/grant deployment remains a separate review; no production grants were changed.


Generated SQL review: sprint2-up.sql is 29,724 characters, ten CREATE TABLE statements and zero destructive Up statements. Existing money/status columns and inventory formula were not rewritten. TRX and SQL evidence remain ignored/local; no production connection was used.


Pricing-history acceptance correction uses the existing immutable commercial_pricing_revisions table. No additional entity, migration, grant or data write is required. EF check remained clear after the added read DTO/query/route.

