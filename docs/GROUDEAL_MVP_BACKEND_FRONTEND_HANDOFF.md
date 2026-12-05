# Groudeal MVP backend handoff for separate frontend audit

Audit date: 2026-12-02 (Asia/Calcutta). Branch feature/physical-market; commit 0be9194246cba2af923013515b3108023010c3f1; initial working tree clean. Origin matches github.com/manoj569/Groudeal-Backend. Static audit/planning only: no build/test rerun, DB connection, migration generation/execution, worker start, frontend edit, production/config change, commit, push or deployment. Only the eight named Markdown reports are deliverables.

EXISTING means mapped in source, not deployed/provider-approved. PROPOSED means unimplemented planning. Source links refer to this frozen baseline. Historical passes are not new qualification. Full 521-case gate remains deferred: 357 passed, one setup/registration failure spanning Windows sleep, 163 incomplete. Never classified passed.

## Existing contracts to preserve

Use API_INVENTORY for existing method/route/auth/DTO/validation/errors/paging/ownership/idempotency and exact source. Customer 1–30 binds existing auth/profile/address/support/notifications, public discovery/catalogue/storefront, campaign quote/checkout/recovery, separate histories and secure passes. Do not invent existing cart, competing quotes, settlements, bank/KYC, share attribution, reviews or erasure endpoints.

Instant decimal money is INR; group/refund minor is paise. PageResponse items/page/pageSize/total is per source. Never invent combined orderCount/global ordering. Current display catalogue values plus stored price snapshots are not an immutable tax invoice.

Short-lived tokens/current-role/version, real OTP/Google/consent approval and distinct 401/403/404 remain. GETs are read-only/no-store; deep-link/auth return and refresh must not trigger order/checkout/cancel/pass writes.

Pass issuance rotates secrets and is NOT automatically retryable. No pass/OTP in URL/storage/cache/analytics/logs. Group opaque lookup exists; instant scan binds selected order. Customer cannot self-complete; seller cannot mark founder delivery Delivered. Services remain entitlement redemption, not physical delivery.

## Revised feature boundaries

Create Demand currently means free interest, not paid quotation purchasing. Commercial private draft/time/radius/compare/select/shared commitment flows need explicit new capabilities. Group checkout quote is for one selected campaign, not competing sellers; paid participation is not campaign success; pending holds never represent paid progress. No lower-price promise without seller authorization.

Instant Buy is currently one variant/one seller/pickup only. Do not invent cart, instant delivery, Preparing ETA, paid cancellation or tax invoice. Never display non-zero commission defaults as approved policy. Missing capability is honestly unavailable, not a fake success state.

Public shares require an approved stable frontend HTTPS origin, opaque backend resolution and privacy-safe product/campaign/demand preview. Requested www.groudeal.com is not verified live by this audit; no DNS/CORS/sitemap/robots/frontend SEO change. Keep public metadata free of customer contacts, addresses, private instructions, payment/pass credentials and sensitive identifiers.

No seller/admin action may be implemented only in frontend. Follow all 65 readiness rows and additional quote/cart/KYC/settlement/dispute/share flows. New DTO decisions must cover source discriminator, nullability, money units, UTC/local display, stale version/expiry conflicts, recovery/poll limits, body/error unions and idempotency scope.

## PROPOSED APIs — not existing

| Package | Conceptual routes | Actor | Required semantics | Data | Dependency |
|---|---|---|---|---|---|
| P-DEM | POST/GET/PATCH /api/v1/demand-requests; /{id}/publish; /{id}/cancel | Customer owner | Private draft/spec/unit/time/location/radius/preferences/budget; version checks | DemandRequest/Version; optional community FK | 02 |
| P-QUO | GET /api/v1/demand-requests/{id}/quotations; POST /{id}/quote-requests; POST /quotations/{quoteId}/select | Customer owner | Independent seller comparison, typed no-quote reasons; atomic snapshot/expiry/stock check | DemandQuote/Revision/Selection; existing instant source bridge | 02 |
| P-SQ | GET /api/v1/seller/demand-requests; POST /{id}/quotations; /quotations/{id}/withdraw; PUT /pricing-rules/{id} | Seller owner | Manual versions before selection; private competing quotes; authorized slabs/hours/capacity | SellerPricingRule/Slab/Availability | 02 |
| P-CART | POST/GET/PATCH /api/v1/me/cart; POST /cart/checkout | Customer; single seller | One existing order/provider identity; atomic sorted-line holds; server totals | InstantOrderLine/cart if approved; legacy one-line backfill | 03 |
| P-SHARE | POST /api/v1/shares; GET /api/v1/public/shares/{publicId}; POST /shares/{id}/visit | Creator owner; public safe projection | Opaque expiry/target checks; dedup/self/refund attribution policy; no rewards | ShareLink/Attribution/Conversion | 04 |
| P-KYC | Seller private document upload-intent/list/submit; admin review actions | Seller owner; permitted reviewer | Private storage/type/size/malware/expiry; minimal masked bank/KYC | SellerDocument/Review/BankAccount | 05 |
| P-ADM | Admin customer/seller governance, catalogue moderation, support/dispute/quote review | Admin MFA + named permission | Expected version, reason, immutable audit; no arbitrary money/price edits | Permission/Dispute/SupportMessage/ModerationDecision | 06 |
| P-SET | GET /api/v1/seller/settlements; GET /{id}; admin approve/retry/reconcile | Seller reads; financial operator approvals | Fulfilled-only net payable, zero fees, original idempotent payout, refund/dispute adjustments | SellerLedgerEntry/Settlement/Item/Payout/Event | 07 |
| P-DEL | Admin manual assignment/read; additive instant/demand delivery actions | Admin operations; customer owns reads | Approved area/fee only, no seller Delivered bypass, existing OTP/retry rules | DeliveryAssignment and existing fulfillment source binding | 03/07 |
| P-CUS | Approved password recovery, erasure request, completed-order reviews, support reply | Customer owner/support permission | Non-enumeration, unique completed-order review, retention holds | Identity tokens; ErasureRequest/OrderReview/SupportMessage | 05/08 |
| P-NOT | Notification preference/channel consent/diagnostics | Recipient owner/scoped operator | Transactional event/dedupe, bounded delivery attempts, opt-in only | Reuse internal_notifications; Preference/DeliveryAttempt | 02/07 |
| P-ANA | Seller/admin source/status/period analytics projections | Seller owner/reporting permission | Interest != hold != paid != fulfilled; refunds/net denominators defined | Query indexes/facts only after definitions; no warehouse | 06 |

## Separate frontend acceptance

Preserve customer 1–30 regression, then add independently approved quotation comparison/shared commitments/cart/seller/admin/private KYC/settlement/share flows. Test no-autowrite Back/Forward/reload, wrong owner, expiry/replay/response loss. Seven current isolated journeys prove current paths only, not missing revised requirements or hosted live provider capability.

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

