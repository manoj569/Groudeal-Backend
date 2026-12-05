# Groudeal MVP backend implementation roadmap

Audit date: 2026-12-02 (Asia/Calcutta). Branch feature/physical-market; commit 0be9194246cba2af923013515b3108023010c3f1; initial working tree clean. Origin matches github.com/manoj569/Groudeal-Backend. Static audit/planning only: no build/test rerun, DB connection, migration generation/execution, worker start, frontend edit, production/config change, commit, push or deployment. Only the eight named Markdown reports are deliverables.

EXISTING means mapped in source, not deployed/provider-approved. PROPOSED means unimplemented planning. Source links refer to this frozen baseline. Historical passes are not new qualification. Full 521-case gate remains deferred: 357 passed, one setup/registration failure spanning Windows sleep, 163 incomplete. Never classified passed.

## Estimate basis

Inspected shared stock/checkout/PhonePe/pass infrastructure is reused. Missing quote, settlement, share and private KYC entities/state/transactions drive new work. Coding includes schema/contracts/services/guards and compatibility. Validation includes focused unit/PostgreSQL races, actual Kestrel/proxy size behavior, migration/backfill and provider-simulator/hosted acceptance. It excludes frontend implementation, live activation and external elapsed waiting.

Expected is the midpoint of package ranges. Risk-adjusted is the upper bound plus 20% for unknown marketplace-provider contracts, shared-demand/cart/backfill and operational rework, rounded up separately. This is a planning budget, not a confidence interval/calendar promise. Use an approved design spike to refine quote/settlement before sprint commitment. Module allocations are the same expected work, not extra charges.

Seek provider/fund-flow/legal decisions immediately in parallel with foundation. Source/line identity must precede inventory conversion and settlement. Sharing/onboarding can overlap after contracts stabilize. Settlement money movement must await written approval. Security tests belong in every sprint; package 08 finishes combined regression.

| Scenario | Development h | Validation h | Total h | External elapsed wait |
|---|---|---|---|---|
| Best | 612 | 380 | 992 | Excluded; no approval date promised |
| Expected | 782.0 | 490.0 | 1272.0 | Excluded |
| Risk-adjusted | 1143 | 720 | 1863 | Unbounded pending provider/legal/hosting approval |

## Sprint 01 — Common foundation

- Objective/new work: Fix commission metadata/upload-limit conflict; source/unit/price/version conventions.
- Requirements: ARCH-001, ARCH-002, ARCH-003, ARCH-004, ARCH-005, ARCH-006, ARCH-007, ARCH-008, ARCH-009, ARCH-010, ARCH-011, ARCH-012, ARCH-013, ARCH-014, ARCH-015, ARCH-016, ARCH-017, ARCH-018, ARCH-019, ARCH-020, ARCH-021, ARCH-022, ARCH-023, ARCH-024, ARCH-025, ARCH-026, ARCH-027, ARCH-028, INV-001, INV-002, INV-003, INV-004, INV-005, INV-006, INV-007, INV-008, INV-009, INV-010, INV-011, INV-012, INV-013, INV-014, INV-015, INV-016, INV-017, INV-018, INV-019, INV-020, INV-021, INV-022, INV-023, INV-024, INV-025, INV-026, INV-027, INV-028, INV-029, INV-030, INV-031, DB-001, DB-002, DB-003, DB-004, DB-005, DB-006, DB-007, DB-008, DB-009, DB-010, DB-011, DB-012, DB-013, DB-014, DB-015, DB-016, API-001, API-002, API-003, API-004, API-005, API-006, API-007, API-008, API-009, API-010, API-011, API-012, API-013, API-014, API-015, API-016, API-017, API-018, API-019, API-020, API-021, INV-032, ARCH-029.
- Existing reuse: Architecture, Catalogue/inventory, Database audit, API audit; source references in MASTER_AUDIT/traceability.
- Expected files after approval: SellerCommerceService; Program; InventoryAvailability; contracts/config/tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: Canonical unit/source/price contracts, additive design. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: Existing overview/media additive fixes.
- Business rules/completion criteria: Real Kestrel size boundaries; zero rates; legacy route/stock compatibility.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: Real Kestrel size boundaries; zero rates; legacy route/stock compatibility; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 32–48 h; validation 24–36 h. External waiting excluded.
- Dependencies: Founder unit/source/fee scope.

