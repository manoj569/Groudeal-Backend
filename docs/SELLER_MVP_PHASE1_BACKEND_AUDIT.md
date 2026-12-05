# Seller MVP Phase 1 backend audit and implementation sequence

Audit checkpoint 4 December 2026 IST, before Seller MVP source edits. Existing uncommitted Sprint 1/Sprint 2 development is preserved in a new ignored seller-mvp baseline manifest. No AGENTS.md was found in the repository/known ancestors. No frontend implementation is authorized.

## 1. Existing seller inventory
Seller registration/profile/private reads, verification/suspension/admin MFA, owned products/status, variants, instant prices, inventory versioning, images, storefront links, seller campaigns/orders/pickups and zero commission already exist. Commercial demand/rules/immutable quotations and capacity are retained. Their new-acquisition surfaces will be disabled in Seller MVP mode, not deleted.

## 2. Reusable modules
Marketplace partials and MarketplaceDb; Identity/account/role admission; seller-first locks; InventoryAvailability; existing campaign/tier PaymentOrder + Reservation + Refund + OrderFulfillment; InstantOrder; opaque pickup pass/HMAC/attempt limits; PhonePe mapping/inbox/lease/reconciliation; internal notifications/audit; discovery, image and admin infrastructure.

## 3. Backend architecture
.NET 10 modular monolith/minimal APIs, EF Core/Npgsql, existing direct and group payment identities. No new independent group/order/payment engine. New offline evidence and seller subscription records are distinct business purposes, linked into existing order/provider infrastructure. Guests require nullable real-customer references and explicit guest receipt ownership, never synthetic customer accounts.

## 4. Frontend boundary
Existing mobile-first React seller/storefront clients and Sprint 2 contracts remain untouched. Backend supplies capabilities, typed contracts and truthful data for Home/Products/Orders/My Shop, subscription, history, QR payload and sharing. Browser/UI/accessibility implementation is excluded; those remain combined acceptance dependencies.

## 5. Database
Existing users/sellers/locations/products/variants/inventories/campaigns/price tiers/reservations/payment orders/refunds/fulfillments/instant orders/PhonePe mappings/commercial revisions are reused. Additive schema needed for seller shop settings, activation/policy/history, centralized flags, inventory movements, counter receipt/guest identity, seller support issues and existing-row source metadata. Existing ordinal values and old rows must retain their meanings. Migrations only on disposable PostgreSQL; protected Sprint 5.1/production resources excluded.

## 6. Flags
Existing Pilot, Commerce, PhonePe, Media and CommercialDemand flags are preserved. SellerMvp mode is opt-in. Within that mode simple seller acquisition capabilities default enabled; advanced demand/community/quotations/tiers/capacity/monitoring and delivery default disabled. Owner history, paid fulfillment, cancellation/refund/reconciliation remain reachable. Flags require server enforcement on direct APIs and discovery, with MFA-admin audit for changes.

## 7. Existing contracts
Existing /seller/profile, /seller/products, /seller/inventory, /seller/group-buys, /instant-orders, group quote/checkout, /mvp payment/fulfillment and admin APIs remain. New seller-mvp APIs fill gaps rather than duplicate payment/pickup rails. Existing storefront /store/{sellerId} link identity is permanent; backend QR payloads target that route.

## 8. Missing functionality
Daily activation/trial/promo/config/history/receipt/provider purpose; progressive fixed/mobile shop metadata/open hours; variable minimum/increment/private cost/publication metadata; fixed-price threshold groups exceeding minimum; concurrent groups; real guest/walk-in and mixed-party commitments with explicit payment evidence; ordinary offline sales; movement history; simple sales summary/support; positive delivery integration capability contracts.

## 9. Defects/conflicts identified
Legacy campaign TargetQuantity is a hard allocated capacity, conflicting with new minimum-threshold groups. Current paid group confirmation is deferred and bounded by target. Existing public discovery lacks daily entitlement/open checks. Retail-only eligibility conflicts with universal approved sellers. Guest transactions cannot truthfully use mandatory customer IDs. Reusing seller-recorded cash as gateway verification would be incorrect. Historical/paid operations must not depend on acquisition visibility after activation expiry.

## 10. Security/financial controls
Owner-scoped queries; MFA admin policy; explicit immutable terms, server amounts/units; seller-first transaction locks and persisted idempotency; no fake users/participants; cash/UPI explicitly seller-recorded, distinct from verified gateway capture; failed local-payment groups require auditable actual-return confirmation, no invented automatic money movement. Public payloads omit costs/bank/private customer data. No live payment/payout/production changes.

## 11. Migration requirements
Additive tables/columns, nullable real-customer references only for explicit guest source with binding checks, restrictive FKs, unique source/payment/intent identities, version/check constraints and immutable movement/receipt history. Existing fixed ordinal units retain their values; add supported measures explicitly. SQL review, isolated upgrade, negative constraints and concurrency tests required.

## 12. Minimal implementation sequence
1. Central flags and acquisition/completion separation.
2. Progressive shop/verification/open/location metadata.
3. Configurable 10000-paise/24-hour activation, trial/promo, verified payment purpose and history.
4. Private cost, measurement/increment and product lifecycle metadata.
5. Existing tier campaign adapted to a single fixed price, minimum not maximum, dynamic shared stock and immediate guarded finalization.
6. Explicit real guest/cash/UPI participation using existing group orders, reservations and fulfillment.
7. Existing direct offline order completion and authoritative inventory movement history.
8. Owned order/receipt/support/summary and pickup/delivery contracts; delivery stays fail closed until operational.
9. No frontend UI work.
10. Focused then complete backend tests, model/security/preservation/cleanup checks; UI/browser gates reported separately.
11. Production readiness assessment with unresolved external provider/legal/operational gates explicit.

Founder confirmed 24 hours from verified activation, configurable by MFA-authorized admin. No automatic renewal. Walk-in threshold commitment policy: tentative entries do not hold stock/count; only explicit actual seller-recorded collected cash/UPI or backend-verified gateway capture counts as paid committed quantity. Unpaid online holds reserve stock but never confirm the group. This is not a claim that seller-recorded payments are bank/gateway verified. Group failure queues the appropriate recorded refund obligation; no silent price increase.

Implementation is authorized and continues after this audit. No completion is claimed at this checkpoint.
