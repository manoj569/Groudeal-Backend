# Groudeal — backend Sprint 1 implementation plan

Prepared 2026-12-02 (Asia/Calcutta) for founder review. **PLAN ONLY — implementation has not started.**

## Approval and baseline

Founder approved both master audits, the three purchasing models, mandatory Share & Save, the 82-screen planning baseline and the combined roadmap in principle. The 2,467 combined hours are not a fixed commitment. This document re-estimates backend Sprint 1 only; frontend work is separately planned and excluded from these hours.

Backend workspace: D:/Manoj/Group-Buy/Group-Buying Backend. Frontend audit workspace (read only): D:/Manoj/Group-Buy/Group-Buying Frontend. Branch feature/physical-market, HEAD 0be9194246cba2af923013515b3108023010c3f1. Entry status: eight untracked backend master-audit reports, no tracked changes. All sixteen audit reports remain historical approved snapshots; this new plan carries approval clarifications without rewriting them. The frontend reconciliation and accepted 82-screen inventory were read for dependencies, not modified.

No application/test/config/frontend changes, builds/tests, database connections, migrations, normal workers, real notifications, provider calls, production actions, commits/pushes/merges/deployments are authorized or performed by this planning activity.

## Proposed Sprint 1 outcome

One reviewed common contract/architecture baseline plus three bounded corrections: enforce approved zero-commission metadata, align authenticated image upload limits and correct MinimumReached active campaign counts. Preserve existing checkout/payment/refund/pass/inventory behavior and customer screens 1–30.

Commercial demand/quotation, source/line and stock designs are reviewed specifications in Sprint 1. They are not functioning endpoints or database migrations. Do not implement the quote engine, durable demand/cart models, new hold ledger, attribution, KYC or payouts in this sprint. Their later execution still requires separate sprint approval.

The accepted 82 views are a planning inventory, not 82 new APIs or a requirement to create duplicate pages. Reuse existing route/component/DTO families where semantics agree. Share & Save remains mandatory later; zero extra reward/wallet/discount scope is introduced.

## Current planning change boundary

Only this plan is created now. All files listed under task implementation are expected future changes **after founder approval of this detailed plan**. Newly proposed filenames are not present implementations. No approval is inferred for subsequent sprints or production activation.

## Preserved audit evidence — SHA-256 baseline

Backend and Frontend in this table expand to the respective Group-Buying workspace roots above. Filenames and hashes identify the sixteen approved reports; no report is regenerated or edited by this activity.

| Repository | Relative path | SHA-256 |
|---|---|---|
| Backend | docs/GROUDEAL_MVP_BACKEND_API_INVENTORY.md | 38b82f839db96c935b42e5c2a56fe006bd3a74e1eb9cd24924da5bb8e3e111c3 |
| Backend | docs/GROUDEAL_MVP_BACKEND_DATABASE_GAP_ANALYSIS.md | df9165dcfadf9f983c9d7b961ef8875102d9abb5348779b4e130900e88fb1ef3 |
| Backend | docs/GROUDEAL_MVP_BACKEND_FRONTEND_HANDOFF.md | c92f8e09a035900b24b3ea85f65cee442424f5274c8b949ffc7be31affea5079 |
| Backend | docs/GROUDEAL_MVP_BACKEND_IMPLEMENTATION_ROADMAP.md | 368af6d04d2289ac669aaf31666f8c7b1e769abd1fc680273634ac63491522a6 |
| Backend | docs/GROUDEAL_MVP_BACKEND_MASTER_AUDIT.md | a2ae4c81e0d1e78baec158b995c8c7fcf412ddac7cf416aa8065fc7431055610 |
| Backend | docs/GROUDEAL_MVP_BACKEND_RELEASE_BLOCKERS.md | 8a56a5605b0bb12dfa310993f2151ed1e112053adf2c2a560f3817d87df03627 |
| Backend | docs/GROUDEAL_MVP_BACKEND_REQUIREMENTS_TRACEABILITY.md | cec71eadde02af0aabf02b7ef4995648ddd55a42e5672e870bd6eb22a08026e4 |
| Backend | docs/GROUDEAL_MVP_BACKEND_SCREEN_READINESS.md | b84969a9ed8dec16ceb5693a438c3a1f06c9debb7ea431e2dc28e8e5dbe67833 |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_API_DEPENDENCY_MATRIX.md | 22ad45c00d00d4f53190dbb7ae09715092fabab0adc28d020285ff87ad6871ac |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_BACKEND_RECONCILIATION.md | 0b8747c034bbda8e8a9f03658d0e4367befd6f9fff5101c4d14cf99e2b3fe59d |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_DESIGN_SYSTEM_AUDIT.md | 6116e1d24870fd6fc967c4a1297b0ccec3222f7a1a96fe231f14bf8fcc87ce67 |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_IMPLEMENTATION_ROADMAP.md | 55e8314bd74edfc467e21546e5e29265ac1b72b9936d468c54c179f2ddbb2a4c |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_MASTER_AUDIT.md | 5b117e43e94fa11736716740deb2be13d3a384db566a7366b0ff5e65667e3aa2 |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_RELEASE_BLOCKERS.md | 9608a6c5bee3f2bbf87358cc5105fcf591cc5a14164bb0f564e296e3063400fa |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_REQUIREMENTS_TRACEABILITY.md | 40f18a2ef0541e04f3e00c7fe0ff5c309266109ab14a095c2088b1f319ec6ea2 |
| Frontend | docs/GROUDEAL_MVP_FRONTEND_SCREEN_INVENTORY.md | 026cb0abbc19ef9d90bf8d02da24873abcc9441cbdb9739d6519603c3f537f5b |

## Task estimates and dependency order

Hours are backend-only engineering effort. Development includes design/documentation and the approved future bounded fixes; focused testing includes review/test-vector work, authoring and execution as stated. No complete backend/frontend regression is included in Sprint 1. Frontend engineering and provider/legal/hosting waiting are excluded.

