# Screens 21–30 customer API handoff

Base `/api/v1`. Bearer JWT authentication; Customer or Seller policy as specified below, with current account/role checks. JSON uses camelCase, string enum names, UUID strings and ISO-8601 UTC times. Decimal amounts on instant order/payment DTOs are **rupees**; refund AmountMinor is **paise**. Never combine those without conversion. Server time/state is authoritative. All protected responses are no-store. GET has no request body; the action POSTs below have no body unless specified.

Contracts are implemented for Phase 3 planning. Overall readiness is **NO-GO FOR PHASE 3 FRONTEND INTEGRATION** until the clean full-suite gate in the validation report is satisfied. Focused 37/37 passed; the completed full invocation was 515/517. Hosted provider verification and production activation remain separate dependencies.

## Precise screen mapping

| Screen | Existing API to retain | Phase 2 binding |
|---|---|---|
| 21 | GET `/me/checkouts/{id}` and existing recovery for group; GET `/me/instant-orders/{id}` | Instant GET `/me/instant-orders/{id}/payment-status` now adds safe provider/checkout information. Poll owned state; redirect query parameters are never proof of payment. |
| 22 | GET `/me/orders/{id}` → MyOrderDetail; GET `/me/instant-orders/{id}` | New instant display and milestone fields. Group `order.group` remains independent of `paymentStatus`. Public deal/catalog media can supply current images when available. |
| 23 | GET `/me/orders?page=&pageSize=&status=&search=`; GET `/me/instant-orders?page=&pageSize=` | Instant list adds optional `status`. Keep independent totals/pages and source labels. No global cross-source ordering promise. |
| 24 | Same owned details; group GET `/mvp/customer/fulfillments/{fulfillmentId}` for actual instructions/address/fulfillment | Render instant createdAtUtc, paidAtUtc, readyAtUtc, completedAtUtc and cancelledAtUtc only when present. No Preparing milestone/ETA exists for instant orders. |
| 25 | Group POST `/mvp/customer/fulfillments/{id}/pass` and legacy owned pickup flow retained | Instant POST `/me/instant-orders/{id}/pickup-pass`; seller queue, ready and redeem endpoints below. |
| 26 | Group POST `/mvp/customer/orders/{id}/cancel`; legacy POST `/me/reservations/{id}/cancel`; group detail refunds | Existing POST `/me/instant-orders/{id}/cancel` remains unpaid only; new owned GET `/me/instant-orders/{id}/refunds`. |
| 27 | GET `/me/notifications/?page=&pageSize=&unreadOnly=`; POST `/me/notifications/{id}/read` | New unread-count/read-all and optional instant metadata below. |
| 28 | Existing auth `/auth/me` and `/me` profile/identity APIs, GET `/me/overview`, existing `/me/addresses` CRUD/default | No duplicate account/address API. Overview orderCount currently counts group PaymentOrders; use separate histories for complete order totals. |
| 29 | GET/POST `/me/support-tickets`, GET `/me/support-tickets/{id}` | Retain existing owned contracts; no orderId/replies field. |
| 30 | Static frontend | No API. See wording review below. |

Group MyOrders detail already exposes package product/variant/unit, seller label, quantity, money/payment/campaign/fulfillment state, real timeline, cancellation and refund records. Existing checkout status includes provider order/payment references when supported, expiry and backend recovery flags. Use those contracts rather than reconstructing status or accepting a client-supplied success result.

## Changed instant order response

Applies to existing POST `/instant-orders`, GET `/me/instant-orders`, GET `/me/instant-orders/{id}`, POST `/me/instant-orders/{id}/cancel` and the new seller operations. Existing positional fields are preserved:

`id, customerId, sellerId, productVariantId, sellerLocationId` UUID; `quantity, unitPrice, totalAmount` decimal; `currency` string; `status` InstantOrderStatus; `createdAtUtc, expiresAtUtc` timestamp; `paidAtUtc` nullable timestamp.

Additive fields:

