# Seller MVP Phase 1 — backend integration contract

Final backend checkpoint: 4 December 2026 IST. Regression validation passed; positive new seller/partner delivery acceptance remains incomplete. This document supersedes neither the preserved Sprint 2 audit reports nor production release gates. No frontend files, production databases, live payments, deployments or Git index entries are changed by this work.

## Architecture and policy

Seller MVP is opt-in through `SellerMvp:Enabled=true`; the default is false. Legacy architecture remains available outside that mode. Reuse: Identity/MFA, seller/catalog/inventory, InstantOrder, GroupBuyCampaign/price tiers, PaymentOrder, Reservation, PaymentRefund, PickupRecord, OrderFulfillment, PhonePe checkout/mapping/inbox/lease/reconciliation/refund/recovery, audit and internal notifications.

An approved, active seller with a reviewed shop, current activation and explicit open window can acquire purchases. A published, unexpired variant and shared available inventory are checked at purchase. Acquisition checks do not govern already-paid fulfillment/refunds. Services retain seller-redemption semantics; the new seller fixed-price physical group endpoint rejects services.

The daily fee defaults to 10000 paise (₹100). Founder confirmed a 1440-minute validity interval beginning at verified activation, configurable by an MFA-authorized admin. Trial validity defaults to 1440 minutes. Manual renewal after expiry; no automatic renewal or overlapping self-service activation. Trials are once per shop. Promotions require an audited admin grant, except an explicitly configured zero-fee policy. Settings changes affect future activation snapshots.

Group minimum is a threshold. Purchases may exceed it when shared inventory permits. Confirmed groups close to new entrants. Pending gateway holds reserve stock but do not count toward group success. Actual seller-recorded cash/UPI counts as a disclosed collected commitment; tentative entries do not reserve or count. Registered customers use their own checkout. Guests have nullable customer IDs and real receipt bindings, never fake accounts. One buyer meeting the threshold is Bulk Buy through the same group engine.

Cash/UPI receipts are seller attestations, not bank/gateway verification. A failed group creates `ManualRequired` refund obligations for these sources. Staff attest actual money returned. Gateway refund sources continue using their original provider. No unsuccessful group automatically converts into a higher-price purchase. Commission, platform fee and pickup fee are zero; gateway charges are not invented or silently included.

## Transport and authorization

All new routes have prefix `/api/v1/seller-mvp`. JSON uses camelCase properties and enum string names. UTC timestamps include an offset. Fields ending `Minor` are integer INR paise. Product/group unit prices without that suffix in reused contracts are INR per variant unit. Quantity is decimal, at most three fractional digits; Piece/Pack/Box/Dozen are integral counts.

`/me/*` requires an authenticated, active, owned seller account. Draft creation precedes Seller-role approval. Legacy seller routes retain their Seller-role requirement; refresh/login after review grants that role. Admin routes require the existing Admin policy: MFA claim and active two-factor enrollment. Caller-supplied seller/customer IDs never grant ownership. Guest receipt reads require a 256-bit bearer receipt secret in `X-Receipt-Token`; pass requests use it in a JSON `secret` body. Do not put bearer secrets in URLs, analytics, logs or public QR shop links.

New routes set `Cache-Control: no-store` and `Referrer-Policy: no-referrer`. Owned writes use the persisted command receipt with bounded `idempotencyKey` (8–100 characters). Replay returns the original resource ID; changed payload with the same operation/key conflicts. `Idempotency-Replayed` identifies recovery. Versioned writes require `expectedVersion` from the prior read. New policy/settings records use version 0; shop creation returns version 1.

Standard error format is RFC Problem Details: `status`, `title`, optional `detail`, `traceId`, `code`; validation errors can include `errors`. Expect 400 invalid input, 401 unauthenticated, 403 forbidden, 404 non-owned/missing resource, 409 stale version/state/stock/idempotency conflict, 429 rate/cooldown/attempt protection, 503 disabled/unconfigured operation. Never interpret a provider redirect as payment completion.

## New routes

Public:

| Method | Suffix | Result |
|---|---|---|
| GET | `/capabilities` | Mode, central flags/versions, units, zero-fee policy, truthful delivery capability |
| GET | `/delivery-contract` | Preserved delivery protocol and explicit prerequisites; new delivery unavailable |
| GET | `/shops/{sellerId}` | Safe approved shop availability and up to 100 eligible stock-backed variants; no private cost/KYC |
| GET | `/shops/{sellerId}/groups/{groupId}` | Safe group status after activation expiry; never an acquisition bypass |
| GET | `/guest-receipts/{receiptId}` | Redacted receipt, header bearer required; no echoed bearer |
| POST | `/guest-receipts/{receiptId}/pickup-pass` | Existing `FulfillmentPass`; body `{secret: receiptBearer}` |