| Task | Outcome | Development h | Focused validation h | Depends on |
|---|---|---:|---:|---|
| S1-01 | Architecture alignment and compatibility boundaries | 2–3 | 1–2 | Founder approval |
| S1-02 | Commercial demand/quotation contracts and test vectors | 8–12 | 3–5 | S1-01 |
| S1-03 | Common order-source and single-seller line design | 7–10 | 3–5 | S1-01/02 |
| S1-04 | Shared reservation/concurrency design | 6–9 | 4–6 | S1-02/03 |
| S1-05 | Zero-commission conflict correction | 3–5 | 3–4 | S1-01 |
| S1-06 | Authenticated PNG plus repository ingress-template size correction | 7–11 | 7–11 | S1-01 |
| S1-07 | MinimumReached read-predicate correction | 3–5 | 3–5 | S1-01 |
| S1-08 | Cross-repository contract alignment | 4–6 | 2–3 | Drafts S1-02/03/04; fixes 05/06/07 |
| S1-09 | Reuse inventory and bounded pilot simplifications | 2–3 | 1–2 | S1-01; informs all tasks |
| S1-10 | Frozen focused gate and review evidence | 5–7 | 5–7 | S1-02 through 09 |
| **Total** | **Proposed backend Sprint 1** | **47–71** | **32–50** | **79–121 h combined** |

Expected midpoint: **59 development + 41 focused validation = 100 backend hours**. The task-06 range includes the newly checked repository Nginx 64 KiB cap; a Kestrel-only correction would be incomplete for that path. This replaces the earlier broad Sprint 1 placeholder for this expanded contract/design scope; it does not revise historical audit estimates or approve a fixed delivery date. Re-estimate after contract review if scope or fixture complexity changes. Do not add per-task hours again to the total. Tasks 05–07 include their test authoring/local iteration; task 10 covers shared orchestration and one frozen focused acceptance run, not a second full regression budget.

Recommended order after plan approval: 01 + 09; parallel contract drafts 02/03/04 and independent fixes 05/06/07; synchronize 08; complete 10. Prefer one reviewed compatibility/contract checkpoint before code fixes are finalized. No automatic progression into Sprint 2.

## S1-01 — Common architecture alignment

- Requirement IDs: ARCH-001, ARCH-003, ARCH-009, ARCH-029; API-016, API-017.
- Existing implementation: four-project modular monolith; scoped Marketplace/Discovery/identity/profile services; shared MarketplaceDb; existing campaign PaymentOrder and direct InstantOrder aggregates. Existing legacy non-financial routes and financial routes have intentionally different semantics.
- Proposed change: record module/actor/source ownership, compatibility boundaries and design dependencies. Keep one catalogue, one inventory authority and existing provider/pass infrastructure. Distinguish public community demand from a private commercial request. No new service/project/framework or business code for this task.
- Exact expected file: **NEW** docs/GROUDEAL_SPRINT1_ARCHITECTURE_ALIGNMENT.md. Read/reuse unchanged src/GroupBuy.API/Program.cs, src/GroupBuy.Application/Ports.cs, src/GroupBuy.Domain/Models.cs, src/GroupBuy.Infrastructure/Database.cs.
- Database impact: design reference only; no schema, backfill, grant or data change.
- API impact: classify existing/reused/additive/proposed contracts; no new route or legacy removal.
- Cross-repository dependency: frontend architecture/shell/API client remain; agree 82 views can share routes/components and the source discriminator cannot be inferred from a GUID alone.
- Estimate: development 2–3 h; focused review 1–2 h.
- Acceptance: explicit component/owner diagram, existing-to-proposed route crosswalk, no parallel order/payment/stock/pass stack, no fake campaign for a direct demand. Existing customer 1–30 interfaces retain money/enums/auth/error semantics.
- Risks: conflating free-interest rows with paid commitments; interpreting audit approval as production/sprint implementation permission; changing existing source identifiers.

## S1-02 — Commercial demand and quotation contract design

- Requirement IDs: DEM-006, DEM-011, DEM-015, DEM-034, DEM-038; QUO-015, QUO-019, QUO-023, QUO-024, QUO-057, QUO-061, QUO-063, QUO-081. QUO-081 records independent seller selection. Coverage is design in Sprint 1, not completion of these business requirements.
- Existing implementation: DiscoveryDemand/CustomerInterest collect free canonical interest; existing seller opportunities link to seller-created group offers. Existing campaign checkout quote tokens are not competing seller quotations.
- Proposed change: document private Draft/Published request, seller-authorized automatic matching/rule revisions, manual fallback, all-seller comparison and selected quotation conversion contracts. Include quantity/canonical unit, product/custom specification/brand, approved location/radius, requiredAtUtc, fulfillment preference and optional budget; public projections omit private instructions/contact/address.
- Exact expected file: **NEW** docs/GROUDEAL_SPRINT1_DEMAND_QUOTATION_CONTRACTS.md. Read/reuse unchanged src/GroupBuy.Application/DiscoveryContracts.cs, src/GroupBuy.Application/DemandContracts.cs, src/GroupBuy.Application/CheckoutContracts.cs, src/GroupBuy.Infrastructure/DiscoveryDemandService.cs, src/GroupBuy.Infrastructure/Marketplace.Checkout.cs. No C# demand/quote DTO or endpoint file is added in Sprint 1.
- Database impact: paper schema for DemandRequest/Version, SellerPricingRule/Slab/Availability, DemandQuote/Revision/Selection. No migration generated or executed.
- API impact: proposed P-DEM/P-QUO/P-SQ request/response fields, actor/owner checks, pagination, idempotency and reason-coded unavailable/expired/stale/conflict errors. Paths are proposals, never advertised as existing OpenAPI capabilities.
- Cross-repository dependency: FE-DEM-072 through FE-DEM-077 comparison/review/seller/price-validity bindings; backend comparison may not force the cheapest seller or hide alternatives. Frontend validates field presentation, return/recovery and empty/conflict states.
- Estimate: development 8–12 h; focused contract/test-vector review 3–5 h.
- Acceptance: automatic and manual quotations share an immutable commercial response; authorization/rule revision/source/expiry are explicit. Proposed default validity is **30 minutes**, configurable and capped by seller availability, preparation/required fulfillment constraints and request expiry. Do not imply a 30-minute stock hold. If a feasible validity window does not remain, return unavailable rather than fabricate a quote. Selected price is server-authoritative and immutable before payment; edits need a new revision/explicit acceptance, never silent repricing. Manual fallback and privacy/foreign-quote/expired-quote cases have example vectors.
- Risks: unspecified whole-order versus incremental slabs; cross-seller catalogue/spec identity; preparation/cutoff/time-zone semantics; quote expiry during selection. These require recorded design decisions before later implementation, not guessed policies.