## Sprint 02 — Commercial demand/quotations

- Objective/new work: Owned private draft/publish/edit/time/radius; seller slabs/hours/capacity; manual revise/withdraw; compare/select -> existing order.
- Requirements: DEM-001, DEM-002, DEM-003, DEM-004, DEM-005, DEM-006, DEM-007, DEM-008, DEM-009, DEM-010, DEM-011, DEM-012, DEM-013, DEM-014, DEM-015, DEM-016, DEM-017, DEM-018, DEM-019, QUO-001, QUO-002, QUO-003, QUO-004, QUO-005, QUO-006, QUO-007, QUO-008, QUO-009, QUO-010, QUO-011, QUO-012, QUO-013, QUO-014, QUO-015, QUO-016, QUO-017, QUO-018, QUO-019, QUO-020, QUO-021, QUO-022, QUO-023, QUO-024, QUO-025, QUO-026, QUO-027, QUO-028, QUO-029, QUO-030, QUO-031, QUO-032, QUO-033, QUO-034, QUO-035, QUO-036, QUO-037, QUO-038, QUO-039, QUO-040, QUO-041, QUO-042, QUO-043, QUO-044, QUO-045, QUO-046, QUO-047, QUO-048, QUO-049, QUO-050, QUO-051, QUO-052, QUO-053, QUO-054, QUO-055, QUO-056, QUO-057, QUO-058, QUO-059, QUO-060, QUO-061, QUO-062, QUO-063, QUO-064, QUO-065, QUO-066, QUO-067, QUO-068, QUO-069, QUO-070, QUO-071, QUO-072, QUO-073, QUO-074, QUO-075, QUO-076, QUO-077, QUO-078, QUO-079, QUO-080, DEM-020, DEM-021, DEM-022, DEM-023, DEM-024, DEM-025, DEM-026, DEM-027, DEM-028, DEM-029, DEM-030, DEM-031, DEM-032, DEM-033, DEM-034, DEM-035, DEM-036, DEM-037, DEM-038, DEM-039, DEM-040, DEM-041, DEM-042, DEM-043, DEM-044, DEM-045, DEM-046, DEM-047, DEM-048, DEM-049, DEM-050, DEM-051, DEM-052, DEM-053, DEM-054, DEM-055, DEM-056, DEM-057, DEM-058, DEM-059, DEM-060, DEM-061, DEM-062, DEM-063, DEM-064, NOT-001, NOT-002, NOT-003, NOT-004, NOT-005, NOT-006, NOT-007, NOT-008, NOT-009, NOT-010, NOT-011, NOT-012, NOT-013, NOT-014, NOT-015, NOT-016, NOT-017, NOT-018, NOT-019, NOT-020, NOT-021, NOT-022, NOT-023, NOT-024, NOT-025, NOT-026, NOT-027, NOT-028, NOT-029, NOT-030, NOT-031, NOT-032, NOT-033, NOT-034, QUO-081.
- Existing reuse: Create Demand, Quotations, Notifications; source references in MASTER_AUDIT/traceability.
- Expected files after approval: New demand/quote ports/services/endpoints; Discovery preserved; InstantOrders bridge; tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: DemandRequest/Version; SellerRule/Slab/Availability; Quote/Revision/Selection; SourceKind/DemandQuoteId. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: P-DEM P-QUO P-SQ.
- Business rules/completion criteria: Three independent eligible seller quotes; customer choice; no fabrication; quote/stock/expiry races safe; one payment/order.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: Three independent eligible seller quotes; customer choice; no fabrication; quote/stock/expiry races safe; one payment/order; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 160–240 h; validation 80–120 h. External waiting excluded.
- Dependencies: 01; matching/slab/time/price-lock/shared policy.

## Sprint 03 — Group/instant/shared inventory

