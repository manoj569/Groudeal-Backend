# First 10 screens — repository audit, 2026-11-28

Audit completed before application changes. Branch `feature/physical-market`, .NET/EF Core 10.0.14. Existing uncommitted changes: Program.cs, DiscoveryQueries.cs, DiscoveryService.cs and new ReadOnlyVerification.cs; preserve all. No AGENTS.md found in repository or parent workspace directories.

| Screen/capability | Classification before implementation | Reuse and gap |
|---|---|---|
| 01 location | EXISTING | DiscoveryAreas.Resolve and GET discovery/service-area validate PIN, configured areas, selection-required, unsupported and fail-closed 503. No new location API. |
| 02 home | PARTIAL | DiscoveryService.Home already returns location/categories/three bounded deal sections/popular demands. Buy Now and seller discovery missing; use separate paginated APIs rather than inflate home. Promotional banner approval/storage does not exist: omit this optional feature. |
| 03 deal listings | PARTIAL | Three discovery rankings reuse DealRows/Cards and paid-quantity semantics. Missing seller/variant IDs, units, image, capacity, search/price controls. GroupDeals listing also exists; do not duplicate it. |
| 04 deal detail | PARTIAL | GET group-buys/{id}/deal has tiers, progress, capacity, fulfillment, pickup, join reasons and optional participation. Missing images, variant/seller IDs, product description, quantity bounds and reference price. Reuse existing checkout eligibility; do not execute payments. |
| 05 Buy Now | MISSING public listing | Existing InstantOffer, SetInstantPrice, InstantOrders and FreeInventory subtract campaign commitments plus pending/unexpired, paid and ready instant orders. Add discovery projection using the same calculation. Checkout activation remains independent. |
| 06 categories | PARTIAL | GET categories and categories/{slug}, category seed/parent/sort/active configuration already exist. Discovery categories report only locally discoverable content. Add metadata without renaming fields; no new catalogue. |
| 07 category products | PARTIAL | GET categories/{slug}/discovery returns category, children, deals and demands. Add instant products and shared filters. |
| 08 search | PARTIAL | SQL-normalized bounded query, categories/products/deals/demands, deterministic suggestions, explicit authenticated demand handoff already exist. Add instant offers and local sellers through shared queries. |
| 09 local sellers | PARTIAL | GET sellers exposes approved retailers but lacks location/query/category filtering and owner-account eligibility. Extend existing route with shared discovery; no parallel seller registry. |
| 10 storefront | PARTIAL | GET storefronts/{sellerId} reuses PublicCatalog and variants. Add owner/location eligibility, discovery filters, instant products/deals/categories and images while preserving old fields. |
| Image management | MISSING | No image entities, blob provider or upload endpoints found. Add bounded metadata-only table, provider abstraction and explicitly enabled development-only file provider; production storage remains BLOCKED pending provider configuration/approval. |
| Production verification of new schema | BLOCKED | Existing verifier role and schema permissions must not be changed. Retain existing GET-only loopback host, read-only sessions, disabled deal discovery/workers/payments/readiness. New discovery requiring media/instant-order tables is unavailable in this mode. |

## Architecture and safety findings

- Domain stores sellers, trade classification, public locations, active categories/variants/products, campaign quantities, inventory and instant orders. PublicCatalog already excludes wholesalers/unapproved/inactive sellers; discovery adds active owner, parent category and local pickup checks.
- Existing `FreeInventory` = inventory available - all campaign commitments - instant commitments. Preserve this financial rule and extract its query once for public listing reuse. No new inventory/order/payment system.
- Campaign discovery counts only captured, active, nonrefunded qualifying reservations. Reserved quantity, stock committed quantity and unique customers are distinct. Keep existing progress semantics and explicitly expose capacity rather than invent membership counts.
- Group detail, reservations, My Orders, fulfillment, refunds and PhonePe checkout/status/webhook/reconciliation services already exist. Commission defaults exist in SellerCommerceService; they conflict with the stated future zero-commission direction but are outside authorization to change. Leave financial calculations unchanged and disclose the discrepancy.
- Existing authentication verifies active accounts/token versions; Seller/Admin policies and MFA remain. New media mutations must use these policies and owner checks; public DTOs never expose contact/identity/bank fields.
- EF configuration/migration history already includes instant pricing/orders, retailer classification and PhonePe links. Add only image metadata; retain supported framework, precision, existing indexes, no speculative catalogue index.
- Existing tests use DatabaseFixture with loopback-only connection validation, protected-port/database exclusions and fresh generated databases. Native isolated PostgreSQL binaries are available under ignored `.local/audit-postgres/pgsql/bin`; use a new owned cluster only. No calls to the running production-connected verification host are needed.
- Production Neon, its roles/grants and all protected Sprint 5.1 infrastructure remain untouched. No migrations run against production, no live HTTP payment requests, no background payment activation, no frontend changes, no commit/push/deploy.

## Implementation sequence

B: shared eligibility and inventory query; C: metadata/media foundation; D: additive discovery filters/fields; E: detail and instant discovery; F: extend sellers/storefront; G: populated isolated tests, full unit/build, migration SQL/model review, security and handoff. No external credentials or service-area configuration will be introduced.