## S1-03 — Common order-source and single-seller multi-product design

- Requirement IDs: ARCH-029; DEM-034, DEM-038, DEM-040, DEM-056 through DEM-060, DEM-063; INS-009, INS-010; PAY-012; API-005, API-006.
- Existing implementation: PaymentOrder requires a real CampaignId and supports group pricing/fulfillment; InstantOrder is one seller/variant/location with an existing PhonePe mapping and secure pickup. Group and instant histories are separate.
- Proposed change: design an additive demand/source binding and single-seller multi-product line model beneath the existing direct-purchase aggregate. Keep existing order/payment identities and API adapters. Shared demand membership is provenance; each participating customer still owns an individual order, quantity, price snapshot and payment. No collective payment bucket. Cross-seller checkout is explicitly post-MVP.
- Exact expected file: **NEW** docs/GROUDEAL_SPRINT1_ORDER_SOURCE_DESIGN.md. Read/reuse unchanged src/GroupBuy.Domain/InstantOrders.cs, src/GroupBuy.Domain/PhaseOne.cs, src/GroupBuy.Domain/PhonePePaymentLink.cs, src/GroupBuy.Application/InstantOrderContracts.cs, src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs, src/GroupBuy.Infrastructure/Marketplace.MyOrders.cs, src/GroupBuy.Infrastructure/Database.InstantOrders.cs, src/GroupBuy.Infrastructure/Database.PhonePePaymentLinks.cs.
- Database impact: propose SourceKind, DemandQuoteId/selected revision and InstantOrderLine; define one-line historical backfill, sum reconciliation and null/default semantics. No migration/backfill in Sprint 1. Do not drop the current variant/amount fields or invent a CampaignId.
- API impact: source-qualified references, optional additive line/capability fields and immutable selected totals; existing single-line clients and provider order references continue to work. No new cart/order endpoint implemented now.
- Cross-repository dependency: FE-DEM-072/075/076/077 and accepted cart views need identical source IDs/line totals/conflict recovery. UI cannot construct a global order ID from unrelated histories or submit its own payable amount.
- Estimate: development 7–10 h; focused review 3–5 h.
- Acceptance: explicit legacy/Instant/Group/Demand ID crosswalk; single seller per cart enforced in the specification; one existing payment mapping per aggregate; individually owned shared commitments; immutable pre-payment snapshots; old-client/read/rollback cases and no double-counted header/line hold demonstrated on paper.
- Risks: header-versus-line transitional accounting, payment/refund source mapping, historical descriptions and rollback handling of newly introduced source orders. Cart lines may be separate products, but they may not span sellers.

## S1-04 — Shared inventory reservation design

- Requirement IDs: INV-014, INV-015, INV-016, INV-020 through INV-025, INV-032; DEM-039, DEM-056 through DEM-063; EDGE-008, EDGE-030.
- Existing implementation: InventoryAvailability subtracts campaign allocation and live pending/paid/ready instant commitments from physical stock. Seller-first row/advisory locks, Inventory.Version and transactional cancellation/capture/redemption already exist. Campaign customer holds consume allocated campaign capacity, not another independent physical-stock deduction.
- Proposed change: write the source/line-aware availability invariant, lock ordering, reservation lifecycle and transition matrix. Reuse existing authority; add no competing mutable ReservedStock balance. Specify the later atomic cart/demand extension and how migration avoids counting both legacy headers and lines.
- Exact expected file: **NEW** docs/GROUDEAL_SPRINT1_INVENTORY_RESERVATION_DESIGN.md. Read/reuse unchanged src/GroupBuy.Infrastructure/InventoryAvailability.cs, src/GroupBuy.Infrastructure/Marketplace.Operations.cs, src/GroupBuy.Infrastructure/Marketplace.Checkout.cs, src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs, src/GroupBuy.Infrastructure/Marketplace.PhonePe.InstantPayments.cs, tests/GroupBuy.IntegrationTests/OperationsTests.cs, tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs, tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs.
- Database impact: proposed source/line/version/idempotency constraints only. No ledger/hold table is introduced by default; justify any later reservation record as an extension of existing accounting, never a second stock system.
- API impact: server availability/version/conflict semantics and original operation identity; reads do not reserve. No stock API behavior changes in this design task.
- Cross-repository dependency: FE-QA-030; cart/review/quote UI must handle stale/insufficient/expired state without silently changing seller, quantity, price or issuing duplicate writes.
- Estimate: development 6–9 h; focused invariant/interleaving review 4–6 h.
- Acceptance: worked last-unit race across group allocation/instant/demand/cart; all-or-none multi-line hold; failed/cancelled/expired release once; capture consumes no stock twice; fulfillment decrements physical once; late capture never revives invalid hold; original idempotency key recovers the same operation. Keep fractional/discrete-unit and money precision explicit. A 30-minute quote TTL does not change the existing 10-minute instant hold; proposed effective hold is bounded by existing hold TTL and accepted quote/availability deadlines, pending precise time-rule review.
- Risks: serializing only one product in a multi-line cart, stale reload after lock, reversed lock order, double subtraction of campaign holds, hold expiry versus provider capture. Cancellation/refund entitlement remains an external policy dependency.
## S1-05 — Resolve the zero-commission policy conflict