- Objective/new work: Approved single-seller lines/cart, instant Preparing/delivery, source-aware projections and inventory movements.
- Requirements: GRP-001, GRP-002, GRP-003, GRP-004, GRP-005, GRP-006, GRP-007, GRP-008, GRP-009, GRP-010, GRP-011, GRP-012, GRP-013, GRP-014, GRP-015, GRP-016, GRP-017, GRP-018, GRP-019, GRP-020, GRP-021, GRP-022, GRP-023, GRP-024, GRP-025, GRP-026, GRP-027, GRP-028, GRP-029, GRP-030, GRP-031, GRP-032, GRP-033, GRP-034, GRP-035, GRP-036, GRP-037, GRP-038, GRP-039, GRP-040, GRP-041, GRP-042, INS-001, INS-002, INS-003, INS-004, INS-005, INS-006, INS-007, INS-008, INS-009, INS-010, INS-011, INS-012, INS-013, INS-014, INS-015, INS-016, INS-017, INS-018, INS-019, INS-020, INS-021, INS-022, INS-023, INS-024, INS-025, INS-026, INS-027, INV-001, INV-002, INV-003, INV-004, INV-005, INV-006, INV-007, INV-008, INV-009, INV-010, INV-011, INV-012, INV-013, INV-014, INV-015, INV-016, INV-017, INV-018, INV-019, INV-020, INV-021, INV-022, INV-023, INV-024, INV-025, INV-026, INV-027, INV-028, INV-029, INV-030, INV-031, FUL-001, FUL-002, FUL-003, FUL-004, FUL-005, FUL-006, FUL-007, FUL-008, FUL-009, FUL-010, FUL-011, FUL-012, FUL-013, FUL-014, FUL-015, FUL-016, FUL-017, FUL-018, FUL-019, FUL-020, FUL-021, FUL-022, FUL-023, FUL-024, FUL-025, FUL-026, FUL-027, GRP-043, INV-032.
- Existing reuse: Group Buy, Instant Buy, Catalogue/inventory, Fulfillment; source references in MASTER_AUDIT/traceability.
- Expected files after approval: InstantOrders/InstantFulfillment/Operations/MyOrders; common availability; tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: InstantOrderLine/backfill, optional cart, source-aware holds/fulfillment/movement. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: P-CART plus existing DTOs.
- Business rules/completion criteria: Last-unit cross-source race; exact release/consume; no header+line double count; old clients compatible.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: Last-unit cross-source race; exact release/consume; no header+line double count; old clients compatible; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 72–112 h; validation 48–80 h. External waiting excluded.
- Dependencies: 01/02; cart/cancellation/delivery approval.

## Sprint 04 — Share and Save

- Objective/new work: Opaque public link/preview, attribution/conversion; no rewards.
- Requirements: SHR-001, SHR-002, SHR-003, SHR-004, SHR-005, SHR-006, SHR-007, SHR-008, SHR-009, SHR-010, SHR-011, SHR-012, SHR-013, SHR-014, SHR-015, SHR-016, SHR-017, SHR-018, SHR-019, SHR-020, SHR-021, SHR-022, SHR-023, SHR-024, SHR-025, SHR-026, SHR-027, SHR-028, SHR-029, SHR-030, SHR-031, SHR-032, SHR-033, SHR-034, SHR-035, SHR-036, SHR-037, SHR-038, SHR-039.
- Existing reuse: Sharing; source references in MASTER_AUDIT/traceability.
- Expected files after approval: Share port/service/endpoints, public projections and audit/notifications; tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: ShareLink/Attribution/Conversion, unique identity/expiry. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: P-SHARE.
- Business rules/completion criteria: No PII; self/duplicate/expired/refund rules; channel-safe URL.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: No PII; self/duplicate/expired/refund rules; channel-safe URL; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 44–72 h; validation 28–44 h. External waiting excluded.
- Dependencies: Stable approved origin; 02 source IDs; attribution policy.

## Sprint 05 — Seller onboarding/supporting services

