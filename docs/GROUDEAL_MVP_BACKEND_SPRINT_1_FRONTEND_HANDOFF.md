# Backend Sprint 1 frontend handoff

Date: 2 December 2026, Asia/Calcutta. Backend baseline `0be9194246cba2af923013515b3108023010c3f1`, branch `feature/physical-market`. No frontend file changed. This is a handoff for frontend alignment and founder review; it does not record frontend acceptance or production readiness.

## Existing APIs with changed behavior

| API | Request/authorization | Response change | Frontend action |
|---|---|---|---|
| GET `/api/v1/seller/commerce` | Existing authenticated active seller; no sellerId selector | Same SellerCommerceOverview DTO; all four decimal commission percentages are `0`, even if obsolete Commerce:Commission settings exist. Wholesale transactions remain disabled. | Remove any fallback to 2/3/0.5/1%; show 0% commission. Do not equate commission with delivery/provider charges. |
| GET `/api/v1/seller/dashboard/summary` | Existing seller ownership scope | Same SellerSummaryResponse; activeCampaigns includes MinimumReached along with all previously active states | Use backend count; do not derive active state from an incomplete frontend list. |
| GET `/api/v1/admin/dashboard/summary` | Existing admin authorization/MFA/current role | Same AdminSummaryResponse; activeCampaigns uses the same predicate, with existing admin-wide scope | Preserve role guards and historical/private records. |
| PUT `/api/v1/seller/products/{id:guid}/images/{slot:int}` | Owning approved active retail seller; slot 0–9; optional altText ≤200 chars | Raw PNG up to and including 2,097,152 bytes now reaches the existing validator through real Kestrel and source Nginx template | Send raw bytes with `Content-Type: image/png`, not multipart/base64 JSON. Use canonical dashed UUID paths. |
| PUT `/api/v1/seller/profile/logo` and `/banner` | Same seller policy; optional bounded altText | Same ImageReference; scoped transport correction only | Same PNG client validation and server error handling. |
| PUT `/api/v1/admin/categories/{id:guid}/image` | Admin only; existing category | Same ImageReference; scoped transport correction only | Seller cannot upload category image. |

Image response remains `{id,url,contentType,width,height,byteLength,sortOrder,altText}`. Existing GET `/api/v1/media/{id:guid}` and DELETE routes remain. MIME, PNG CRC/structure, 1–4096 pixel dimensions, RGB/RGBA 8-bit noninterlaced format and ≤32 MiB decoded pixels are unchanged. Invalid PNG is 400 `invalid_image`; invalid metadata 400; wrong MIME 415 `unsupported_image_format`; over-limit body 413; missing/foreign resource 404; guest 401; wrong role 403; unavailable media storage 503 `media_unconfigured`. Application business errors use ProblemDetails/code/traceId; ingress-generated 413 may be HTML/empty and must be handled by HTTP status. Do not promise a JSON error from every proxy.

The general API request cap stays 65,536 bytes. No global 2 MiB JSON budget. Nginx changes are repository template changes only: actual hosting/edge limits still need separate release validation. Development media is not a durable production adapter. Do not enable uploads in production on the strength of this source correction alone.

Authentication precedes the larger endpoint budget. Normal-size unauthorized PNG requests return the existing 401/403; a large unauthorized body can be closed by Kestrel's default drain limit, observed as a Nginx 502. This rejects the request and does not grant access. Do not assume every oversized unauthenticated upload produces a JSON authentication error or blindly retry a binary write after an ambiguous transport response. Stable hosted rejection mapping is a later ingress hardening/acceptance check; this sprint preserves the global cap.

## Unchanged existing purchase contracts

Traceability: API-005/006/011/016/017; FE-DEM-072/073/075/076/077; FE-PAY-027; FE-SEL-165; FE-ADM-108; FE-QA-030.

Existing group checkout quote request selects quantity/fulfillment/address; response carries server-authoritative `SubtotalMinor`, `DeliveryFeeMinor`, `TotalMinor`, `MaximumAuthorizedAmountMinor`, expiry/serverTime and protected QuoteId. Confirm/recover/status retain their existing provider identities/idempotency. Do not confuse this quote with a multi-seller commercial quotation. Paid participation is not campaign success or completed fulfillment.

