# Groudeal MVP Phase 1 master backend requirements audit

Audit date: 2026-12-02 (Asia/Calcutta). Branch feature/physical-market; commit 0be9194246cba2af923013515b3108023010c3f1; initial working tree clean. Origin matches github.com/manoj569/Groudeal-Backend. Static audit/planning only: no build/test rerun, DB connection, migration generation/execution, worker start, frontend edit, production/config change, commit, push or deployment. Only the eight named Markdown reports are deliverables.

EXISTING means mapped in source, not deployed/provider-approved. PROPOSED means unimplemented planning. Source links refer to this frozen baseline. Historical passes are not new qualification. Full 521-case gate remains deferred: 357 passed, one setup/registration failure spanning Windows sleep, 163 incomplete. Never classified passed.

## Executive conclusion

Coverage: 740 requirement/invariant rows, 212 route/mode records (200 outside the separate read-only verifier, including conditional/framework routes), all 65 screens, 30 edge scenarios and 24 migration pairs. Five defective requirement rows correspond to three unique source conflicts; repeated security/catalogue or seller/admin dimensions are not additional bugs.

The modular backend provides a substantial Group Buy and one-product Instant Buy foundation. It is not the revised three-model marketplace: community demand is not commercial seller quotation purchasing; marketplace settlements and tracked Share & Save are missing. Preserve current infrastructure and close gaps additively.

Audit complete means ready for founder roadmap review, not backend MVP/release complete. Missing mandatory features, clean all-521 regression and external provider/legal/operational approvals remain blockers. No implementation begins from this report.

## Architecture and reusable execution paths