- Objective/new work: Private KYC/bank reference/review, availability; seller queues; recovery/review/support/erasure.
- Requirements: CUS-001, CUS-002, CUS-003, CUS-004, CUS-005, CUS-006, CUS-007, CUS-008, CUS-009, CUS-010, CUS-011, CUS-012, CUS-013, CUS-014, CUS-015, CUS-016, CUS-017, CUS-018, CUS-019, CUS-020, CUS-021, SEL-001, SEL-002, SEL-003, SEL-004, SEL-005, SEL-006, SEL-007, SEL-008, SEL-009, SEL-010, SEL-011, SEL-012, SEL-013, SEL-014, SEL-015, SEL-016, SEL-017, SEL-018, SEL-019, SEL-020, SEL-021, SEL-022, SEL-023, SEL-024, SEL-025, SEL-026, SEL-027, SEL-028, SEL-029, SEL-030, SEL-031, SEL-032, SEL-033, SEL-034, SEL-035, SEL-036, SEL-037, SEL-038, SEL-039, SEL-040, SEL-041, SEL-042, SEL-043, SEL-044, SEL-045, SEL-046, SEL-047, SEL-048, SEL-049, SEL-050, SEL-051, SEL-052, SEL-053, SEL-054, SEL-055, SEL-056, SEL-057, SEL-058, SEL-059, SEL-060, SEL-061, SEL-062, SEL-063, SEL-064.
- Existing reuse: Seller, Customer; source references in MASTER_AUDIT/traceability.
- Expected files after approval: SellerManagement/Commerce/Profile/Authentication; private storage; tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: SellerDocument/Review/BankAccount; OrderReview/SupportMessage/ErasureRequest. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: P-KYC P-CUS.
- Business rules/completion criteria: Wrong owner/reviewer denied; no public KYC media; completed-order review.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: Wrong owner/reviewer denied; no public KYC media; completed-order review; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 88–136 h; validation 40–64 h. External waiting excluded.
- Dependencies: 01/02; minimum legal fields/retention/provider/storage contracts.

## Sprint 06 — Admin governance/reporting

- Objective/new work: Named permissions, governance/moderation/support/disputes/quotes and source/status/period metrics.
- Requirements: ADM-001, ADM-002, ADM-003, ADM-004, ADM-005, ADM-006, ADM-007, ADM-008, ADM-009, ADM-010, ADM-011, ADM-012, ADM-013, ADM-014, ADM-015, ADM-016, ADM-017, ADM-018, ADM-019, ADM-020, ADM-021, ADM-022, ADM-023, ADM-024, ADM-025, ADM-026, ADM-027, ADM-028, ADM-029, ADM-030, ADM-031, ADM-032, ADM-033, ADM-034, ANA-001, ANA-002, ANA-003, ANA-004, ANA-005, ANA-006, ANA-007, ANA-008, ANA-009, ANA-010, ANA-011, ANA-012, ANA-013, ANA-014, ANA-015, ANA-016, ANA-017, ANA-018, ANA-019, ANA-020, ANA-021, ANA-022, ANA-023, ANA-024, ANA-025.
- Existing reuse: Admin, Analytics; source references in MASTER_AUDIT/traceability.
- Expected files after approval: Administration/AdminSecurity/Operations, bounded queries; tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: Permission/Dispute/ModerationDecision, defined query indexes. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: P-ADM P-ANA.
- Business rules/completion criteria: Financial-state metrics reconcile; no arbitrary price/captured-amount edit; reason/version/audit.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: Financial-state metrics reconcile; no arbitrary price/captured-amount edit; reason/version/audit; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 72–112 h; validation 40–64 h. External waiting excluded.
- Dependencies: 02/03/05; approval rules.

## Sprint 07 — Approved settlement/payment/delivery

- Objective/new work: Payable/ledger/calendar/adjustment, provider payout/reconcile/retry, manual assignment and required notifications.
- Requirements: PAY-001, PAY-002, PAY-003, PAY-004, PAY-005, PAY-006, PAY-007, PAY-008, PAY-009, PAY-010, PAY-011, PAY-012, PAY-013, PAY-014, PAY-015, PAY-016, PAY-017, PAY-018, PAY-019, PAY-020, PAY-021, PAY-022, PAY-023, PAY-024, PAY-025, PAY-026, PAY-027, PAY-028, PAY-029, PAY-030, PAY-031, PAY-032, PAY-033, PAY-034, PAY-035, PAY-036, PAY-037, PAY-038, SET-001, SET-002, SET-003, SET-004, SET-005, SET-006, SET-007, SET-008, SET-009, SET-010, SET-011, SET-012, SET-013, SET-014, SET-015, SET-016, SET-017, SET-018, SET-019, PAY-039, PAY-040, PAY-041, PAY-042, PAY-043, PAY-044, PAY-045, PAY-046, PAY-047, FUL-001, FUL-002, FUL-003, FUL-004, FUL-005, FUL-006, FUL-007, FUL-008, FUL-009, FUL-010, FUL-011, FUL-012, FUL-013, FUL-014, FUL-015, FUL-016, FUL-017, FUL-018, FUL-019, FUL-020, FUL-021, FUL-022, FUL-023, FUL-024, FUL-025, FUL-026, FUL-027, NOT-001, NOT-002, NOT-003, NOT-004, NOT-005, NOT-006, NOT-007, NOT-008, NOT-009, NOT-010, NOT-011, NOT-012, NOT-013, NOT-014, NOT-015, NOT-016, NOT-017, NOT-018, NOT-019, NOT-020, NOT-021, NOT-022, NOT-023, NOT-024, NOT-025, NOT-026, NOT-027, NOT-028, NOT-029, NOT-030, NOT-031, NOT-032, NOT-033, NOT-034, SET-020.
- Existing reuse: Payments/provider, Settlements, Fulfillment, Notifications; source references in MASTER_AUDIT/traceability.
- Expected files after approval: Existing PhonePe mappings/recovery/refunds/pass rules; payout port/ledger service; tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: SellerLedgerEntry/Settlement/Item/Payout/Event; DeliveryAssignment; Preference/Attempt. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: P-SET P-DEL P-NOT.
- Business rules/completion criteria: Captured AND fulfilled; group successful; zero commission/platform fee; original payout ID on retry; no duplicate money.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: Captured AND fulfilled; group successful; zero commission/platform fee; original payout ID on retry; no duplicate money; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 112–176 h; validation 72–112 h. External waiting excluded.
- Dependencies: Written marketplace fund-flow/bank/tax/calendar approval; 03/05/06.