Owner:

| Method | Suffix after `/me` | Request | Response |
|---|---|---|---|
| GET | `/shop` | — | SellerShopView |
| GET | `/shop/qr.png` | — | Downloadable/printable permanent shop QR PNG |
| PUT | `/shop` | SellerShopDraftRequest | SellerShopView |
| PUT | `/shop/contact` | SellerShopContactRequest | SellerShopView; owner can complete onboarding before Seller role |
| GET | `/shop/contact` | — | SellerShopContactView; private owner recovery before Seller-role approval |
| POST | `/shop/submit` | SellerShopSubmitRequest | SellerShopView |
| PUT | `/shop/open` | SellerShopOpenRequest | SellerShopView |
| PUT | `/shop/location` | SellerShopLocationRequest | SellerShopView |
| POST | `/activations` | SellerActivationRequest | SellerActivationView |
| GET | `/activations` | page/pageSize | PageResponse of SellerActivationView |
| GET | `/activations/{id}` | — | SellerActivationView |
| POST | `/activations/{id}/phonepe-checkout` | no body | Existing PhonePeCheckoutResult |
| GET | `/variants/{id}/policy` | — | SellerVariantPolicyView, including owned decrypted private cost |
| PUT | `/variants/{id}/policy` | SellerVariantPolicyRequest | SellerVariantPolicyView |
| POST | `/variants/{id}/stock-movements` | SellerStockChangeRequest | Existing InventoryResponse |
| GET | `/variants/{id}/stock-balances` | — | Physical/free/pending/confirmed/opening/restock/damage/adjustment/fulfilled balances |
| GET | `/stock-movements` | page/pageSize | PageResponse of immutable InventoryMovement |
| POST | `/groups` | SellerFixedGroupRequest | SellerFixedGroupView |
| GET | `/groups` | page/pageSize | PageResponse of SellerFixedGroupView |
| GET | `/orders` | page/pageSize, optional status/source | PageResponse of unified SellerMvpOrderView over existing records |
| GET | `/orders/{source}/{id}` | source-qualified existing ID | One owned SellerMvpOrderView |
| POST | `/counter-purchases` | SellerCounterRequest | SellerCounterReceiptView with owned printable receipt bearer |
| GET | `/counter-purchases` | page/pageSize | PageResponse of receipts, no bearer in bulk list |
| GET | `/counter-purchases/{id}` | — | Owned receipt with bearer for deliberate reprint |
| POST | `/refunds/{id}/record-return` | SellerManualRefundRequest | Completed seller-recorded return; gatewayVerified=false |
| GET | `/share` | optional groupId or variantId | Configured HTTPS permanent shop URL, specific share URL, QR payload/download path, message and optional WhatsApp URL |
| GET | `/summary` | optional fromUtc and untilUtc together | Daily/date-range quantities and money by source; not a payout balance |
| POST | `/support-issues` | SellerIssueRequest | id/state |
| GET | `/support-issues` | page/pageSize | Owned issues; private descriptions decrypted only in owned scope |

MFA admin:

| Method | Suffix after `/admin` | Request/result |
|---|---|---|
| GET | `/configuration` | Settings and capabilities |
| PUT | `/configuration` | SellerActivationSettingsRequest |
| PUT | `/features/{key}` | SellerFeatureRequest |
| GET | `/shops/{sellerId}/verification` | Private applicable references/contact/terms; audited read |
| POST | `/shops/{sellerId}/review` | SellerShopReviewRequest |
| POST | `/shops/{sellerId}/activations` | SellerActivationGrantRequest, Trial/Promotion only |
| GET | `/shops/{sellerId}/activations` | Paginated activation history |
| GET | `/shops/{sellerId}/support-issues` | Paginated private seller issues |
| POST | `/support-issues/{id}/review` | SellerIssueStateRequest; expected state, bounded reason, Open→Reviewed/Closed→terminal |
| GET | `/shops/{sellerId}/stock-movements` | Seller-scoped immutable stock history for investigation |

Exact constructor fields/defaults for every typed request and response are in `src/GroupBuy.Application/SellerMvpContracts.cs`. Reused pass/order/fulfillment DTOs are in `PhaseOneContracts.cs`; inventory/profile/catalog DTOs are in `OperationsContracts.cs` and `Contracts.cs`. This table and `SellerMvpEndpoints.cs` are the executable route inventory; do not substitute previous commercial-demand DTOs.

## Request/response examples

Use actual IDs returned by the backend. `VARIANT_ID`, `LOCATION_ID` and dates below are placeholders, not seed service areas or production fixtures.

