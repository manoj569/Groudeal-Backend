# Backend Sprint 1 implementation report

Date: 2 December 2026 (Asia/Calcutta). Repository: `D:/Manoj/Group-Buy/Group-Buying Backend`; branch `feature/physical-market`; baseline/retained HEAD `0be9194246cba2af923013515b3108023010c3f1`. Founder implementation approval is the attached “BACKEND SPRINT 1 IMPLEMENTATION APPROVAL”; the approved detailed plan remains unchanged.

At entry, no tracked changes or staged changes existed. The eight backend audit reports and approved plan were already untracked; they are preserved and are not Sprint 1 implementation additions. The sixteen backend/frontend master audit SHA-256 values in the approved plan were verified. Existing historical validation evidence is retained. No frontend files are modified.

## Task-by-task delivery

| Task | Requirement IDs | Result and acceptance boundary |
|---|---|---|
| S1-01 Common architecture | ARCH-001/003/009/029; API-016/017 | Modular monolith retained. CONTRACTS maps existing Domain/Application/Infrastructure/API, customer identity, community interest, direct/group order, payment, stock and fulfillment authorities. No new service/framework. |
| S1-02 Demand/quotation contracts | DEM-006/011/015/034/038/039/040/052–064; QUO-015/019/023/024/057/061/063/081 | CONTRACTS defines private request, seller-authorized automatic/manual rule/revision, customer selection, immutable snapshot, proposed routes/payloads/errors, 30-minute configurable default, availability cutoff, expiry/stock/replay/no-quote fallback. Design only; slab semantics explicitly unresolved. |
| S1-03 Common source/cart | INS-009/010; ARCH-029; API-017 | Proposed source-qualified reference, real campaign PaymentOrder versus existing InstantOrder bridge, additive provenance/lines/backfill and single-seller multi-product transaction design. No fake campaign, new payment rail or complete cart implementation. |
| S1-04 Shared inventory | INV-014–025/032; FE-QA-030 | Existing free-stock formula, seller-first locking, sorted variant locks, no campaign double subtraction, all-line atomicity and exactly-once release/consume documented. No new stock counter or schema. |
| S1-05 Zero commission | PAY-034/035/036/037/038; FE-PAY-027 | Immutable MVP constants 0% commission/0 paise customer platform fee; seller overview four rate fields all zero independent of stale config. Captured amounts and financial processing unchanged. |
| S1-06 PNG transport | INV-007; SEC-014; FE-SEL-165 | Endpoint filter sets request feature budget to 2 MiB before read for catalog PUTs only; Nginx source template matches those paths with 2m. Global 64 KiB, guards and PNG decoder unchanged. Real transport evidence in VALIDATION. |
| S1-07 Active summary | SEL-028; ADM-005; FE-ADM-108 | One EF-translatable active-summary predicate adds MinimumReached for seller/admin summaries; all other status classifications and ownership scopes preserved. Paid sandbox transition and later checkout covered. |
| S1-08 Frontend contract alignment | API-005/006/011/016/017; FE-DEM-072/073/075/076/077 | FRONTEND_HANDOFF distinguishes existing changes, unchanged units/security and future proposals. Frontend acknowledgment/screen-level review pending externally; no frontend edits. |
| S1-09 Reuse/pilot simplification | ARCH-009/029; INV-024; mandatory three models/Share & Save | Existing catalog/orders/payment recovery/passes/audit/notifications reused. One seller/cart and founder-managed approved-area delivery; no enterprise infra. Mandatory quotes, individual shared commitments, multi-product cart and optional sharing retained in later scope. |
| S1-10 Focused acceptance | API-011; SEC-014; OPS-030 | Restore/build, focused units/PostgreSQL/real Kestrel/Nginx, model/dependency/security/whitespace and cleanup evidence in VALIDATION. Full backend/frontend regressions deliberately deferred release gates. |

## Zero-commission correction

`SellerCommerceService.Rate` was the sole runtime `Commerce:Commission` configuration consumer: it exposed 2/3/0.5/1% defaults. It is replaced by `MvpCommercialPolicy.CommissionPercent` across the existing four DTO fields. The no-longer-needed constructor configuration dependency is removed; DI still resolves the service. `CustomerPlatformFeeMinor=0` records the approved customer policy without altering historical payment calculations or adding a fee field to old DTOs.