## Sprint 08 — Security/operations/final acceptance

- Objective/new work: Retention/permissions/media/hosted UAT; migrations/grants/restore/rollback and uninterrupted complete regression.
- Requirements: SEC-001, SEC-002, SEC-003, SEC-004, SEC-005, SEC-006, SEC-007, SEC-008, SEC-009, SEC-010, SEC-011, SEC-012, SEC-013, SEC-014, SEC-015, SEC-016, SEC-017, SEC-018, SEC-019, SEC-020, SEC-021, SEC-022, SEC-023, SEC-024, SEC-025, SEC-026, SEC-027, SEC-028, SEC-029, SEC-030, SEC-031, SEC-032, SEC-033, SEC-034, SEC-035, SEC-036, SEC-037, DB-001, DB-002, DB-003, DB-004, DB-005, DB-006, DB-007, DB-008, DB-009, DB-010, DB-011, DB-012, DB-013, DB-014, DB-015, DB-016, OPS-001, OPS-002, OPS-003, OPS-004, OPS-005, OPS-006, OPS-007, OPS-008, OPS-009, OPS-010, OPS-011, OPS-012, OPS-013, OPS-014, OPS-015, OPS-016, OPS-017, OPS-018, OPS-019, OPS-020, OPS-021, OPS-022, OPS-023, OPS-024, OPS-025, OPS-026, OPS-027, OPS-028, OPS-029, SEC-038, OPS-030.
- Existing reuse: Security/compliance, Operations/pilot, Database audit; source references in MASTER_AUDIT/traceability.
- Expected files after approval: ProductionConfiguration/DataProtection/health/workflows/runbooks/security tests. New filenames/entities are proposals, not created code.
- Proposed entities/migrations: Approved additive indexes/retention metadata only. Additive after AddInstantPickupPass, source/rule tables before dependent bindings.
- Proposed API package: Approved recovery/erasure/operator diagnostics only.
- Business rules/completion criteria: All current/new tests one complete pass; backfill/least privilege/backup restore/hosted UAT verified.
- Security: current actor/role/owner, Admin MFA + financial permissions, immutable selected/captured money, bounded inputs, no sensitive logs, original operation identity, atomic stock/money/audit effects.
- Frontend dependency: separate audit binds capabilities/source/money/error/expiry/recovery; do not redesign already integrated pages or fabricate actions.
- Focused tests: state/amount boundaries, real PostgreSQL constraints/last-unit races, wrong owner/role, expiry/replay/response loss/restart; real Kestrel for body/proxy limits; isolated provider simulator before authorized hosted sandbox.
- Acceptance: All current/new tests one complete pass; backfill/least privilege/backup restore/hosted UAT verified; retain customer 1–30 coverage. Focused success never replaces complete release regression.
- Development 32–56 h; validation 48–80 h. External waiting excluded.
- Dependencies: All prior; provider/legal/hosting; stable awake resourced runner.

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

Do not start a sprint from this audit. Wait for founder approval.