| Field | Type/semantics |
|---|---|
| display | Nullable InstantOrderDisplay; populated on owned detail and list and seller list, not promised on mutation responses. Catalog/seller/location display values are current records, not historical commercial snapshots. Prices/quantity remain order snapshots. |
| display.productName / variantName / sellerName | Strings from existing catalog and owning seller. |
| display.unit / unitQuantity | Existing UnitOfMeasure string enum and decimal package size. |
| display.pickupLocation | Existing PickupResponse: `id,addressLine1,addressLine2,area,city,state,postalCode`; addressLine2 nullable. Uses the order's selected location, including historical locations retained by seller-profile edits. |
| readyAtUtc / completedAtUtc / cancelledAtUtc | Nullable genuine persisted timestamps. Old ready/completed data is not reconstructed. |
| canCancel | True only while unpaid PendingPayment and unexpired. Mutation rechecks under lock. |
| canRequestPickupPass | Status/payment/cooldown/lockout readiness hint; issuance additionally revalidates seller/customer commercial eligibility and refund mappings under lock. Refresh after any conflict. |
| passRequestAvailableAtUtc | Nullable later issuance-cooldown or lockout boundary. It does not promise commercial eligibility. |
| fulfillmentMethod | Always `SellerPickup` for current instant physical purchase model. No instant delivery/service entitlement added. |

InstantOrderStatus: `PendingPayment=0, Paid=1, Cancelled=2, Expired=3, ReadyForPickup=4, Completed=5, RefundPending=6, Refunded=7`. No independent Failed enum is invented. An unpaid pending hold that has elapsed is projected as Expired even before worker persistence.

UnitOfMeasure: `Kilogram=0, Litre=1, Piece=2, Pack=3`; do not infer package size from the enum alone.

### Owned history and details

GET `/me/instant-orders?page=1&pageSize=20&status=ReadyForPickup` → PageResponse: `{items: InstantOrderResponse[], page: number, pageSize: number, total: number}`. Defaults 1/20; page 1–100000, pageSize 1–100. Stable CreatedAt descending then ID ascending. `status` optional InstantOrderStatus; invalid values 400. Expired/PendingPayment filters use the same expiry rule as response projection. No request body. Customer rows only; empty result is 200, not 404. No N+1: one order-page query, one batched display join, one count query. Normal pagination is not an immutable concurrent snapshot.

GET `/me/instant-orders/{id}` → InstantOrderResponse (200); wrong owner or unknown UUID 404, malformed route UUID 404. No idempotency key, mutation or payment side effect. Example:

```http
GET /api/v1/me/instant-orders/00000000-0000-4000-8000-000000000021
Authorization: Bearer <customer token>
```

```json
{
  "id":"00000000-0000-4000-8000-000000000021",
  "customerId":"00000000-0000-4000-8000-000000000001",
  "sellerId":"00000000-0000-4000-8000-000000000002",
  "productVariantId":"00000000-0000-4000-8000-000000000003",
  "sellerLocationId":"00000000-0000-4000-8000-000000000004",
  "quantity":1,"unitPrice":100,"totalAmount":100,"currency":"INR",
  "status":"ReadyForPickup","createdAtUtc":"2026-11-30T10:00:00Z",
  "expiresAtUtc":"2026-11-30T10:10:00Z","paidAtUtc":"2026-11-30T10:01:00Z",
  "display":null,"readyAtUtc":"2026-11-30T10:05:00Z",
  "completedAtUtc":null,"cancelledAtUtc":null,"canCancel":false,
  "canRequestPickupPass":true,"passRequestAvailableAtUtc":null,"fulfillmentMethod":"SellerPickup"
}
```

Illustrative IDs/times/amount only. On an actual owned read display is populated from persisted catalog/location values; do not hardcode sample product/address data. Existing create request remains `{productVariantId,sellerLocationId,quantity,idempotencyKey}`. Customer/key is unique; same intent returns existing order, changed intent conflicts. Server calculates stock, price and amount. Existing cancellation remains bodyless, 200 InstantOrderResponse, idempotent for Cancelled/Expired; captured/paid or fulfilled/refund orders return 409. No client refund amount is accepted.

### Instant payment status (extended)

GET `/me/instant-orders/{id}/payment-status`, Customer + owner → 200 InstantPaymentStatus:

```json
{"id":"00000000-0000-4000-8000-000000000021","status":"Paid","paidAtUtc":"2026-11-30T10:01:00Z","totalAmount":100,"currency":"INR","expiresAtUtc":"2026-11-30T10:10:00Z","provider":"PhonePe","transactionReference":"<persisted provider order reference>","checkoutState":"Ready","canRetry":false}
```