- Requirement IDs: PAY-034, PAY-035, PAY-036, PAY-037; FE-PAY-027.
- Existing implementation: SellerCommerceService.Overview reads Commerce:Commission keys and falls back to 2%, 3%, 0.5%, 1%. Existing SellerCommerceOverview has four commission fields. No source evidence demonstrates those percentages were deducted from captured money. Existing checkout totals do not establish a seller settlement ledger.
- Proposed change: one immutable MVP policy for 0% transaction commission and ₹0 platform fee; replace overview legacy commission reads/defaults with that policy while retaining existing DTO field names/types. A stale nonzero commission configuration must not override the approved MVP values. No retrospective refunds/repricing, captured-amount changes, tax assumptions or gateway-charge formula is introduced. Gateway/delivery charges remain independently transparent and approval-dependent.
- Exact expected files: **NEW** src/GroupBuy.Domain/MvpCommercialPolicy.cs; **MODIFY** src/GroupBuy.Infrastructure/SellerCommerceService.cs; **NEW** tests/GroupBuy.UnitTests/MvpCommercialPolicyTests.cs and tests/GroupBuy.IntegrationTests/Sprint1CommercePolicyTests.cs. Reuse unchanged src/GroupBuy.Application/SellerCommerceContracts.cs and existing checkout/provider services.
- Database impact: none; no commission/settlement table, migration or financial backfill.
- API impact: GET /api/v1/seller/commerce retains its schema and returns zero for all four commission fields, including non-transacting wholesale metadata. Wholesale transactions remain disabled. No new API or payment activation.
- Cross-repository dependency: FE-PAY-027; frontend seller terms/labels must use approved zero metadata and must not imply gateway/delivery/tax charges are waived. No frontend edit in backend Sprint 1.
- Estimate: development 3–5 h; focused tests 3–4 h.
- Acceptance: default, missing and legacy nonzero configuration cases produce zero commission metadata; common policy platformFeeMinor is zero; route owner/auth checks remain; existing quote/instant amount snapshots and provider mappings unchanged. No invented financial deduction is reversed and no seller payout is claimed implemented.
- Risks: another consumer honoring stale config, treating commission as gateway fee, wholesale wording, later ledger using a different policy. Search all commission/platform-fee usages during implementation and record the reviewed list.

## S1-06 — Resolve image size mismatch through the actual ingress path

- Requirement IDs: INV-007, SEC-014; FE-SEL-165.
- Existing implementation: Program.cs sets Kestrel MaxRequestBodySize to 64 KiB. CatalogImageEndpoints/PngImage advertise/enforce 2 MiB raw PNG, with CRC/dimension/decompression/type checks. Existing First10MediaApiTests uses TestServer, so it does not establish the Kestrel limit. **deployment/nginx.conf also has client_max_body_size 64k.** DevelopmentImageStore refuses production; no durable storage adapter is implemented by this correction.
- Proposed change: retain the 64 KiB general API and webhook budget. Raise the effective limit only for the four authorized PNG upload route shapes: seller product-image slot, seller logo, seller banner, admin category image. Use the actual request-body feature before any body read, plus existing bounded streaming enforcement; an MVC-only annotation is not sufficient evidence for minimal endpoints. Keep authorization/ownership/rate limits/content validation intact. The version-controlled Nginx template needs equivalently scoped upload locations while preserving its common proxy/TLS/header settings. Do not globally raise all APIs or loosen PNG validation.
- Exact expected files: **NEW** src/GroupBuy.API/CatalogUploadRequestLimit.cs; **MODIFY** src/GroupBuy.API/CatalogImageEndpoints.cs and deployment/nginx.conf; **NEW** tests/GroupBuy.IntegrationTests/Sprint1CatalogUploadKestrelTests.cs. Reuse unchanged src/GroupBuy.Infrastructure/PngImage.cs, src/GroupBuy.Infrastructure/CatalogImageService.cs and tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs unless a concrete focused-test concern justifies a reviewed fixture-only addition. Program.cs remains at 64 KiB; no production hosting/config application.
- Database impact: none. Tests use only a fresh verified disposable PostgreSQL instance and synthetic media in an owned temporary root with cleanup. Never touch retained development media.
- API impact: method/route/raw image/png and image DTO unchanged; valid images above 64 KiB through the 2 MiB transport budget become usable. Invalid MIME/content, oversized or foreign-owner writes retain safe 415/400/413/401/403/404 behavior as applicable; 2 MiB is not a waiver of content/dimension/decompression rules.
- Cross-repository dependency: FE-SEL-165; advertise the verified effective 2 MiB raw PNG budget, show actionable 413/content errors, retain auth and no private KYC upload through this public media path.
- Estimate: **development 7–11 h; focused validation 7–11 h**, including the additional discovered Nginx-template boundary. This is the revised estimate used in the final sprint total below.
- Acceptance: actual application pipeline over loopback Kestrel accepts a genuine valid PNG above 64 KiB and within 2 MiB; exercise all four upload route shapes. Over-limit declared-length and chunked bodies reject without unbounded reads; exact-limit behavior distinguishes transport acceptance from invalid PNG validation. Non-image endpoints remain 64 KiB. Reuse existing content/ownership/admin tests. Validate the template syntax and scoped effective proxy path in disposable infrastructure where available; do not claim proxy verification from TestServer or a toy host. Missing ingress tooling must be an explicit acceptance blocker, not a skipped success. Never deploy/reload the template as part of Sprint 1.
- Risks: read-only body-size feature after model binding, proxy cap still lower than app, regex/path normalization/query handling, duplicated proxy directives, boundary fixtures with invalid PNGs, compressed expansion and memory pressure. Reuse existing actual Kestrel process-fixture patterns; do not assume an unverified test-host API exists.

## S1-07 — Correct MinimumReached active campaign predicates