Existing group authorization remains checked `Minor(unitPrice*quantity) + deliveryFee`; existing instant total remains its stored direct price/quantity calculation. No commission deduction/settlement workflow was found or introduced. Delivery/gateway/statutory charges are separate, subject to approved terms; no new charge or rate is fabricated. Wholesale transactions remain disabled and public storefront eligibility unchanged.

## Image transport correction

`CatalogUploadRequestLimit` sets `IHttpMaxRequestBodySizeFeature.MaxRequestBodySize` to `PngImage.MaximumBytes` inside the endpoint filter before the handler reads the raw body. It fails clearly if the feature is already read-only. TestServer may lack the feature; the handler retains content-length and streaming bounds regardless. Authentication/authorization/rate middleware still precedes endpoint execution.

Only seller product image/logo/banner and admin category image PUT registrations use the filter. The global Program.cs limit stays 64 KiB. Nginx retains 64k globally and uses one anchored catalog-path location with 2m; proxy/TLS/rate/security headers are inherited from the server by both normal and upload locations. No live template is applied. Request-size exceptions do not grant resource ownership or accept arbitrary image content. Exact PNG boundary/over-limit/chunked transport is covered by real Kestrel and isolated Nginx tests.

The existing validator still checks PNG signature/chunk types/order/CRC/EOF, 1–4096 dimensions, noninterlaced 8-bit RGB/RGBA, bounded decompression and ≤32 MiB decoded pixels. Existing service guards retain seller/category ownership, active approved retailer, slot/alt validation, serialized replacement, audit and cleanup. Production durable image storage is still unavailable and remains a release blocker.

## MinimumReached correction

`CampaignReadPredicates.ActiveSummary` is an expression translated by EF, not a client-side delegate in queries. SellerSummary still scopes campaigns to its owned seller; AdminSummary still requires admin and counts all existing records. Existing active states are preserved and MinimumReached is added. Lifecycle, payment acceptance, campaign history, refunds, stock and completion are unchanged.

Other status predicates were reviewed: FinancialOpen already accepts Open/MinimumReached; seller product deactivation protects broader outstanding financial/fulfillment states; DueCampaigns and operations zero-commitment health metric are different lifecycle/invariant predicates, not equivalent active dashboard counts. They are deliberately not replaced by this read classification. Finalizing/Successful/Preparing/ReadyForFulfillment remain excluded from this narrow summary, requiring later explicit reporting policy if changed.

## Database and API impact

No business entity/property/mapping/snapshot or migration source is changed. No migration is generated. Tests apply the **existing** migration chain only to newly created disposable `groupbuy_test_<uuid>` databases in their own fresh PostgreSQL cluster; no existing/protected/production database is connected. Pending-model-change verification is recorded separately in VALIDATION.

No route or public DTO shape is added/removed/renamed. Existing rate values/count semantics and actual upload transport limits change as described. Current order/payment/pass identities, decimal-INR versus integer-paise contracts and ownership/error boundaries are preserved. Future demand/cart/source/schema/API proposals are explicitly non-runtime contracts.

## Exact implementation file manifest

All paths below are relative to `D:/Manoj/Group-Buy/Group-Buying Backend` (absolute workspace root above). They are the complete intended Sprint 1 deliverables, separate from the nine pre-existing untracked audit/plan files.