SDK pinned 10.0.403; six net10.0 projects: API/Application/Domain/Infrastructure/unit/integration. Modular monolith, scoped Marketplace/Discovery/identity/profile services, one MarketplaceDb/Identity database. ASP.NET/EF 10.0.14; Npgsql EF 10.0.3; FluentValidation 11.11.0; Serilog.AspNetCore 10.0.0; JWT 8.12.1; xUnit 2.9.2; VSTest 17.12.0; Testcontainers 4.16.0; SSH.NET 2026.0.0. [global.json:1](../global.json#L1); [Directory.Build.props:1](../Directory.Build.props#L1); [src/GroupBuy.API/GroupBuy.API.csproj:1](../src/GroupBuy.API/GroupBuy.API.csproj#L1); [src/GroupBuy.API/Program.cs:36](../src/GroupBuy.API/Program.cs#L36).

Reuse seller-owned catalogue/variants, shared InventoryAvailability, seller-first row/advisory locks, existing campaign PaymentOrder and direct InstantOrder identities, quote protection/fingerprint/recovery, PhonePe inbox/mappings/verified reconcile/refunds, transactional notification/audit rows, group/instant pass protection, admin-only founder delivery and persisted pilot_jobs leases/backoff/versioned retries. JWT validates current account/role/token version; Admin requires MFA. Reuse encrypted addresses/DP keys, no-store, explicit CORS, safe logs and throttles. HTTP limit counters are per process; persisted attempts/locks remain authoritative.

Free stock = physical available minus campaign allocation minus live pending/paid/ready instant commitments. Campaign submission allocates target quantity; pending financial holds consume campaign capacity but are not paid progress and must not subtract shared stock twice. [src/GroupBuy.Infrastructure/InventoryAvailability.cs:10](../src/GroupBuy.Infrastructure/InventoryAvailability.cs#L10); [src/GroupBuy.Infrastructure/Marketplace.cs:154](../src/GroupBuy.Infrastructure/Marketplace.cs#L154); [src/GroupBuy.Infrastructure/Marketplace.Checkout.cs:85](../src/GroupBuy.Infrastructure/Marketplace.Checkout.cs#L85).

Current community canonical matching uses category/product/title/area, not a commercial specification/seller/deadline compatibility key. Private requirements and selected-price commitments must not be merged merely because a public demand title matches. See [DiscoveryDemandService.Match](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L79).

Smallest demand bridge: add SourceKind and selected DemandQuoteId to the existing instant aggregate, snapshot authorized quote/rule/amount and revalidate under existing stock locks. No parallel order/payment/pass system, and never invent CampaignId to force direct demand into campaign-bound PaymentOrder.

If approved, single-seller cart adds lines under the existing instant header, one-line historical backfill, one existing provider mapping, atomic sorted-variant holds and no header/line double counting. Preserve old one-line clients. Cross-seller checkout/fund allocation is separate approval.

Legacy non-financial reservation/offline pickup, financial /mvp and modern group checkout routes coexist; keep compatibility and semantics clear. Group/instant histories and counts are separate, not a seller ledger. Retailer/Wholesaler are current trade types; wholesale transactions explicitly disabled. Distributor/manufacturer operations absent. Preserve existing out-of-MVP service/membership/wholesale code; no new paid memberships.

## Critical gaps and confirmed conflicts

1. P0: commercial Create Demand is absent end to end: private draft/time/radius/budget/preferences, seller-authorized slabs, competing automatic/manual quotes, revision/expiry/compare/select and order conversion. Existing free demand explicitly does not guarantee fulfillment. [src/GroupBuy.Application/DemandContracts.cs:18](../src/GroupBuy.Application/DemandContracts.cs#L18); [src/GroupBuy.Infrastructure/DiscoveryDemandService.cs:9](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L9).
2. P0: no seller bank verification, payable ledger, settlement/items/payout/reconciliation or fulfillment eligibility processor. Collection/refunds do not prove marketplace fund-flow approval.
3. P0 zero-commission conflict: [src/GroupBuy.Infrastructure/SellerCommerceService.cs:25](../src/GroupBuy.Infrastructure/SellerCommerceService.cs#L25) exposes fallback 2%/3% retail instant/group and 0.5%/1% wholesale. Conflicts with approved 0%. This proves metadata/default conflict, NOT actual deduction from captured money.
4. P1 media contradiction: [src/GroupBuy.API/Program.cs:30](../src/GroupBuy.API/Program.cs#L30) sets 64 KiB globally while [src/GroupBuy.API/CatalogImageEndpoints.cs:30](../src/GroupBuy.API/CatalogImageEndpoints.cs#L30) / [src/GroupBuy.Infrastructure/PngImage.cs:11](../src/GroupBuy.Infrastructure/PngImage.cs#L11) allow 2 MiB, without endpoint override. Source-confirmed; real Kestrel reproduction prescribed, not executed. [src/GroupBuy.Infrastructure/DevelopmentImageStore.cs:10](../src/GroupBuy.Infrastructure/DevelopmentImageStore.cs#L10) refuses production; durable adapter missing.
5. P1 dashboard conflict: [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:12](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L12) and [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:79](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L79) omit MinimumReached from active counts, whereas [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:76](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L76) accepts purchases in that state. Normalize reports, not financial transitions.
6. P1: tracked shares, private KYC, hours/capacity, granular admin governance, support/disputes, source-aware analytics and completed-order reviews missing/incomplete.
7. Instant Buy is one variant/one seller/pickup only: no cart, explicit Preparing, instant delivery, paid self-service cancellation or compliant invoice pipeline. Receipt is not tax-invoice certification; multi-seller checkout is not approved.
8. P0 release: clean all-521 backend invocation deferred. Retain 260 unit, 11 focused, 397 frontend unit, 210 desktop, 4 mobile and 7 PostgreSQL browser journey passes; no rerun during audit.

## Classification/counting

Classification: COMPLETED AND VERIFIED = narrow behavior with relevant retained evidence; IMPLEMENTED BUT NOT FULLY VERIFIED; PARTIALLY IMPLEMENTED; MISSING; DEFECTIVE = confirmed source conflict; EXTERNAL DEPENDENCY; NOT APPLICABLE. Entity/DTO/test presence alone is insufficient.

The matrix transcribes every product bullet under audits 5–24, including nested sharing/fulfillment/notification lists, all 30 numbered edge cases and seven prose invariants. Sample pricing slabs are illustrative, not approved real seller rules. Stable IDs freeze this request; future additions append IDs rather than renumber.

Counts are unweighted requirements, not screen completion or effort. No headline percentage: controls/examples/exclusions/external approvals distort a feature denominator. If later requested, publish a reviewed feature-only denominator and count only completed/verified, never partial/implemented-unverified. Per-row sizing is shared/marginal, not additive; sprint packages count schema/services/tests once.

## Module completion and allocated remaining effort

| Module | Total | Verified | Implemented/unverified | Partial | Missing | Defective | External | N/A | Expected remaining h |
|---|---|---|---|---|---|---|---|---|---|
| ARCH Architecture | 29 | 0 | 0 | 29 | 0 | 0 | 0 | 0 | 8.0 dev / 6.0 validation; packages 01 |
| DEM Create Demand | 64 | 0 | 0 | 28 | 36 | 0 | 0 | 0 | 80.0 dev / 40.0 validation; packages 02 |
| QUO Quotations | 81 | 0 | 0 | 11 | 66 | 0 | 0 | 4 | 100.0 dev / 50.0 validation; packages 02 |
| GRP Group Buy | 43 | 8 | 32 | 1 | 2 | 0 | 0 | 0 | 13.8 dev / 9.6 validation; packages 03 |
| INS Instant Buy | 27 | 4 | 12 | 7 | 4 | 0 | 0 | 0 | 41.4 dev / 28.8 validation; packages 03 |
| INV Catalogue/inventory | 32 | 0 | 20 | 8 | 3 | 1 | 0 | 0 | 35.0 dev / 25.0 validation; packages 01/03 |
| SHR Sharing | 39 | 0 | 0 | 12 | 27 | 0 | 0 | 0 | 58.0 dev / 36.0 validation; packages 04 |
| CUS Customer | 21 | 0 | 12 | 5 | 3 | 0 | 0 | 1 | 28.0 dev / 13.0 validation; packages 05/08 |
| SEL Seller | 64 | 0 | 28 | 16 | 18 | 1 | 1 | 0 | 84.0 dev / 39.0 validation; packages 05 |
| ADM Admin | 34 | 0 | 9 | 13 | 11 | 1 | 0 | 0 | 55.2 dev / 31.2 validation; packages 06 |
| PAY Payments/provider | 47 | 4 | 22 | 0 | 5 | 1 | 15 | 0 | 21.6 dev / 13.8 validation; packages 07 |
| SET Settlements | 20 | 0 | 0 | 2 | 17 | 0 | 1 | 0 | 79.2 dev / 50.6 validation; packages 07 |
| FUL Fulfillment | 27 | 10 | 0 | 14 | 3 | 0 | 0 | 0 | 42.6 dev / 28.0 validation; packages 03/07 |
| NOT Notifications | 34 | 5 | 0 | 17 | 12 | 0 | 0 | 0 | 34.4 dev / 19.2 validation; packages 02/07 |
| ANA Analytics | 25 | 0 | 0 | 10 | 15 | 0 | 0 | 0 | 36.8 dev / 20.8 validation; packages 06 |
| SEC Security/compliance | 38 | 0 | 20 | 4 | 3 | 1 | 9 | 1 | 19.8 dev / 28.8 validation; packages 08 |
| DB Database audit | 16 | 0 | 0 | 16 | 0 | 0 | 0 | 0 | 20.8 dev / 21.8 validation; packages 01/08 |
| API API audit | 21 | 0 | 0 | 21 | 0 | 0 | 0 | 0 | 8.0 dev / 6.0 validation; packages 01/06 |
| EDGE Edge cases | 30 | 3 | 9 | 10 | 8 | 0 | 0 | 0 | 0.0 dev / 0.0 validation; packages 02/03/07/08 |
| OPS Operations/pilot | 30 | 0 | 0 | 8 | 1 | 0 | 21 | 0 | 15.4 dev / 22.4 validation; packages 08 |
| SCP Excluded scope | 18 | 0 | 0 | 0 | 0 | 0 | 0 | 18 | 0.0 dev / 0.0 validation; packages None |

## Seller/admin readiness and API/frontend handoff

Seller supports owned basic onboarding/profile/location, catalogue/product/image operations, inventory Version updates, instant price, campaign creation/tiers/submission/finalization, community demand opportunities, group financial fulfillment and instant pickup readiness/redemption. Missing private KYC/PAN/GST/bank/provider onboarding, hours/capacity/quotes, comprehensive all-source sales/refunds/settlements, seller support and actual promotions.

Admin supports password/MFA/current role, seller/campaign approval/rejection, bounded catalogue/campaign/reservation/pickup/audit views, community demand moderation, group payment/refund/job monitoring/versioned retries, manual founder-delivery transitions and metrics. Missing customer governance, fine financial permissions, full moderation/settings actions, quote/instant/demand order monitoring, private KYC, settlements/disputes/support, assignment and share/unfulfilled analytics. Never propose arbitrary captured money or seller-price editing.

API inventory distinguishes every existing method/route/mode/DTO/guard from P-* proposals. Existing /mvp Join and modern checkout share JoinCore; retain legacy non-financial routes until reviewed deprecation. Seller dashboard variants overlap but are not interchangeable. Group/instant history source boundaries must remain explicit.

All 65 screens map existing API/gap/rules/auth/schema/readiness/dependencies/acceptance. Additional demand quotation/paid sharing/cart/KYC/settlement/dispute/share flows are not omitted to preserve screen count. Existing customer integration evidence is preserved; no frontend implementation percentage is equated with revised backend completion.

## Proposed additive database/API changes

Private DemandRequest/Version; authorized SellerPricingRule/Slab/Availability; Quote/Revision/Selection; nullable SourceKind/DemandQuoteId on existing instant order; approved lines/backfill; ShareLink/Attribution/Conversion; private Document/Review/BankAccount; append-only Ledger/Settlement/Item/Payout/Event; minimal DeliveryAssignment; Permission/Dispute/SupportMessage/OrderReview/Erasure/NotificationPreference/Attempt and defined indexes.

No migration generated/executed. Preserve latest pickup columns and original financial identities. Never backfill imaginary quotes/referrals/payables or double count line/header holds. Rehearse old data/rollback/recovery/grants separately. Proposed API packages P-DEM/P-QUO/P-SQ/P-CART/P-SHARE/P-KYC/P-ADM/P-SET/P-DEL/P-CUS/P-NOT/P-ANA are not existing endpoints.

## Implementation estimates and sequence

| Scenario | Development h | Validation h | Total h | External elapsed wait |
|---|---|---|---|---|
| Best | 612 | 380 | 992 | Excluded; no approval date promised |
| Expected | 782.0 | 490.0 | 1272.0 | Excluded |
| Risk-adjusted | 1143 | 720 | 1863 | Unbounded pending provider/legal/hosting approval |

Existing payment/stock/pass paths are reused; missing quote/settlement/share/KYC state machines drive hours. Expected is midpoint, risk-adjusted upper bound plus 20% for provider contract, backfill/shared/cart and operational uncertainty. Module allocations are the same expected work, not additional. External waiting unbounded/excluded; no calendar promise.

Sequence: foundation -> commercial demand/quotes -> shared source/inventory/order gaps -> sharing -> onboarding -> admin/reporting -> approved settlements/manual fulfillment -> security/operations/final acceptance. Seek provider/fund-flow/legal decisions immediately in parallel; payout implementation cannot bypass them.

## Audit limitations

No remote CI status, hosting/DNS/Neon data/grants/config were queried. No production migration is assumed applied. No fresh vulnerability scan/build/test was necessary for static uncertainty. Commission/dashboard/upload findings are confirmed source contradictions; runtime reproduction is required later, not claimed here. Each entity/DTO alone is not complete functionality. All 30 transaction cases include evidence/gap/severity/solution/required tests in traceability.

## Founder/provider/legal decisions

- Commercial private request vs public community identity; required fields/time zones/radius/location privacy/spec/brand/substitutions.
- Whole-order vs incremental slabs, MOQ/MAX, hours/capacity, quote validity/revision/withdrawal, selected-price lock and stock hold point.
- Compatible shared grouping with individual commitments; never silently reprice paid orders at a better slab.
- Single-seller cart scope; no implicit multi-seller checkout/fund allocation.
- Paid instant/demand and confirmed seller cancellation, no-show/expiry/late capture/refund deadlines/reasons and delivery-failure charges.
- Enforce 0% commission/₹0 platform fee; approve transparent provider/delivery charges and statutory treatment separately.
- Written PhonePe marketplace/submerchant/split/deferred payout/bank verification capability and commercials, or approve evaluation of Razorpay Route/Cashfree Easy Split/PayU Split Settlements. No provider switch now.
- T+1/T+2 working-day calendar/cutoffs/holidays, disputes/holds/adjustments and operator approval separation; never indefinite ordinary-bank fund holding.
- Actual Bengaluru locality, sellers/products/campaigns and operating owner; approved coverage/fee. No invented locality/PIN/coordinates.
- Minimal PAN/GST/FSSAI evidence, consumer/refund/privacy/erasure/retention policy, seller agreements, TCS/TDS/194-O applicability and provider contracts require qualified founder/legal/tax/provider review. No legal conclusion or compliance completion.
- Private document/public media storage, channel opt-in/preferences and named operator permissions.
- Attribution window/first-last touch/self-referral/duplicate/refund reversal rules; no wallet/reward/cashback/gaming/funded discount/forced sharing.

## Documentation inventory

1. [GROUDEAL_MVP_BACKEND_MASTER_AUDIT.md](GROUDEAL_MVP_BACKEND_MASTER_AUDIT.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_MASTER_AUDIT.md
2. [GROUDEAL_MVP_BACKEND_REQUIREMENTS_TRACEABILITY.md](GROUDEAL_MVP_BACKEND_REQUIREMENTS_TRACEABILITY.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_REQUIREMENTS_TRACEABILITY.md
3. [GROUDEAL_MVP_BACKEND_DATABASE_GAP_ANALYSIS.md](GROUDEAL_MVP_BACKEND_DATABASE_GAP_ANALYSIS.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_DATABASE_GAP_ANALYSIS.md
4. [GROUDEAL_MVP_BACKEND_API_INVENTORY.md](GROUDEAL_MVP_BACKEND_API_INVENTORY.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_API_INVENTORY.md
5. [GROUDEAL_MVP_BACKEND_SCREEN_READINESS.md](GROUDEAL_MVP_BACKEND_SCREEN_READINESS.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_SCREEN_READINESS.md
6. [GROUDEAL_MVP_BACKEND_IMPLEMENTATION_ROADMAP.md](GROUDEAL_MVP_BACKEND_IMPLEMENTATION_ROADMAP.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_IMPLEMENTATION_ROADMAP.md
7. [GROUDEAL_MVP_BACKEND_FRONTEND_HANDOFF.md](GROUDEAL_MVP_BACKEND_FRONTEND_HANDOFF.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_FRONTEND_HANDOFF.md
8. [GROUDEAL_MVP_BACKEND_RELEASE_BLOCKERS.md](GROUDEAL_MVP_BACKEND_RELEASE_BLOCKERS.md) — D:\Manoj\Group-Buy\Group-Buying Backend\docs\GROUDEAL_MVP_BACKEND_RELEASE_BLOCKERS.md

## Preservation

Final verification confirmed exactly the eight named reports are new, every previously tracked file is unchanged against the clean baseline HEAD, and the branch/commit are unchanged. No authoring script or other file remains as a repository deliverable. All source links and document whitespace were checked. Historical ignored evidence/screenshots remain untouched. No application/test/frontend/config/migration changes or Git/deployment action.

BACKEND MASTER AUDIT COMPLETE — READY FOR FOUNDER ROADMAP REVIEW