Previous six fields preserved. provider/transactionReference/checkoutState nullable when no mapping exists. The safe reference is ProviderOrderId, not a raw provider response, merchant credentials, checkout URL or claimed payment-method details. PhonePeCheckoutState: NotStarted=0, Initiating=1, Ready=2, Unknown=3, Closed=4. State reflects persisted initiation, not necessarily payment confirmation. `canRetry` is deliberately conservative: only live unpaid pending order, existing checkout feature flags enabled, and absent/NotStarted mapping. For Ready use the existing initiation endpoint's safe reusable session behavior; for Unknown/Initiating check state/recovery rather than starting another order. Never send payment or card secrets to this API. Owner miss 404; no pagination/idempotency side effect.

### Instant refund read (new)

GET `/me/instant-orders/{id}/refunds`, Customer + owner → 200 array of InstantRefundResponse:

```json
[{"id":"00000000-0000-4000-8000-000000000026","amountMinor":10000,"status":"Pending","createdAtUtc":"2026-11-30T10:02:00Z","completedAtUtc":null}]
```

Fields: id UUID, amountMinor long paise, status PhonePeRefundLinkStatus (`Created=0, Pending=1, Completed=2, Failed=3`), createdAtUtc timestamp, completedAtUtc nullable timestamp. Safe local refund ID is the reference; provider credentials/reasons/raw responses are omitted. Ordered CreatedAtUtc then ID; existing full-refund mapping policy bounds records for an instant payment. Empty array means no recorded mapping, not no potential refund obligation: RefundPending may precede mapping creation. Failed provider attempts do not clear the obligation. Customer cannot initiate/approve/complete a refund here. Wrong owner 404; bodyless, read-only, no pagination.

## Secure instant pickup (new)

### Customer pass issuance

POST `/me/instant-orders/{id}/pickup-pass`, Customer + owner; no body → 200 existing FulfillmentPass:

```json
{"opaqueToken":"<64 hex characters returned only by this request>","backupCode":"<6 ASCII digits>","expiresAtUtc":"2026-11-30T10:15:00Z","version":1}
```

Eligibility: genuine captured payment, ReadyForPickup, approved active seller/account and active customer, no refund mapping, no lockout/cooldown. Credentials expire after ten minutes; regenerate no more frequently than once/minute and discard old token/code. Regeneration replaces both credentials and increments version; it does not reset attempts. Bodyless POST is intentionally not idempotent (credential rotation); after a lost response refresh order and wait before requesting a replacement. Never auto-retry this POST. No pagination. 409 ineligible; 429 cooldown/lock; 404 owner miss; 401/403 auth; 400 malformed request. No-store/no-cache response. Render the *opaqueToken itself* as QR; seller binds it to the selected order ID. Do not encode order ID alone as proof.

### Seller queue and readiness

GET `/seller/instant-orders?page=1&pageSize=20`, Seller owning the approved active retailer → PageResponse of InstantOrderResponse, including display. Same paging bounds and CreatedAt descending/ID ascending; seller's orders only, no arbitrary seller/customer parameter; no request body, no mutation. Invalid page 400; missing seller404; ineligible seller403. No order secrets included.

POST `/seller/instant-orders/{id}/ready`, Seller owning order's approved active retailer; no body → 200 InstantOrderResponse with ReadyForPickup/readyAtUtc. Requires Paid or already ReadyForPickup, captured payment, active accounts, no refund mapping. Repeated ready returns unchanged readiness timestamp/no duplicate notification. Wrong seller404, ineligible state409, unauthenticated401/wrong role403, normal limiter429. No pagination/idempotency key.

### Seller atomic redemption

POST `/seller/instant-orders/{id}/redeem`, Seller owner, body existing SecretRequest:

```json
{"secret":"<opaqueToken or six-digit backupCode>"}
```

200 InstantOrderResponse with Completed/completedAtUtc after single atomic verification, stock consumption, credential clearing, notification and audit. Seller must choose the order reference before scanning/entering code; no instant-wide opaque lookup is introduced. Same valid paid/readiness/account/refund checks as issuance. Invalid or expired secret400 (`invalid_pass`), fifth failure starts persistent fifteen-minute lock; subsequent verification429. Wrong seller404; Customer cannot call this endpoint (403). Completed/replayed order409 (`rule_violation`), including identical request after a lost successful response. Re-read queue/owned detail to resolve uncertainty. Concurrent redemption: exactly one200, remaining409; inventory is consumed once. No idempotency key/pagination. HTTP pickup limit30/minute/actor plus global IP limit; malformed bounded credentials count as failed attempts. Invalid length outside6–64 rejects400 before lookup/hashing.