- Requirement IDs: SEL-028, ADM-005; FE-ADM-108.
- Existing implementation: seller/admin active summaries enumerate legacy active states; Marketplace.PhaseOne.FinancialOpen accepts Open and MinimumReached. MinimumReached is omitted from both summary counts.
- Proposed change: share an EF-translatable read predicate and include MinimumReached consistently in both existing active counts. Preserve existing membership for the other statuses in this bounded correction. Document every enum value and its count classification; broader all-financial-state analytics remains a later reporting task, not silently changed here. No campaign transition, paid progress, capacity, price or financial state is mutated to make a dashboard count agree.
- Exact expected files: **NEW** src/GroupBuy.Infrastructure/CampaignReadPredicates.cs; **MODIFY** src/GroupBuy.Infrastructure/Marketplace.Operations.cs and src/GroupBuy.Infrastructure/Marketplace.Administration.cs; **NEW** tests/GroupBuy.UnitTests/CampaignReadPredicateTests.cs and tests/GroupBuy.IntegrationTests/Sprint1CampaignSummaryTests.cs. Reuse unchanged tests/GroupBuy.IntegrationTests/AdministrationTests.cs and OperationsTests.cs.
- Database impact: none; no status backfill or new index unless a measured regression later justifies a separately reviewed change.
- API impact: existing GET /api/v1/seller/dashboard/summary and GET /api/v1/admin/dashboard/summary shapes unchanged; correct counts for MinimumReached. Preserve owner isolation, inactive/private admin governance scope and pagination/query behavior on unrelated routes.
- Cross-repository dependency: FE-ADM-108; seller/admin labels and displayed totals use the corrected backend projections. UI must not count a pending hold as paid or infer campaign success from MinimumReached.
- Estimate: development 3–5 h; focused tests 3–5 h.
- Acceptance: reach MinimumReached through actual synthetic paid commitment APIs; both summaries count it exactly once and existing checkout remains available when capacity/time allow. A truth table covers all current CampaignStatus values, retaining previous classifications except the explicit addition. Wrong seller/guest/customer access and terminal-state exclusion remain. Query stays server-translated and bounded; no compiled Func causing client evaluation/N+1.
- Risks: confusing active count with paid success, unintentionally redefining Successful/Preparing/ReadyForFulfillment, counting two order sources twice, using an untranslatable helper. The definition table exposes remaining reporting gaps for later approval rather than claiming the full dashboard is complete.

## S1-08 — Backend/frontend contract alignment for the accepted 82-view baseline

- Requirement IDs: ARCH-003; API-005, API-006, API-011, API-016, API-017; QUO-023/024/061; DEM-056–064; FE-DEM-072–077, FE-PAY-027, FE-SEL-165, FE-ADM-108, FE-QA-030.
- Existing implementation: both audits already reconcile existing source routes/DTOs and identify P-DEM/P-QUO/P-SQ/P-CART dependencies. The frontend screen inventory contains 65 original roles plus 17 additional views; some can share routes/components.
- Proposed change: one versioned Sprint 1 contract crosswalk: existing endpoint vs proposed contract, source identity, field nullability/string enums/units, error union, authorization/ownership, idempotency/recovery, capability boundaries and 30-minute quote-validity semantics. Use identical synthetic examples across repos; no fake live seller/radius/price data.
- Exact expected files: **NEW** docs/GROUDEAL_SPRINT1_BACKEND_FRONTEND_CONTRACT_ALIGNMENT.md; update the new Sprint 1 demand/source/inventory design documents if review resolves inconsistencies. Existing sixteen audit reports stay unchanged. No frontend implementation file is on the backend change list.
- Database impact: crosswalk to proposed structures only; no migration.
- API impact: document the unchanged three corrected API families and proposed future quote/source/cart contracts. Keep decimal INR versus integer paise, separate history identities and no automatic commerce writes; no new quote/cart route exposed in Sprint 1.
- Cross-repository dependency: frontend owner reviews 82-screen reuse and contract samples; unresolved FE mapping IDs remain explicit rather than guessed. Backend contract design need not wait for a full new UI; review can use documented examples and existing clients.
- Estimate: development 4–6 h; focused schema/sample review 2–3 h.
- Acceptance: documented acknowledgement/discrepancy log for quote/default expiry, selected seller/price, individual shared payments, cart seller boundary, zero terms, upload size and active counts. Mark each contract EXISTING / SPRINT1 CHANGE / FUTURE PROPOSAL. No claim that all 82 screens or commercial demand are implemented.
- Risks: frontend hardcoded totals/fees, treating old purchase review as a complete cart, merging source GUIDs, persisting pickup secrets or auto-retrying selection/payment/pass actions.

## S1-09 — Reuse register and safe pilot simplifications

- Requirement IDs: ARCH-020, ARCH-021, ARCH-022, ARCH-029; API-016/017; INS-009/010; DEM-056–064; INV-024/025; SHR-001–039 as future mandatory scope.
- Existing implementation: reusable discovery/catalogue, free interest, group tiers/checkout/finalization, direct order/provider mapping, shared stock locks, pass/OTP, internal notifications, audit, job retry and test fixtures.
- Proposed change: enumerate reuse unchanged, extension point and owner for each component. State what is deferred to a separately approved sprint and what is mandatory before commercial pilot activation.
- Exact expected file: **NEW** docs/GROUDEAL_SPRINT1_REUSE_AND_PILOT_SCOPE.md. Reuse existing application/test infrastructure unchanged; no replacement framework/project/store or new infrastructure service.
- Database/API impact: none for the register. Any later table/API requires the approved source/stock/permission design rather than a parallel stack.
- Cross-repository dependency: route/component reuse across 82 views, shared quote/selection/error primitives, existing account/order/pickup surfaces. Mandatory Share & Save can start with optional WhatsApp-first share plus copy-link and safe preview/attribution, without rewards or a referral wallet.
- Estimate: development 2–3 h; focused review 1–2 h.
- Acceptance: each mandatory capability has an owner/package and an extension of existing authority; no simplification removes commercial auto/manual quotation, independent seller choice, single-seller multi-product cart, individual shared commitments, stock integrity, free pickup, approved-area delivery, KYC or financial controls.
- Risks: calling missing features “pilot simplification,” merging independent customers into one payment, treating manual settlement/provider approval as already implemented, activating an unconfigured locality or external notification channel.

## S1-10 — Focused testing, evidence and review gate

