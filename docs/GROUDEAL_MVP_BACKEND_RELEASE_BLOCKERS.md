# Groudeal MVP backend release blockers

Audit date: 2026-12-02 (Asia/Calcutta). Branch feature/physical-market; commit 0be9194246cba2af923013515b3108023010c3f1; initial working tree clean. Origin matches github.com/manoj569/Groudeal-Backend. Static audit/planning only: no build/test rerun, DB connection, migration generation/execution, worker start, frontend edit, production/config change, commit, push or deployment. Only the eight named Markdown reports are deliverables.

EXISTING means mapped in source, not deployed/provider-approved. PROPOSED means unimplemented planning. Source links refer to this frozen baseline. Historical passes are not new qualification. Full 521-case gate remains deferred: 357 passed, one setup/registration failure spanning Windows sleep, 163 incomplete. Never classified passed.

## Critical gaps and confirmed conflicts

1. P0: commercial Create Demand is absent end to end: private draft/time/radius/budget/preferences, seller-authorized slabs, competing automatic/manual quotes, revision/expiry/compare/select and order conversion. Existing free demand explicitly does not guarantee fulfillment. [src/GroupBuy.Application/DemandContracts.cs:18](../src/GroupBuy.Application/DemandContracts.cs#L18); [src/GroupBuy.Infrastructure/DiscoveryDemandService.cs:9](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L9).
2. P0: no seller bank verification, payable ledger, settlement/items/payout/reconciliation or fulfillment eligibility processor. Collection/refunds do not prove marketplace fund-flow approval.
3. P0 zero-commission conflict: [src/GroupBuy.Infrastructure/SellerCommerceService.cs:25](../src/GroupBuy.Infrastructure/SellerCommerceService.cs#L25) exposes fallback 2%/3% retail instant/group and 0.5%/1% wholesale. Conflicts with approved 0%. This proves metadata/default conflict, NOT actual deduction from captured money.
4. P1 media contradiction: [src/GroupBuy.API/Program.cs:30](../src/GroupBuy.API/Program.cs#L30) sets 64 KiB globally while [src/GroupBuy.API/CatalogImageEndpoints.cs:30](../src/GroupBuy.API/CatalogImageEndpoints.cs#L30) / [src/GroupBuy.Infrastructure/PngImage.cs:11](../src/GroupBuy.Infrastructure/PngImage.cs#L11) allow 2 MiB, without endpoint override. Source-confirmed; real Kestrel reproduction prescribed, not executed. [src/GroupBuy.Infrastructure/DevelopmentImageStore.cs:10](../src/GroupBuy.Infrastructure/DevelopmentImageStore.cs#L10) refuses production; durable adapter missing.
5. P1 dashboard conflict: [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:12](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L12) and [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:79](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L79) omit MinimumReached from active counts, whereas [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:76](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L76) accepts purchases in that state. Normalize reports, not financial transitions.
6. P1: tracked shares, private KYC, hours/capacity, granular admin governance, support/disputes, source-aware analytics and completed-order reviews missing/incomplete.
7. Instant Buy is one variant/one seller/pickup only: no cart, explicit Preparing, instant delivery, paid self-service cancellation or compliant invoice pipeline. Receipt is not tax-invoice certification; multi-seller checkout is not approved.
8. P0 release: clean all-521 backend invocation deferred. Retain 260 unit, 11 focused, 397 frontend unit, 210 desktop, 4 mobile and 7 PostgreSQL browser journey passes; no rerun during audit.

| Priority | Blocker | Evidence/gap | Owner | Exit criteria |
|---|---|---|---|---|
| P0 | Full backend regression | 357 pass/1 setup failure spanning sleep/163 incomplete; never passed | QA/engineering | One clean all-521 invocation on awake adequately resourced runner; no audit rerun |
| P0 | Commercial Create Demand | Private lifecycle, authorized auto/manual quotes/select/conversion absent | Founder/engineering | Approved policies and quote-&gt;existing order path with individual stock/payment commitments |
| P0 | Zero-commission conflict | Nonzero overview defaults; no actual deduction claim | Founder/engineering | 0%/₹0 metadata/contracts/future ledger; transparent approved charges |
| P0 | Marketplace settlement | No bank/ledger/item/payout and no confirmed provider fund flow | Provider/founder/financial operator | Written marketplace approval, fulfillment-eligible idempotent payout/reconcile |
| P0 | New financial/privacy permissions | Private KYC/ledger/dispute/retention controls incomplete | Security/legal/engineering | Scoped roles/owner tests/private storage/immutable records and approved legal holds |
| P1 | Media | 64 KiB versus 2 MiB; production adapter absent | Engineering/hosting | Real Kestrel/proxy boundary plus durable public/private storage separation |
| P1 | Dashboard state semantics | MinimumReached omitted; all-source scope incomplete | Product/engineering | Defined paid/refunded/fulfilled/state/period metrics |
| P1 | Remaining MVP operations | Sharing/KYC/availability/cart scope/support/dispute/review incomplete | Founder/engineering | Relevant roadmap requirements and negative/race/privacy acceptance |
| External | Provider/OTP/notifications | Hosted return/webhook/status/refund UAT and opt-in real channels unverified | Provider/founder | Approved isolated sandbox/destinations; no live audit calls |
| External | Pilot/delivery | Actual locality/area/fee/operator intentionally unconfigured | Founder/operations | Explicit approval; backend remains fail closed |
| External | Legal/tax | FSSAI/GST/TCS/TDS/194-O/consumer/privacy/agreements unverified | Qualified advisors/founder | Written applicability/minimum data/retention/commercial terms; no invented tax/legal conclusions |
| External | Database/hosting/recovery | Source migration not assumed applied to Neon; actual grants/backup/config unverified | DB/operations | Approved target/direct migrator/runtime TLS/grants/restorable backup/rollback |
| P1 | CI | PR/manual triggers only; 20-minute job; current remote run not queried | Engineering/operations | Full current evidence and sufficient time/memory; hosted worker health |

## Evidence limits and safety

Collection/refund adapters/flags/entities do not establish marketplace fund-flow contracts or compliance. PhonePe preferred; alternatives are evaluation candidates only. No ordinary Groudeal bank-account holding and no payout deadline promise before approval.

Latest AddInstantPickupPass source presence does not prove production migration. Historical 517/518 milestones remain historical; current deferred full tree is 521. No focused pass replaces it. Existing model/build/vulnerability reports are dated evidence, not refreshed in this static audit.

No protected Sprint 5.1 container/volume/database/network/55432 endpoint/named role was touched. No Neon connection, worker start, hosting/DNS/CORS/config/live payment/refund/payout/notification action. No frontend file changed; no tests/builds run or migrations generated/executed.

The audit may be complete while the MVP/release remains incomplete. Founder roadmap review is not implementation/deployment permission. Do not start a sprint until authorized.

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