Draft:

```json
{"idempotencyKey":"shop-draft-intent-001","expectedVersion":0,"shopName":"My Shop","description":"Fresh produce","businessType":"Produce retailer","mobility":"Fixed","preferredLanguage":"en","tradeType":"Retailer"}
```

Initial draft registration is free and does not publish or activate. `sellerType` is an optional existing enum classification in the draft; an omitted value retains the existing category (new shops default Other). Complete contact without needing a preexisting Seller role:

```json
{"idempotencyKey":"shop-contact-intent-001","expectedVersion":1,"contactPhone":"ACTUAL_VALID_CONTACT_NUMBER","contactEmail":"","fssaiRegistrationNumber":null}
```

The actual address uses `/me/shop/location` with `SellerShopLocationRequest`. Email is optional at this progressive step; a valid contact phone and actual pickup location are required before submission. Use returned versions after every step. Contact/material shop edits require a fresh review and close new acquisition, without invalidating seller approval used for prior paid completion. Verification submission:

```json
{"idempotencyKey":"shop-submit-intent-001","expectedVersion":1,"termsVersion":"APPROVED_TERMS_VERSION","verificationReferences":{"identity":"PRIVATE_REVIEW_REFERENCE","businessRegistration":"APPLICABLE_PRIVATE_REFERENCE"}}
```

Only reference fields `identity`, `businessRegistration`, `gst`, `fssai`, `settlementAccount` are accepted (strings ≤300 chars, total JSON ≤6000 UTF-8 bytes). Applicable review and business compliance remain actual admin responsibilities. Do not send payment secrets or full bank credentials.

Within Seller MVP mode, the old monolithic `PUT /api/v1/seller/profile` is rejected with seller_mvp_profile_contract; use these versioned shop/contact/location contracts so an edit cannot silently strand paid commitments or bypass current-stop acknowledgment. Its original behavior remains available outside Seller MVP mode. Existing profile reads and image APIs remain preserved.

Trial activation:

```json
{"idempotencyKey":"activate-trial-intent-001","source":"Trial"}
```

Paid activation uses `source: "Paid"`; returned `PendingPayment` has null starts/ends. Call the owned PhonePe checkout endpoint only when independently configured for approved testing/operation. Verified reconciliation assigns server starts/ends. A typical activation result shape:

```json
{"id":"RETURNED_ID","sellerId":"RETURNED_SELLER_ID","source":"Paid","state":"PendingPayment","amountMinor":10000,"currency":"INR","durationMinutes":1440,"paymentExpiresAtUtc":"RETURNED_SERVER_TIME","verifiedAtUtc":null,"startsAtUtc":null,"endsAtUtc":null,"currentlyActive":false,"receiptKind":"ActivationRecord","effectiveStatus":"PendingPayment","serverTimeUtc":"RETURNED_SERVER_TIME"}
```

Open a shop with explicit server-validated hours:

```json
{"idempotencyKey":"open-shop-intent-001","expectedVersion":3,"open":true,"opensAtUtc":"ACTUAL_OPEN_TIME","closesAtUtc":"ACTUAL_CLOSE_TIME"}
```

Publish existing variant metadata (price and images reuse existing APIs):

```json
{"idempotencyKey":"publish-variant-intent-001","expectedVersion":0,"publication":"Published","minimumQuantity":1,"quantityIncrement":1,"privateUnitCostMinor":5000,"grade":"Declared grade","quality":"Declared quality","storage":"Declared storage","manufacturedAtUtc":null,"expiresAtUtc":null,"pickupEnabled":true}
```

Fixed-price group, 6-unit threshold, ₹80/unit:

```json
{"idempotencyKey":"open-group-intent-001","variantId":"VARIANT_ID","locationId":"LOCATION_ID","minimumGroupQuantity":6,"groupUnitPriceMinor":8000,"endsAtUtc":"ACTUAL_GROUP_CLOSE_TIME","serviceArea":"","fulfillByUtc":"ACTUAL_FULFILLMENT_DEADLINE","startsAtUtc":null}
```

Empty serviceArea is permitted only for this pickup-only acquisition. It does not create delivery serviceability. Close time must be within current activation. Fulfillment must follow group close and be within seven days. Physical shared stock must support the threshold; stock is reserved per buyer, not preallocated per forming group.

Null startsAtUtc starts immediately. A future start creates an existing Scheduled campaign; the established opening worker transitions it to Open. Purchases before opening are rejected. SellerFixedGroupView includes startsAtUtc, endsAtUtc and authoritative acceptingParticipants. A recently elapsed start within five minutes is normalized to server now; older starts are rejected. Schedule and expiry are bounded by current activation.

Walk-in paid group entry:

```json
{"idempotencyKey":"counter-collection-intent-001","variantId":"VARIANT_ID","quantity":5,"evidence":"SellerRecordedCash","attestActualCollection":true,"groupId":"RETURNED_GROUP_ID","customerId":null,"paymentReference":null,"privateCustomerReference":null,"offlineUnitPriceMinor":null,"existingFulfillmentId":null}
```

UPI uses `SellerRecordedUpi` plus an actual seller-scoped unique paymentReference. Tentative uses `Tentative` and does not count. `GatewayVerified` is rejected from seller requests. Ordinary offline sale uses null groupId plus explicit `offlineUnitPriceMinor`. Existing fulfillment references reject duplicate-sale creation; use the original secure fulfillment route.

Counter input optionally accepts locationId. Group purchases retain the campaign's declared location; a different location is rejected. Ordinary sales default only when exactly one current owned pickup location exists. With multiple current locations, provide the actual locationId; the backend rejects ambiguity rather than guessing. Retired locations cannot receive new commitments. SellerShopView includes current pickupLocations using the existing location IDs and address DTO.

Receipt fields: id/version/sellerId/groupId/paymentOrderId/instantOrderId/variantId/quantity/unitPriceMinor/amountMinor/currency/paymentEvidence/status/isGatewayVerified/guestReceiptToken/pickup/createdAtUtc, plus groupStatus/fulfillmentId/fulfillmentState/canRequestPickupPass/privateCustomerReference. Bearer and private customer reference appear only in deliberate owner create/detail reads; neither appears in guest/bulk payloads. For guest pickup, exchange the bearer for the existing ten-minute `opaqueToken`, backup six-digit code, expiry and version after ReadyForCollection. Seller validates/redeems using the existing fulfillment endpoints. No seller self-issuance of a completion token.

Stock adjustment:

```json
{"idempotencyKey":"restock-intent-001","expectedVersion":2,"kind":"Restock","quantity":20,"reason":"Received actual replenishment"}
```

`Restock` adds, `Damage` subtracts, `Adjustment` sets absolute physical balance. All reject stock below existing holds/allocations. Version is the inventory version. Native movement history records actor/reference and delta. Historical balances at migration are labelled MigrationOpeningBalance; earlier source history is not fabricated.

Admin fee/duration:

```json
{"idempotencyKey":"activation-policy-intent-001","expectedVersion":0,"dailyFeeMinor":10000,"durationMinutes":1440,"trialMinutes":1440,"reason":"Founder-approved activation policy"}
```

Admin feature change: `{ "idempotencyKey":"feature-intent-001", "expectedVersion":0, "enabled":false, "reason":"Approved pilot scope" }`.

Manual refund return: `{ "idempotencyKey":"refund-return-intent-001", "attestMoneyReturned":true, "paymentReference":"ACTUAL_RETURN_REFERENCE" }`. This records evidence of actual returned money and does not initiate a gateway transfer.

Support: `{ "idempotencyKey":"support-intent-001", "type":"Inventory", "description":"Private issue description", "orderId":null }`.

Support orderId may reference an owned existing group payment, direct order or counter receipt. Seller operational issues add encrypted seller/order context for stock/location investigations; existing customer support tickets and their APIs are preserved. Admin review: `{ "idempotencyKey":"issue-review-intent-001", "expectedState":"Open", "state":"Reviewed", "reason":"Actual review reason" }`.

Activation `effectiveStatus` derives PaymentExpired/Expired from server time without fabricating provider failure. The immutable state/verified timestamps remain available. PhonePeCheckoutResult adds `sellerActivationId` and `purpose` (SellerActivation/InstantOrder/GroupOrder); do not infer purpose from `isInstantOrder=false` alone.

## Reused customer/seller workflows

Registered online Group Buy uses the existing quote/order/sandbox-or-PhonePe flow. Group product price is the same fixed snapshot for online and counter participants; delivery fees remain separate. My Orders uses the existing order/fulfillment records and reflects the resulting confirmation and completion.

Existing group seller order lists and fulfillment queues include the linked guest group orders. Counter receipt list supplies ordinary offline and tentative sales. Existing instant seller order lists supply direct purchases and paid commercial history. Do not count a linked counter group receipt again as separate sales revenue.