| Action | Path |
|---|---|
| Modified | [src/GroupBuy.Infrastructure/SellerCommerceService.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/SellerCommerceService.cs>) |
| Modified | [src/GroupBuy.API/CatalogImageEndpoints.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.API/CatalogImageEndpoints.cs>) |
| Modified source template | [deployment/nginx.conf](<D:/Manoj/Group-Buy/Group-Buying Backend/deployment/nginx.conf>) |
| Modified | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/Marketplace.Operations.cs>) |
| Modified | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/Marketplace.Administration.cs>) |
| New | [src/GroupBuy.Domain/MvpCommercialPolicy.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Domain/MvpCommercialPolicy.cs>) |
| New | [src/GroupBuy.API/CatalogUploadRequestLimit.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.API/CatalogUploadRequestLimit.cs>) |
| New | [src/GroupBuy.Infrastructure/CampaignReadPredicates.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/src/GroupBuy.Infrastructure/CampaignReadPredicates.cs>) |
| New test | [tests/GroupBuy.UnitTests/MvpCommercialPolicyTests.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.UnitTests/MvpCommercialPolicyTests.cs>) |
| New test | [tests/GroupBuy.UnitTests/CampaignReadPredicateTests.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.UnitTests/CampaignReadPredicateTests.cs>) |
| New test | [tests/GroupBuy.IntegrationTests/Sprint1CommercePolicyTests.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1CommercePolicyTests.cs>) |
| New test | [tests/GroupBuy.IntegrationTests/Sprint1CatalogUploadKestrelTests.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1CatalogUploadKestrelTests.cs>) |
| New test | [tests/GroupBuy.IntegrationTests/Sprint1CampaignSummaryTests.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1CampaignSummaryTests.cs>) |
| New isolated transport helper | [tests/GroupBuy.IntegrationTests/Sprint1TestSupport.cs](<D:/Manoj/Group-Buy/Group-Buying Backend/tests/GroupBuy.IntegrationTests/Sprint1TestSupport.cs>) |
| New report | [docs/GROUDEAL_MVP_BACKEND_SPRINT_1_IMPLEMENTATION.md](<D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_MVP_BACKEND_SPRINT_1_IMPLEMENTATION.md>) |
| New report | [docs/GROUDEAL_MVP_BACKEND_SPRINT_1_CONTRACTS.md](<D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_MVP_BACKEND_SPRINT_1_CONTRACTS.md>) |
| New report | [docs/GROUDEAL_MVP_BACKEND_SPRINT_1_FRONTEND_HANDOFF.md](<D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_MVP_BACKEND_SPRINT_1_FRONTEND_HANDOFF.md>) |
| New report | [docs/GROUDEAL_MVP_BACKEND_SPRINT_1_VALIDATION.md](<D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_MVP_BACKEND_SPRINT_1_VALIDATION.md>) |
| New report | [docs/GROUDEAL_MVP_BACKEND_SPRINT_1_RELEASE_BLOCKERS.md](<D:/Manoj/Group-Buy/Group-Buying Backend/docs/GROUDEAL_MVP_BACKEND_SPRINT_1_RELEASE_BLOCKERS.md>) |

The latest approval requests five reports, so the seven draft design-document topics in the older plan are consolidated into these five rather than creating duplicate architecture/handoff documents. The optional test helper is justified by valid exact-boundary PNG generation, chunked transport and owned Nginx lifecycle, not a new application abstraction. No package/project change is needed.

## Validation, elapsed time and next approval

Use VALIDATION for final counts, failed-attempt history, exact evidence directories, hashes, cleanup, clock interval and verdict. RELEASE_BLOCKERS retains full regression, provider/legal/tax/KYC/settlement/storage/area and later mandatory feature dependencies. Sprint 2 has not started; a separately estimated and authorized plan is required after founder/frontend contract review.

Final focused acceptance: **18 unit + 11 PostgreSQL/integration cases passed; 0 failed; 0 skipped**. Restore/build, EF model, dependency/security/whitespace/preservation and owned-resource cleanup checks passed. Runtime ingress evidence is real Kestrel plus Nginx HTTP loopback body testing with separate SSL-template syntax validation; hosted TLS is not claimed. Failed diagnostic attempts and the oversized unauthorized-body 502 limitation are retained in VALIDATION/FRONTEND_HANDOFF.

Actual measured execution through final verification/cleanup: **39 minutes 20 seconds**, 16:20:49–17:00:09 IST on 2 December 2026; closing formatting follows that snapshot. This is not an engineering-hour commitment. No remaining bounded Sprint 1 implementation blocker; external release gates and founder/frontend review remain open.

BACKEND SPRINT 1 COMPLETE — READY FOR FRONTEND ALIGNMENT AND FOUNDER REVIEW