- Requirement IDs: INV-024/025; PAY-034/035; INV-007; SEC-014; SEL-028; ADM-005; API-011/016/017; EDGE-008/030. The complete-regression release requirement OPS-030 remains open, not satisfied by this task.
- Existing implementation: unit/integration projects, ApiFactory/Setup/verified disposable PostgreSQL fixtures, current media/summary/ownership/concurrency tests, and actual loopback Kestrel process patterns. Historical full-suite failure/sleep/memory evidence is preserved.
- Proposed change: author only necessary focused policy/upload/predicate cases, reuse existing negative/ownership/concurrency cases, record exact frozen-code counts/source hashes/results/cleanup. Contract/source/stock designs get reviewed test vectors; missing demand/cart code is not claimed runtime-tested. No complete regression run in Sprint 1.
- Exact expected files: the new focused test files listed in S1-05/06/07; **NEW** docs/GROUDEAL_SPRINT1_FOCUSED_VALIDATION.md. Reuse existing project/fixture infrastructure. If a shared helper must be extracted, restrict it to **NEW** tests/GroupBuy.IntegrationTests/Sprint1TestSupport.cs; avoid changing BackendTests.cs or weakening existing assertions/deadlines. No new test project.
- Database impact: synthetic setup only inside a newly created, identity-verified disposable PostgreSQL environment; never connect to protected Sprint 5.1 or populated development/Neon databases. Owned processes/data/media cleanup must be checked and recorded.
- API impact: test existing corrected routes through actual auth/current-role/ownership middleware; no test helper is added to shipping API.
- Cross-repository dependency: FE-specific targeted validation belongs to the frontend sprint plan/owner; backend records contract evidence without running or changing complete frontend regression. Backend complete 521 and combined frontend regression remain mandatory later release gates.
- Estimate: development/orchestration 5–7 h; frozen focused validation 5–7 h. No arbitrary promised test count: freeze exact named cases/counts after implementation; zero matching tests is failure, never success.
- Acceptance: scoped build/type/contract compatibility checks as necessary after approved coding; relevant focused unit/PostgreSQL/Kestrel/ingress cases pass with zero unexplained skips or retries, exact failure history retained, unrelated tests untouched, model/migration-source consistency unchanged, no secrets/production strings introduced and owned cleanup complete. If memory/awake/ingress tooling is inadequate, report a blocker rather than weakening tests or repeatedly launching unqualified full runs.
- Risks: TestServer-only false confidence, a toy Kestrel app rather than actual application pipeline, absent proxy tooling, broad test filters running a full suite or matching zero cases, setup timeouts/resource pressure, fixture workers leaking or logs exposing credentials.
## Contract baseline to review in Sprint 1

| Topic | Approved direction / proposed contract boundary | Sprint 1 delivery |
|---|---|---|
| Commercial request | Private per-customer request/version; optional public community link; separate public projection | Contract and privacy/state design only |
| Automatic quote | Seller-authorized rule/revision, quantity/slab/unit, availability/capacity/time, stock and fulfillment eligibility | Input/output/rule invariants and synthetic examples, no engine |
| Manual fallback | Explicit request when automatic matching unavailable; seller-owned revision/withdrawal; customer notification/choice | Contract/state/error design only |
| Quote validity | Proposed default 30 minutes, configurable within real seller/fulfillment/request limits; server clock authoritative | Exact expiry/capping/selection vectors; no configured live sellers |
| Selection/payment | Customer independently chooses; accepted price/fee/source snapshot locked before payment; foreign/stale/expired selection rejected | Source, idempotency and conflict/recovery specification |
| Cart | Single seller, multiple products; one aggregate/payment identity, atomic stock, no hidden seller split | Line/source/backfill design only; multi-seller post-MVP |
| Shared demand | Compatible spec/seller/location/time; individual commitments/orders/payments/fulfillment | Compatibility and attribution-to-individual-order design |
| Stock | Existing seller-first authority; no campaign/header/line double counting; bounded hold independent of quote TTL | Worked invariant/race matrix, later implementation tests specified |
| Money | 0% commission, ₹0 platform fee; gateway/delivery/tax components distinct and transparent | Correct existing commission metadata; do not invent new fee/deduction formulas |
| Pickup/delivery | Free seller pickup; founder delivery only approved areas and transparent configured charges | Preserve current controls; future source extension designed, not activated |
| Sharing | Optional WhatsApp-first sharing mandatory across models; stable safe preview/attribution; no rewards | Preserve future contract/source hooks, not implement Share & Save yet |
| Settlement | Eligible only after fulfillment; T+1/T+2 working days a proposed target subject to provider/legal/calendar approval | No ledger, payout or timeline promise implemented |

Errors for proposed flows must distinguish no eligible seller, no product/spec match, insufficient stock, unsupported quantity, unavailable time, expired quote, stale revision and no manual response. Route names, HTTP statuses and code enums remain proposals until the contract review; never pretend these APIs already exist. Existing 401/403/404/409/429/503 behavior and safe error unions remain compatible.

## Reuse and safe pilot simplifications

- Use one modular monolith, one database, existing ports/Identity/DI and shared stock/payment/fulfillment rules; no new services, queue broker, cache, warehouse or provider migration by default.
- Use a manually approved small catalogue and seller-authorized slabs first; matching can use bounded SQL/approved coordinates without an AI engine or mandatory geospatial extension. Required radius/distance correctness, spec compatibility, operating constraints and privacy cannot be dropped.
- Use one seller per multi-product cart and one existing provider payment; keep each shared-demand customer financially independent. This reduces splitting complexity without removing required multi-product carts.
- Use manual seller verification/review and founder-managed delivery assignment for the small pilot; commercial activation still requires applicable KYC, approved coverage, serviceability and secure OTP/pass controls.
- Use WhatsApp-first optional sharing plus copy-link and safe previews/attribution; do not add wallet/cashback/paid acquisition/gaming. Do not claim plain URL copying satisfies future attribution/conversion requirements.
- Use existing in-app notification records initially while preserving quote/share/status events; external channel delivery needs opt-in/provider approval. No real notification is sent for planning/testing.
- Use bounded source/status projections rather than an analytics warehouse; keep interest, reservation, paid, refunded, fulfilled and settled amounts distinct.
- Preserve current customer pages and route families; reuse forms/compare/review/status/error primitives across the accepted 82 views. Do not force 82 separate routes or create APIs just to match screen count.
- Keep provider settlement fund-flow evaluation parallel to design. Manual operational review is not permission to hold customer funds in an ordinary bank account, bypass a ledger or mark payouts complete without provider evidence.