Errors use the existing ProblemDetails contract, status/title/detail and existing safe business error codes; no credentials are included. Expect ordinary 500/503 for unavailable infrastructure; do not treat a transport failure as proof of collection.

## Notifications (extended)

Authenticated active identity, recipient scope derived from JWT; no recipient override. Existing GET feed preserves independent All/Unread paging, page defaults/bounds1/20 and1–100000/1–100, CreatedAt descending/ID ascending and PageResponse. Existing POST `/{id}/read` remains bodyless204, repeated read preserves timestamp, wrong recipient404. New routes:

| Request | Response | Behavior |
|---|---|---|
| GET `/me/notifications/unread-count` | 200 `{"count":3}` | Current owned unread rows; bodyless; read-only. |
| POST `/me/notifications/read-all` | 200 `{"updated":3}` | Bodyless atomic UPDATE of this recipient's unread rows; repeat returns0. Concurrent newly arriving rows can remain unread. No pagination/idempotency key. |

Both enforce existing customer-auth limiter/global limiter and no-store. Standard401/403/429 and infrastructure errors apply. No external notification delivery is implied.

NotificationResponse retains `id,type,entityId,createdAtUtc,readAtUtc`; adds nullable `resourceType` and `description`. For the six new instant types, resourceType=`InstantOrder`, entityId=owned instant order ID and description is a safe static explanation. Other types return null additive metadata; keep the existing type-aware frontend links. Never assume all legacy entityId values are order IDs (some identify campaigns/fulfillments).

Appended NotificationType values (existing 0–20 unchanged): InstantPaymentCaptured=21, InstantPaymentFailed=22, InstantPickupReady=23, InstantPickupCompleted=24, InstantOrderCancelled=25, InstantRefundCompleted=26. Events come from reconciliation/locked workflow transactions and use existing unique type/entity/recipient deduplication. A refund request does not produce InstantRefundCompleted; verified completion does.

Existing NotificationType values: ReservationCreated=0, CampaignTargetReached=1, SellerConfirmationRequired=2, CampaignConfirmed=3, CampaignRejected=4, CampaignExpired=5, PickupReady=6, PickupCompleted=7, CampaignRescueReminder=8, PilotPaymentCaptured=9, PilotPaymentFailed=10, PilotCampaignFailed=11, PilotCampaignFinalized=12, PilotFulfillmentReady=13, PilotOutForDelivery=14, PilotFulfillmentCompleted=15, PilotRefundCompleted=16, PilotFulfillmentExpired=17, DemandOfferAvailable=18, DeliveryFailed=19, DeliveryRescheduled=20. Wire values are the string names, not the numeric ordinals.

### Request/response examples by operation

Use the illustrative order UUID `00000000-0000-4000-8000-000000000021` below. Every request carries the corresponding Customer/Seller `Authorization: Bearer <token>` header; POST with a JSON body also carries `Content-Type: application/json`. Never put the pass or token in a URL. Complete order/payment/pass/refund schemas and example objects are defined above; order mutations return the same complete InstantOrderResponse shape, with the state/timestamps indicated here.

| Example request | Example result |
|---|---|
| GET `/api/v1/me/instant-orders?page=1&pageSize=20&status=Paid` | 200 `{"items":[],"page":1,"pageSize":20,"total":0}` when no owned paid orders match. |
| GET `/api/v1/me/instant-orders/00000000-0000-4000-8000-000000000021` | 200 complete owned order example above, with actual populated display. |
| POST `/api/v1/instant-orders` with `{"productVariantId":"00000000-0000-4000-8000-000000000003","sellerLocationId":"00000000-0000-4000-8000-000000000004","quantity":1,"idempotencyKey":"example-order-intent-21"}` | 200 InstantOrderResponse, status PendingPayment, paidAtUtc/readyAtUtc/completedAtUtc null, canCancel true while the server hold is valid. IDs must refer to actual eligible records. |
| POST `/api/v1/me/instant-orders/00000000-0000-4000-8000-000000000021/cancel`, no body | 200 InstantOrderResponse, status Cancelled, cancelledAtUtc set, canCancel false. Applies only to an unpaid live hold. |
| GET `/api/v1/me/instant-orders/00000000-0000-4000-8000-000000000021/payment-status` | 200 complete InstantPaymentStatus example above. expiresAtUtc is the unpaid order hold deadline; provider session expiry remains part of the existing checkout initiation response. |
| GET `/api/v1/me/instant-orders/00000000-0000-4000-8000-000000000021/refunds` | 200 refund array example above, or `[]` if none is recorded. |
| POST `/api/v1/me/instant-orders/00000000-0000-4000-8000-000000000021/pickup-pass`, no body | 200 complete FulfillmentPass example above. |
| GET `/api/v1/seller/instant-orders?page=1&pageSize=20` | 200 `{"items":[],"page":1,"pageSize":20,"total":0}` for an approved seller without instant orders; nonempty items use the complete order schema. |
| POST `/api/v1/seller/instant-orders/00000000-0000-4000-8000-000000000021/ready`, no body | 200 complete order example above, status ReadyForPickup and a genuinely recorded readyAtUtc. |
| POST `/api/v1/seller/instant-orders/00000000-0000-4000-8000-000000000021/redeem` with `{"secret":"<exact opaqueToken or backupCode>"}` | 200 InstantOrderResponse, status Completed, completedAtUtc set, canRequestPickupPass false. |
| GET `/api/v1/me/notifications/unread-count` | 200 `{"count":3}`. |
| POST `/api/v1/me/notifications/read-all`, no body | 200 `{"updated":3}`; repeat without new arrivals returns `{"updated":0}`. |
| GET `/api/v1/me/notifications/?page=1&pageSize=20&unreadOnly=true` | 200 PageResponse containing notification objects such as the example below. |