The new `/me/orders` read is a single paginated projection over the existing authorities, not a new order table. Source enum: GroupBuy, InstantBuy, Demand, OfflineSale, TentativeWalkIn, LegacyReservation. It exposes source-qualified id, variantId, groupId, paymentOrderId, reservationId, instantOrderId, counterReceiptId, fulfillmentId, pickupId, productName, variantName, unit, unitQuantity, quantity, unitPriceMinor, amountMinor, deliveryFeeMinor, refundedMinor, currency, status, paymentStatus, paymentEvidence, fulfillmentKind, isGuest, isGatewayVerified, isSandbox, isCancelled, countsAsCommitted, isBulkBuy and createdAtUtc. Counter receipts linked to financial orders appear once through their PaymentOrder. Untracked legacy reservations explicitly report NotTracked, never gateway verification. There are no pickup secrets, private costs or customer contact details in the projection.

`status` filters: GroupForming, Confirmed, Preparing, Ready, Pickup, Delivery, Completed, Cancelled, RefundRelated, PendingPayment, Tentative, CollectedFromSeller, OutForDelivery, DeliveryFailed, RescheduleRequired. Pickup/Delivery filter fulfillment kind; Cancelled also includes cancelled rows with a refund-related financial status. Other values match lifecycle status. Optional `source` uses the enum names above. Bulk remains a GroupBuy financial source with isBulkBuy=true; original IDs/authority remain intact. Source-qualified detail, for example `/me/orders/GroupBuy/{paymentOrderId}`, enforces ownership before returning a row.

Illustrative real contract shape for a collected guest commitment in a still-forming group (IDs/timestamp are placeholders):

```json
{"id":"PAYMENT_ORDER_ID","source":"GroupBuy","variantId":"VARIANT_ID","groupId":"GROUP_ID","paymentOrderId":"PAYMENT_ORDER_ID","reservationId":"RESERVATION_ID","instantOrderId":null,"counterReceiptId":"RECEIPT_ID","fulfillmentId":null,"pickupId":null,"productName":"Declared product","variantName":"Declared variant","unit":"Kilogram","unitQuantity":1,"quantity":2,"unitPriceMinor":8000,"amountMinor":16000,"deliveryFeeMinor":0,"refundedMinor":0,"currency":"INR","status":"GroupForming","paymentStatus":"Captured","paymentEvidence":"SellerRecordedCash","fulfillmentKind":"seller_pickup","isGuest":true,"isGatewayVerified":false,"isSandbox":false,"isCancelled":false,"countsAsCommitted":true,"isBulkBuy":false,"createdAtUtc":"SERVER_TIMESTAMP"}
```

Summary defaults to the current +05:30 day; a custom UTC `[fromUtc,untilUtc)` range must supply both boundaries and span no more than 93 days. Online/offline counts and financial totals use orders created in that period with their current financial state, not a cash-accounting statement. Fulfilled quantities use stock movement time; pending pickup count is the current queue. Money fields are integer paise: gatewayGroupCapturedMinor, sellerRecordedCollectedMinor, instantCapturedGrossMinor, grossProductSalesMinor, receivedPaymentsMinor, pendingPaymentsMinor, groupRefundedMinor, instantRefundedMinor, dailyActivationFeeMinor, activationChargesMinor and deliveryChargedMinor. Counts include onlineOrders/offlineSales/walkInCollections/cancelledOrders/tentativeCounterEntries/pendingPickups. Existing unique-customer metrics count registered accounts only; anonymous receipts are not treated as one invented customer. Customer discovery progress includes collected guest commitments for seller fixed-price groups. Quantities are grouped by variant/unit/unitQuantity; kg and pieces are never summed into a misleading total. No margin or net-profit claim is made.

Stock balances separately report physicalOnHand, availableStock, pendingReservedStock, confirmedAllocatedStock, legacyCampaignAllocatedStock, openingStock, restockedQuantity, damagedQuantity, adjustedQuantity, fulfilledQuantity and unclassifiedLegacyNetMovement. Historical source detail is not invented.

Seller pickup reuses `/api/v1/mvp/seller/fulfillments/{id}/status`, `/verify`, `/handover`, `/redeem`. Preparing → ReadyForCollection precedes pass issuance. The pass has a 256-bit opaque token, six-digit HMAC-protected backup, ten-minute expiry, cooldown, bounded attempts/lockout and one-time redemption. Stock debit occurs once at handover/collection; confirmation only allocates. Customer cannot declare completion.

Instant pickup continues through existing instant order pass/handover APIs. Groudeal home delivery retains existing admin-controlled transitions, OTP verification and refund safeguards. Seller cannot mark Groudeal delivery delivered.

Current location changes insert a new location and retain prior IDs/instructions for existing commitments. Paid commitment acknowledgment is mandatory and creates an issue/internal notices. Coordinates/PINs are supplied by actual operational data; none is invented.

## Database and configuration