Existing instant order creation accepts variant/location/quantity/idempotency key. Instant DTO `unitPrice`/`totalAmount` are decimal **INR**, while group/payment/refund `*Minor` fields are integer **paise**. Preserve this compatibility boundary; do not multiply an already-minor value or round quantity through floating point. Current instant workflow is one variant, one seller, seller pickup. No new cart/instant delivery/Preparing state is introduced.

Current community demand response remains `isFree:true`, `guaranteesFulfillment:false`. Existing public demand membership is not a commercial order, stock reservation, payment commitment or seller quote. Use actual existing endpoints from the preserved API inventory; do not bind new UI to proposed routes as though implemented.

MinimumReached remains purchasable according to existing FinancialOpen behavior. The active summary predicate is Scheduled/Open/TargetReached/**MinimumReached**/AwaitingSellerConfirmation/Confirmed/FulfillmentInProgress. Draft/PendingApproval/Completed/Expired/Cancelled/Failed/Finalizing/Successful/Preparing/ReadyForFulfillment classifications are unchanged. Broader financial-phase reporting requires an explicit later metric decision. Counts are not paid progress, available stock or payable balances.

## Future contract alignment — design only

See `GROUDEAL_MVP_BACKEND_SPRINT_1_CONTRACTS.md` for exact proposed payload/state/ownership/error and transaction contracts. Commercial demand/automatic+manual quotes/revisions/selection/cart/source discriminator are **not implemented endpoints**. Do not add fake-success UI, hardcoded sample quotes or customer-supplied authoritative prices.

| Concern | Alignment required before later implementation |
|---|---|
| Demand specification | Private commercial request separate from optional public community identity; exact quantity/unit/spec/brand/time/location/preferences |
| Quotes | Same snapshot for seller-authorized automatic/manual offers, customer independently selects seller; competing seller prices/private customer fields not exposed to other sellers |
| Validity | Proposed configurable default 30 minutes bounded by actual availability/cutoff; display server-derived effective expiry/serverTime; countdown is advisory; quote lifetime is not hold lifetime |
| Price/fees | Immutable accepted snapshot before payment; 0% commission/₹0 platform fee; separate approved delivery/gateway/statutory components; no invented rates |
| Source | Proposed `{source:GroupBuy|InstantBuy|Demand,id}`; retain existing real order/provider/pass identity and owner checks; separate histories until reviewed additive projection |
| Cart | Later single-seller multi-product checkout, one compatible currency/fulfillment; no multi-seller or implicit group/direct mixing |
| Reservations | GET/compare/share never reserves; explicit selection/checkout under existing stock locks; stale stock/expiry/key mismatch conflicts recover original intent |
| Errors/recovery | Proposed typed stale/expired/superseded/stock/idempotency errors plus existing 401/403/404/429/503; explicit recovery after lost response; never create another charge automatically |
| Sharing | Mandatory optional WhatsApp-first Share & Save, public safe projection and later attribution; no forced sharing, referral wallet/cashback/platform-funded discounts |

No payment/pass/OTP in URLs, localStorage, caches, analytics or logs. Secret issuance/rotation is an explicit write, not a GET/reload/back-navigation effect or blindly retryable request. Customer cannot self-complete; seller cannot mark founder home delivery delivered. Services use service redemption semantics. Server remains authoritative for serviceability and production coverage remains unconfigured/fail closed.

## Frontend review checklist and next boundary

Review zero values without client fallback, both active count DTOs, exact PNG raw request/error status handling, money units, owner/role failures and no-autowrite navigation. Retain existing customer 1–30 tests and later combined frontend/backend release gates. The accepted 82-screen baseline remains subject to view reuse, not permission to omit mandatory capabilities.

Frontend owner acknowledgment and final screen-level crosswalk are pending external alignment. No frontend test suite was run in this backend sprint. Sprint 2 needs separate founder authorization and resolution of slab/shared commitment/selected-order validity/cart composition policies; provider/legal/tax/settlement/service-area approvals stay open.