```json
{"id":"00000000-0000-4000-8000-000000000027","type":"InstantPickupReady","entityId":"00000000-0000-4000-8000-000000000021","createdAtUtc":"2026-11-30T10:05:00Z","readAtUtc":null,"resourceType":"InstantOrder","description":"Your order is ready. Open your order to request a secure pickup pass."}
```

Example invalid-pass response (400; type/traceId supplied by existing ProblemDetails infrastructure):

```json
{"title":"invalid_pass","status":400,"detail":"Invalid or expired pass.","instance":"/api/v1/seller/instant-orders/00000000-0000-4000-8000-000000000021/redeem","traceId":"<request trace>","code":"invalid_pass"}
```

Standard authentication/rate-limit middleware responses can have a different empty/ProblemDetails shape; clients must branch first on HTTP status and use the existing safe error parser. Never parse success from an error body or blindly retry a pickup mutation after a transport failure.

## Account, support and Phase 3 files

Support POST retains `{category,subject,message}` with trimmed nonempty limits50/120/2000; category is a bounded string, not an invented enum/allowlist. Ticket responses contain id/category/subject/message/status/createdAtUtc/updatedAtUtc/resolvedAtUtc. SupportTicketStatus: `Open=0, InProgress=1, Resolved=2, Closed=3`. List paginates as above; owned detail returns404 for other customers. No structured order association/reply or SLA promise. Existing overview/auth/address contracts remain unchanged; synchronized wishlist stays a separate enhancement.

Update frontend **in Phase 3 only**:

- `src/orders/instant-api.ts`: additive DTOs, status query and payment/refund/pass reads; preserve existing API client cancellation/no-store conventions.
- `src/orders/instant.tsx`: bind display and persisted milestones; add explicit user-triggered pass request/rotation, QR/code/expiry states; use backend cancellation eligibility and actual refund states.
- `src/checkout/instant.tsx`: owned payment-status polling/retry hint and authoritative result; retain hosted destination validation and bounded polling.
- `src/orders/pages.tsx`, `src/orders/shared.tsx`: keep separate history pages, clarify status scopes and group confirmation semantics. Use existing group catalog/deal media if needed; no historical image promise.
- `src/tracking.tsx`: add unread count/read-all and new instant notification links `/purchases/orders/{entityId}/details`; do not persist sensitive payloads.
- `src/account.tsx`: keep device-only wishlist wording; do not label existing group orderCount as combined total.
- `src/support.tsx`: retain bounded free-form tickets; do not submit unsupported orderId/reply fields.
- `src/main.tsx`: retain current routes `/purchases/orders/:id/{result,confirmation,details,pickup,cancellation}`; no new seller frontend designed here.

Screen30 `src/discovery/pages.tsx` currently says payment and group outcome are separate, actual quote determines tiers, pass only when available and cancellation/refunds depend on state. Those claims match the backend. Phase3 may clarify: Buy Now currently supports seller pickup; paid Buy Now cancellation is not self-service; RefundPending is not a completed refund; delivery is available only when the backend explicitly supports it. Do not claim universal/free delivery or guaranteed instant refund. No frontend file was modified in Phase2.