New migrations: `20261203214903_SellerMvpFoundation`, `20261203215000_SellerMvpIntegrity`. New tables: seller_mvp_shops, seller_mvp_settings, seller_mvp_features, seller_activations, seller_variant_policies, inventory_movements, seller_counter_receipts, seller_support_issues. Added campaign fixed-price/deadline columns; nullable guest customer IDs on existing group payment/reservation/pickup; activation purpose FK on existing PhonePe mapping; appended enum values preserve old meanings.

Native constraints cover source identity, guest receipt/payment/reservation bindings, immutable receipt/movement/verified activation terms, one trial per seller, unique UPI reference, positive bounded values and explicit active/open dates. Movement trigger covers every physical inventory change. It uses a narrowly scoped SECURITY DEFINER function with fixed pg_catalog search path and schema-qualified insert, allowing append-only history without granting application credentials direct ledger insertion. Both new migrations refuse destructive rollback; corrections require reviewed forward migration. No production migration has been run.

The existing production/operator grant template is unchanged. `scripts/grant-seller-mvp-test-runtime.sql` is explicitly limited to fresh `groupbuy_test_<uuid>` databases and generated seller_mvp_runtime test roles. Production write privileges for new tables require a separate reviewed operator action; none has been executed. Restricted-runtime acceptance tests exercise the test-only grants and reject direct movement forgery/deletion.

| Configuration | Default/meaning |
|---|---|
| SellerMvp:Enabled | false; opt-in simple seller mode |
| SellerMvp:PublicFrontendOrigin | unset; approved HTTPS root origin required for printable shop QR payload |
| PhonePe:SellerActivationCheckoutEnabled | false; separate activation purpose gate |
| Existing PhonePe enabled/checkout/webhook/worker/refund/recovery flags | preserved; no live activation by this implementation |
| Existing Pilot/Commerce/Media/CommercialDemand settings | preserved; additional mode-specific guards apply |

Within Seller MVP, core features default true: Registration, Activation, Trials, PublicSelling, Listing, Instant, Groups, Bulk, WalkIn, OfflineSales, Pickup, Orders, Sharing, Summary, Support. Advanced defaults false: Demand, Community, CommercialQuotes, AdvancedTiers, Capacity, Monitoring, SellerDelivery, GroudealDelivery. Persisted MFA-admin overrides carry versions/audit. History, essential completion and refunds remain accessible after expiry or acquisition disablement. Frontend navigation must consume capabilities; backend guards also protect direct acquisition APIs, discovery, new demand notifications and quotation generation.

## Delivery and launch dependencies

Seller-managed delivery is not operational in this checkpoint. Groudeal delivery is disabled by default and must remain fail closed until actual approved service areas, locality/coordinates, partner assignment, fee, time slots and operating capacity are configured and validated. Existing delivery state/OTP contracts remain preserved. Do not show an operational delivery choice solely because an admin toggles a feature flag. Proposed radius/minimum/slot defaults from the master prompt are not invented operational data or founder guarantees.