## Unresolved dependencies and review decisions

These do not block the three bounded source corrections or documentation design, but they block dependent implementation/activation or final contract acceptance where stated:

| Dependency | Owner / required confirmation | Boundary |
|---|---|---|
| Pricing slabs | Founder/sellers: whole-order vs incremental, overlap/boundary semantics, authorized revisions | Do not silently choose a pricing algorithm or claim a seller quote without a rule |
| Quote expiry/availability | Product/operations: configurable bounds, time zone, required-time/cutoff/preparation and selected-order window | Thirty minutes is a default proposal, not a universal availability/stock guarantee |
| Shared commitment repricing | Product/sellers: compatibility, withdrawal, improved-slab consent and pre/post-payment handling | No silent price changes, merged customer payment or unauthorized discount |
| Cancellation/refunds | Founder/provider/legal: paid direct/demand, confirmed seller cancellation, no-show, late capture and fees | Existing guards unchanged; no new entitlement, amount or deadline invented |
| PhonePe marketplace | Provider/founder: submerchant onboarding, bank verification, splits/deferred/conditional payout, reconciliation/commercials | Preferred provider remains; collection/refunds do not prove marketplace settlement |
| Gateway/tax deductions | Provider/qualified tax/legal: approved charges, GST/TCS/TDS/194-O applicability and disclosures | 0% commission/₹0 platform fee already approved; no invented tax or gateway rates |
| Settlement timing | Provider/legal/operations: eligibility, calendar/cutoffs, disputes/reserves/adjustments | T+1/T+2 target only after fulfillment, never guaranteed or implemented in Sprint 1 |
| Pilot locality/delivery | Founder: actual locality, sellers, products, operating owner, coverage and fee | About five sellers/100 customers; no new PIN/coordinates/locality configuration |
| KYC/privacy | Founder/legal/provider: minimum documents, private storage, retention/erasure/consent and agreements | No public image-store reuse for KYC; verification before commercial activation |
| Ingress/storage | Operations: actual hosting body limits/storage adapter; source-template test tooling | No production inspection/change/deploy; Nginx template does not prove Render edge configuration |
| Frontend contract review | Frontend owner: accepted 82-view crosswalk, samples and compatibility | Backend/FE review evidence needed; no frontend source changes from this plan |

For the dashboard correction, the proposed Sprint 1 scope preserves all prior active-state classifications and adds MinimumReached. Broader classifications of other financial phases are explicitly a later reporting decision; review this narrow scope before coding rather than silently redefining business metrics.

## Focused validation plan after implementation approval

1. Establish exact branch/source/test manifest and preserve all previous audit/evidence hashes. Restore/build the required projects once for changed source as necessary; no build/test is run by this planning activity.
2. Verify a newly created isolated PostgreSQL target by actual host/port/database/role identity. Do not inherit arbitrary database environment variables or start an API on a production connection.
3. Run new policy and predicate unit cases; HTTP commission ownership/configuration cases; actual Kestrel upload tests and existing media/auth/ownership cases; seller/admin MinimumReached summary tests. Freeze filters and expected discovered case counts; zero matching cases is a failure. Retain failures rather than retrying them into a green report.
4. Reuse focused existing stock/owner regressions: Inventory_versions_and_concurrent_campaign_submissions_prevent_double_allocation; Seller_dashboard_inventory_and_reservations_are_owner_scoped; First10_group_and_instant_commitments_match_authoritative_inventory; CustomerFinal_unpaid_instant_cancellation_releases_only_its_hold_once. Design vectors for unimplemented demand/cart paths are not claimed as runtime tests.
5. Reuse First10_authenticated_image_API_validates_mime_size_content_ownership_and_admin_policy and Administrative_reads_reject_guests_customers_and_sellers_and_service_forgery. TestServer remains useful for service guards; only real Kestrel/ingress evidence proves transport limits. Query/role/owner tests retain original assertions and deadlines.
6. Validate the repository Nginx template syntax and scoped effective path in disposable infrastructure for the template correction. Actual hosted ingress, media durability and provider UAT remain external release checks; no production reload/deploy is performed.
7. Confirm no model/migration change was introduced. If an unexpected model difference appears, stop and review scope; do not generate a migration as a shortcut. Check API contract compatibility, source/secret/production-connection references, working/cached whitespace and only intended changed files.
8. Verify cleanup of owned processes, disposable data/media and temporary credentials; preserve logs/counts/hashes and failure history. Do not stop unrelated applications or protected resources. If adequate RAM/awake conditions cannot be maintained, report the focused gate blocked rather than relaxing deadlines.

Protected resources remain excluded: container groudeal-sprint51-postgres; volume groudeal-sprint51-postgres-data; database groupbuy_sprint51; network groudeal-sprint51-network; endpoint 127.0.0.1:55432; roles groudeal_sprint51_bootstrap, groudeal_sprint51_migrator, groudeal_sprint51_runtime. Do not connect to Neon or run migrations/normal workers against production. No live payment/refund/payout/OTP or notification.

**Not in this sprint's execution gate:** the complete backend regression, complete frontend regression or a repeat of all previously qualified browser journeys. They remain mandatory release gates later. The latest full backend evidence stays 357 passed / 1 failed / 163 incomplete of 521; focused Sprint 1 success cannot relabel it passed. Any changed test count after later feature work requires the then-current complete suite, not a hardcoded obsolete minimum.

## Sprint acceptance and founder review gate

Sprint 1 is complete only after separate implementation approval and all of the following evidence:

