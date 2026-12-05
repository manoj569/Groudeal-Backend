# Backend Sprint 1 release blockers and review dependencies

Date: 2 December 2026 (Asia/Calcutta). This report distinguishes bounded Sprint 1 completion from permission to release the revised three-model MVP. No commit, push, merge, production migration, hosting/configuration change, deployment or Sprint 2 execution is authorized by this report.

## Sprint 1 review boundary

The approved design deliverables cover architecture, commercial contracts, common source/cart and inventory design only. Quote engine, conversion and cart runtime remain unimplemented by design. Source changes address commission metadata, PNG transport and active dashboard classification only. See IMPLEMENTATION and VALIDATION for the final focused gate outcome and any unresolved execution issue. Frontend acknowledgment and founder review are pending; no acceptance is fabricated.

## Mandatory release gates still open

| Priority / dependency | Owner | Required exit evidence |
|---|---|---|
| Full backend regression | Engineering/QA | One clean current complete-suite invocation on awake adequately resourced isolated infrastructure; old 521 run remains 357 passed / 1 setup failure spanning sleep / 163 incomplete. Sprint 1 focused passes cannot replace it. |
| Combined frontend regression and actual journey acceptance | Frontend/QA | Complete current frontend regression, cross-repository contract approval and combined journeys after implemented features; not run in Sprint 1. |
| Commercial demand, automatic/manual quotations and conversion | Founder/sellers/engineering | Approve slab semantics and private/shared commitments, implement separately authorized request/rule/quote/selection states, immutable accepted money and existing-order conversion with stock races/ownership/recovery tests. |
| Single-seller multi-product cart and source-aware reads | Founder/engineering | Approve allowed source composition, additive line/backfill design, atomic shared stock holds and compatible fulfillment; preserve legacy orders and one provider identity. Multi-seller remains post-MVP. |
| Optional WhatsApp-first Share & Save | Product/frontend/backend | Approved public origin, private-data-safe resolution/preview, attribution/dedupe/refund rules and optional UX. No rewards/wallet/cashback. Mandatory capability remains. |
| PhonePe marketplace fund flow | Provider/founder/legal | Written marketplace/submerchant/onboarding/bank verification/deferred or split settlement/reconciliation capabilities and approved commercials. Existing collection/refund code is not settlement approval. No provider switch or live activation now. |
| Private seller KYC and commercial activation | Founder/provider/legal | Minimal applicable evidence/verification, protected private storage/retention, bank verification and seller agreements before activation. Public catalog media must never hold KYC. |
| Ledger, settlement and payout | Provider/finance/legal/engineering | Fulfilled-only eligibility, reconciled money, dispute/refund adjustments and calendar/cutoff/bank-account controls. T+1/T+2 working days is a proposed target, not a guarantee. No ledger/payout engine in Sprint 1. |
| Cancellation/refunds/late capture/no-show | Founder/provider/legal | Approved paid direct/demand and seller cancellation, delivery-failure retry/fee/refund rules and disclosures. Preserve existing guards until approved. |
| Tax/statutory/legal/privacy | Qualified tax/legal/founder | Confirm GST/TCS/TDS/194-O applicability, invoices, consumer/refund/privacy/consent/erasure/retention requirements. No statutory rate or compliance conclusion invented. |
| Real pilot area, seller availability and delivery charges | Founder/operations | Approve actual Bengaluru locality, sellers/products/hours/preparation/capacity, operating owner, serviceable coverage and transparent configurable charges. Production service area intentionally unconfigured/fail closed; no invented PIN/coordinates/locality. Free seller pickup mandatory. |
| Production image durability and hosted ingress | Operations/engineering | Production image store/private permissions/retention and separately authorized real hosting ingress limits/security/storage checks. Local Nginx template tests do not validate Render edge configuration or media persistence. |
| Hosted TLS and oversized unauthorized rejection | Operations/engineering | Host Avast intercepted the local self-signed certificate; Sprint 1 proves SSL-template syntax plus HTTP loopback body integration, not hosted TLS. Verify real trusted TLS and stable unauthorized oversized-body mapping at the actual ingress; local Nginx can report 502 when Kestrel closes an oversized rejected body. No antivirus/trust or production TLS change was made. |
| Broader reporting and seller/admin gaps | Product/engineering | Define financial-phase active metrics, all-source sales/refunds/support/disputes/governance and permissions under later approved scope; Sprint 1 adds MinimumReached only. |

## Decisions required before Sprint 2 scope can be frozen

1. Whole-order vs incremental slabs; exact boundaries/MOQ/MAX/overlap, unit/package normalization, seller authorization/versioning and matching precedence.
2. Shared demand compatibility, participating quantities, joining/withdrawal/repricing consent; separate individual commitments, payments and orders are mandatory.
3. Proposed 30-minute default bounds, actual hours/preparation/required-time cutoff, selected snapshot/hold/payment expiry behavior and manual response SLA.
4. Direct cart quoted/instant composition and compatible fulfillment; retain group conditional checkout separately unless explicitly reviewed otherwise.
5. Price breakdown/provider/delivery/statutory disclosure and paid cancellation/refund/no-show/delivery retry policy; do not invent missing commercial arrangements.
6. Final frontend screen/DTO/error crosswalk and separate Sprint 2 plan/estimate/authorization.

External approvals do not justify unsafe defaults or deletion of mandatory scope. Re-estimate each future sprint from actual reuse; prior 79–121 Sprint 1 and 2,467 combined roadmap hours are estimates, not delivery commitments. All sixteen master audits and previous validation evidence remain preserved.