The backend supplies QR payload plus a downloadable/printable PNG through `/me/shop/qr.png`, using the pinned [QRCoder package](https://www.nuget.org/packages/QRCoder/1.9.0). Approved HTTPS frontend origin and corresponding customer route integration are required. The permanent shop QR remains identical across activation expiry/reactivation; product/group query links resolve status through the customer integration, including the safe historical group endpoint. WhatsApp sharing is optional and invokes no message sending. No referral wallet, cashback or platform-funded discount was added.

External unresolved dependencies: PhonePe marketplace onboarding/capabilities and approved gateway charge treatment; legal/KYC/tax/receipt wording; cancellation/refund policy; settlement eligibility after fulfillment and externally confirmed T+1/T+2 targets (not guarantees); actual locality/sellers/customer operations; customer/admin/delivery partner integration. No payout engine/live activation is claimed.

## Validation status

Restore (including QR dependency) succeeded with vulnerability auditing retained. Latest Release build succeeded with zero warnings/errors. 293 unit tests passed again. Earlier focused checkpoints passed 11 and then 13 seller cases. The superseded complete run was deliberately stopped after 300+ passes because source review changes required a final build and its long-lived testhost slowed substantially. It is an interrupted result, never a complete-suite pass. Its owned PostgreSQL/TLS/API cleanup passed.

Final results: 27/27 focused Seller MVP cases, 293/293 unit tests and 587/587 complete PostgreSQL integration cases passed. The full suite reconciles 308 methods, 31 disjoint batches and 587 distinct case IDs, with zero failures/skips/aborts in accepted results. Attempt9 reuses only 297 all-passing identical-source cases from attempt8 after source/discovery/artifact checks and reruns the failed Nginx setup batch plus all remaining cases. EF pending-model check, whitespace checks, secret/production-connection scan and owned process cleanup passed. Nine stopped Seller-task database data directories were removed; logs and TRX evidence remain. See `SELLER_MVP_PHASE1_BACKEND_VALIDATION.md` for the exact evidence and preserved earlier failures.

Full Seller master acceptance remains incomplete for positive seller-managed delivery, assigned-partner collection and mixed pickup/delivery (acceptance43,56,57). `/delivery-contract` explicitly returns `operational: false` for new seller-managed and Groudeal-managed delivery and documents prerequisites and preserved transitions; it is not a functioning partner-assignment/slot/dispatch subsystem. Existing founder delivery continues to use its tested admin-authorized OTP/failure/retry flow. Frontend integration may proceed for the implemented pickup flows using capabilities, without presenting new delivery as available. Real provider UAT, approved operating data, remaining delivery integration, compliance and frontend/browser gates remain unresolved.

## Seller implementation file manifest

Paths are relative to the backend repository, compared with the Seller implementation entry checkpoint. Prior commercial/Sprint 1/2 development is preserved.

New files:

- `docs/SELLER_MVP_PHASE1_BACKEND_AUDIT.md`
- `docs/SELLER_MVP_PHASE1_BACKEND_HANDOFF.md`
- `docs/SELLER_MVP_PHASE1_BACKEND_VALIDATION.md`
- `scripts/grant-seller-mvp-test-runtime.sql`
- `src/GroupBuy.API/SellerMvpEndpoints.cs`
- `src/GroupBuy.API/SellerMvpPolicy.cs`
- `src/GroupBuy.Application/SellerMvpContracts.cs`
- `src/GroupBuy.Domain/SellerMvp.cs`
- `src/GroupBuy.Infrastructure/Database.SellerMvp.cs`
- `src/GroupBuy.Infrastructure/Marketplace.SellerMvp.Activations.cs`
- `src/GroupBuy.Infrastructure/Marketplace.SellerMvp.Catalog.cs`
- `src/GroupBuy.Infrastructure/Marketplace.SellerMvp.Core.cs`
- `src/GroupBuy.Infrastructure/Marketplace.SellerMvp.Groups.cs`
- `src/GroupBuy.Infrastructure/Marketplace.SellerMvp.Orders.cs`
- `src/GroupBuy.Infrastructure/Marketplace.SellerMvp.Queries.cs`
- `src/GroupBuy.Infrastructure/Migrations/20261203214903_SellerMvpFoundation.cs`
- `src/GroupBuy.Infrastructure/Migrations/20261203214903_SellerMvpFoundation.Designer.cs`
- `src/GroupBuy.Infrastructure/Migrations/20261203215000_SellerMvpIntegrity.cs`
- `src/GroupBuy.Infrastructure/SellerMvpVisibility.cs`
- `tests/GroupBuy.IntegrationTests/SellerMvpActivationTests.cs`
- `tests/GroupBuy.IntegrationTests/SellerMvpLifecycleTests.cs`
- `tests/GroupBuy.IntegrationTests/SellerMvpOrderReadTests.cs`
- `tests/GroupBuy.IntegrationTests/SellerMvpRuntimeTests.cs`
- `tests/GroupBuy.IntegrationTests/SellerMvpTests.cs`

Existing files extended:

- `src/GroupBuy.API/Program.cs`
- `src/GroupBuy.Domain/CampaignRules.cs`
- `src/GroupBuy.Domain/CheckoutRules.cs`
- `src/GroupBuy.Domain/Commercial.cs`
- `src/GroupBuy.Domain/Models.cs`
- `src/GroupBuy.Domain/Operations.cs`
- `src/GroupBuy.Domain/PhaseOne.cs`
- `src/GroupBuy.Domain/PhonePePaymentLink.cs`
- `src/GroupBuy.Infrastructure/Database.Commercial.cs`
- `src/GroupBuy.Infrastructure/Database.cs`
- `src/GroupBuy.Infrastructure/Database.PhonePePaymentLinks.cs`
- `src/GroupBuy.Infrastructure/DiscoveryCatalog.cs`
- `src/GroupBuy.Infrastructure/DiscoveryQueries.cs`
- `src/GroupBuy.Infrastructure/GroupBuy.Infrastructure.csproj`
- `src/GroupBuy.Infrastructure/InventoryAvailability.cs`
- `src/GroupBuy.Infrastructure/Marketplace.CatalogMedia.cs`
- `src/GroupBuy.Infrastructure/Marketplace.Checkout.cs`
- `src/GroupBuy.Infrastructure/Marketplace.Commercial.Conversion.cs`
- `src/GroupBuy.Infrastructure/Marketplace.Commercial.Core.cs`
- `src/GroupBuy.Infrastructure/Marketplace.Commercial.Matching.cs`
- `src/GroupBuy.Infrastructure/Marketplace.cs`
- `src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs`
- `src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs`
- `src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs`
- `src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs`
- `src/GroupBuy.Infrastructure/Marketplace.Operations.cs`
- `src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs`
- `src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs`
- `src/GroupBuy.Infrastructure/Marketplace.PhonePe.Refunds.cs`
- `src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/IPhonePePaymentLinkService.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/IPhonePeRefundLinkService.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/PhonePeCheckoutInitiationService.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/PhonePeCheckoutPreparationService.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/PhonePeCheckoutResult.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/PhonePePaymentLinkService.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/PhonePeRefundDispatchWorker.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/PhonePeRefundLinkService.cs`
- `src/GroupBuy.Infrastructure/Payments/PhonePe/PhonePeWebhookWorker.cs`
- `src/GroupBuy.Infrastructure/PhaseOneDatabase.cs`
- `src/GroupBuy.Infrastructure/PublicCatalog.cs`
- `src/GroupBuy.Infrastructure/SellerCommerceService.cs`
- `tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs`
- `tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs`
- `tests/GroupBuy.IntegrationTests/Sprint2CommercialRecoveryTests.cs`

## Activation checkout correction — 4 December 2026

This is a correction to the existing Seller MVP endpoint, not Sprint 3 or a new payment flow. Previous implementation evidence and overall Seller delivery blockers remain unchanged.

`POST /api/v1/seller-mvp/me/activations/{id}/phonepe-checkout` remains bodyless and authenticated. The route first uses the existing owned activation read, preserving active-account and seller ownership checks. It then explicitly rejects unavailable Seller MVP/PhonePe configuration before invoking checkout preparation or contacting a provider. Checks include PhonePe provider Enabled, CheckoutEnabled and SellerActivationCheckoutEnabled. Production flags and credentials were not modified.

For an owned pending paid activation after trial expiry, disabled checkout returns **HTTP 503**, `Content-Type: application/problem+json`, `Cache-Control: no-store`, `Referrer-Policy: no-referrer`. Core response fields are:

```json
{"title":"Checkout unavailable","status":503,"detail":"Online checkout is currently unavailable."}
```

Standard framework Problem Details metadata may accompany those fields. There is no checkoutUrl or success checkout payload. Anonymous access remains 401; an activation belonging to a different seller or a missing activation remains 404. Authentication and ownership are evaluated before the configuration rejection. Unexpected implementation/provider exceptions retain the existing error pipeline; this correction does not broadly translate InvalidOperationException into 503.

The pending activation is preserved with the same ID, 10000 INR paise and original payment expiry, null verified/starts/ends timestamps and no granted entitlement. Disabled requests create no PhonePe mapping or provider attempt. Repeating checkout is safe; replaying the original activation creation intent recovers its ID, while a distinct creation intent conflicts while that payment is pending. An expired payment intent still follows the existing expiry rules; this correction does not extend it. Enabled mocked checkout retains the existing persistent mapping, initiation lease, encrypted URL, replay/concurrency protection and verified reconciliation requirements. A checkout URL is never evidence of paid activation.

Root cause: the previous route directly invoked InitiateSellerActivationAsync. PrepareSellerActivationAsync throws InvalidOperationException for disabled configuration, which reached the generic HTTP 500 handler because the seller route lacked the explicit unavailable boundary used by existing checkout endpoints. Only SellerMvpEndpoints.cs changes shipping behavior; shared preparation/initiation/verification/reconciliation code and database schema remain unchanged.

Frontend retest: use an approved synthetic seller with an expired trial in an isolated environment; create or recover one PendingPayment activation through the existing paid activation endpoint; leave PhonePe checkout disabled; call the same bodyless checkout endpoint with that activation ID. Expect the 503 Problem Details above on repeated attempts, keep the pending activation for recovery and show checkout unavailable. Do not navigate to a payment URL or create another activation automatically. Confirm activation detail remains pending/inactive. Test anonymous and another seller's session separately for 401/404. Do not enable real payments for retesting. Production provider onboarding/configuration remains a separate prerequisite.

Correction validation passed: 33/33 Seller MVP cases and 44/44 relevant payment cases; after retaining explicit 200 checkout schema and adding 503 OpenAPI response metadata, all six checkout cases plus the existing OpenAPI regression passed again (7/7). Final units293/293, Release build with zero warnings/errors, model, whitespace and secret/production-connection checks passed. No correction blocker remains. Restart the isolated API using the rebuilt backend before frontend browser retesting. The earlier 587-case full-suite report predates this route correction and is preserved as historical evidence, not represented as a rerun of the corrected build. Shared payment code and database schema are unchanged.