- Architecture/demand/quote/source/stock contracts reviewed, including 30-minute default proposal, authorized price lock, individual shared commitments, single-seller cart and all owner/privacy/expiry/idempotency boundaries.
- Zero-commission fields correct without breaking DTOs or changing captured amounts; general API limit unchanged and authenticated PNG upload budget proven across app/template path; MinimumReached counted consistently with unchanged business transitions.
- Backend/frontend crosswalk acknowledged or exact unresolved issues recorded as blockers, with mandatory product capabilities assigned to later separately approved sprints.
- Focused frozen-code checks pass with actual nonzero counts, no weakened assertions/unexplained skips/unconditional retries; no accidental migrations, production changes or new financial capability claims.
- Sixteen approved audits and earlier evidence preserved, only reviewed files changed, all owned test resources cleaned up and updated Sprint 1 evidence ready for founder review.

Current delivery is **the plan for review only**. No requirement is marked implemented merely because it is designed here. Do not start Sprint 1 coding or Sprint 2 from this document without the respective founder approval.

## Next review action

Review this backend scope, task/file allowlist, revised estimates, contract decisions and acceptance requirements together with the separate frontend Sprint 1 plan. Approving this plan later authorizes only its agreed implementation scope; production migration/hosting/payment activation/commit/push/merge/deployment remain outside this authorization.

## Proposed source and cart compatibility crosswalk

| Source | Existing authority to preserve | Future additive design | Boundary |
|---|---|---|---|
| Group Buy | Real campaign PaymentOrder, campaign tiers/finalization and existing group fulfillment | Source-qualified read projection and later settlement hook | Do not put conditional group participation into a direct cart/payment by inventing CampaignId or bypassing group success |
| Instant Buy | Existing InstantOrder, PhonePe mapping and instant pickup | Single-seller multi-product lines, exact header total and shared stock accounting | Preserve old one-line clients and original payment identity |
| Commercial Demand | No current purchase conversion; reusable direct order/payment/pass pipeline | Selected quote/revision to existing direct aggregate, private request provenance | Never reinterpret public free interest as an order or trust a client amount |
| Shared commercial demand | Free community membership plus future private individual commitments | Separate customer-owned order/payment/fulfillment per commitment | Combined quantity does not merge customers or silently reprice captured orders |

Recommended pilot cart boundary for founder contract review: one seller, one currency and one compatible fulfillment mode/location or approved delivery address per checkout. Keep group participation separate from direct purchases; no automatic mixed group/direct payment. Demand quote-to-order can reuse the same direct infrastructure without requiring a mixed-source cart UI. Record the allowed instant/quoted-line composition explicitly before later cart implementation; do not silently infer it from single-seller approval.

Recommended expiry specification for review: effective quote validity is the earlier of issuedAt + configured TTL (default proposal 30 minutes), request expiry and the latest feasible seller/fulfillment acceptance cutoff. Define that cutoff using actual hours/preparation/required-time constraints. Accepted-order hold remains separately bounded by the existing hold TTL and feasible quote/availability window; insufficient provider-supported payment time must reject or requote, not extend stock/price silently. Existing late-capture compensation rules remain authoritative until separately approved changes.

## Exact future backend file allowlist

The following are expected **after detailed-plan approval**, not files changed by this planning turn. All resolve under D:/Manoj/Group-Buy/Group-Buying Backend. Existing read-only reuse files named in the tasks are not implicitly on the mutation list. Additions beyond this list require an explained scope update; do not overwrite the sixteen audits.

| Proposed action | Exact absolute path | Owner task |
|---|---|---|
| Modify | D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/SellerCommerceService.cs | S1-05 |
| Modify | D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.API/CatalogImageEndpoints.cs | S1-06 |
| Modify source template only; never apply to a host | D:/Manoj/Group-Buy/Group-Buying Backend/deployment/nginx.conf | S1-06 |
| Modify | D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/Marketplace.Operations.cs | S1-07 |
| Modify | D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/Marketplace.Administration.cs | S1-07 |
| New source | D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Domain/MvpCommercialPolicy.cs | S1-05 |
| New source | D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.API/CatalogUploadRequestLimit.cs | S1-06 |
| New source | D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/CampaignReadPredicates.cs | S1-07 |
| New test | D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.UnitTests/MvpCommercialPolicyTests.cs | S1-05 |
| New test | D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.UnitTests/CampaignReadPredicateTests.cs | S1-07 |
| New test | D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1CommercePolicyTests.cs | S1-05 |
| New test | D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1CatalogUploadKestrelTests.cs | S1-06 |
| New test | D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1CampaignSummaryTests.cs | S1-07 |
| Optional new helper only if existing helpers are insufficient | D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1TestSupport.cs | S1-10 |
| New design document | D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_SPRINT1_ARCHITECTURE_ALIGNMENT.md | S1-01 |
| New design document | D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_SPRINT1_DEMAND_QUOTATION_CONTRACTS.md | S1-02 |
| New design document | D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_SPRINT1_ORDER_SOURCE_DESIGN.md | S1-03 |
| New design document | D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_SPRINT1_INVENTORY_RESERVATION_DESIGN.md | S1-04 |
| New alignment document | D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_SPRINT1_BACKEND_FRONTEND_CONTRACT_ALIGNMENT.md | S1-08 |
| New reuse document | D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_SPRINT1_REUSE_AND_PILOT_SCOPE.md | S1-09 |
| New validation evidence document | D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_SPRINT1_FOCUSED_VALIDATION.md | S1-10 |

No application/test/config file in this table is created or edited now. Program.cs keeps its global body cap; existing DTO/project/package files need no speculative changes. New business entity/migration files are excluded from Sprint 1 implementation. Frontend paths belong to its separate plan, not this allowlist.

## Planning verification

The final planning check verifies all sixteen audit hashes above, unchanged tracked backend source/index/HEAD, preserved existing eight backend audit files and no new repository file except this plan. No build, test, complete regression, migration or production action is performed. Previous validation evidence is not rerun or relabeled.

**Status: plan prepared for founder review; coding awaits review of this detailed plan.**

COMBINED MVP AUDIT APPROVED — PREPARE SPRINT 1 IMPLEMENTATION PLAN
