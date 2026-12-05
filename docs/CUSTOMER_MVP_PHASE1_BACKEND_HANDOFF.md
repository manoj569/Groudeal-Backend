# Customer Backend MVP Phase 1 handoff

Completed: 5 December 2026 IST. Customer implementation and focused validation passed. No production-readiness claim. Seller MVP, its checkout correction and previous audit/validation evidence are preserved.

## Scope and architecture

Customer APIs compose the existing Identity/OTP/Google, Seller MVP policy and activation, catalogue, GroupBuyCampaign, PaymentOrder, Reservation, InstantOrder, shared inventory, pickup, PhonePe, refunds, audit, notification and support-ticket infrastructure. There is no parallel financial or inventory authority. Customer-created groups copy seller-authorized root campaign terms into the same campaign engine; creation itself neither collects payment nor fabricates a participant. Only committed captured/collected purchases count. Tentative counter entries do not count.

Delivery partner and new seller-managed delivery are excluded from Phase1 by the latest founder decision. New delivery stays disabled; existing delivery records and authorized completion/cancellation/refunds remain accessible. Positive delivery acceptance is Phase2 and is not a Phase1 blocker.

## Configuration and capabilities

CustomerMvp:Enabled=true and SellerMvp:Enabled=true opt into the Phase1 acquisition surface. No production configuration is changed. GET /api/v1/customer-mvp/capabilities reports the effective mode, existing seller feature authority, actual payment availability, zero commission/platform/pickup fees, cross-locality pickup and explicitly unavailable new delivery. With mode disabled it reports Enabled=false; private order history remains authorized independently of new acquisition flags. Seller feature overrides still govern core operations. Customer Phase1 blocks advanced demand/quotation/tier initiation even if a stored advanced override exists; historical owned transaction operations remain available.

PhonePe/payment/instant checkout flags retain their existing meanings. Unconfigured provider and live marketplace settlement qualification remain external release dependencies. No invented payment URL, service area, PIN, coordinates, tax, reference price or sales count is supplied. Pickup browsing does not require configuring the intentionally unconfigured production delivery area.

## Public APIs

All paths below use /api/v1/customer-mvp. Requests are rate-limited and responses are no-store/no-referrer. Money fields ending Minor are integer INR paise; quantities count variant units. No private seller costs/documents, guest receipt secrets or customer details are exposed.

| Method | Path | Response |
|---|---|---|
| GET | /capabilities | Effective capabilities and server time |
| GET | /home | Categories, shops, products and genuine incomplete near-threshold groups |
| GET | /products | PageResponse<CustomerProductView> |
| GET | /products/{variantId} | CustomerProductDetail with quantities, current prices, equivalent-variant savings, pickup and current seller offers |
| GET | /products/{variantId}/groups | Paginated actual incomplete groups, optional requested quantity recommendation |
| GET | /shops | Paginated approved/open/activated shop views |
| GET | /shops/{sellerId} | Permanent shop resolution and eligible catalogue; expired activation shows unavailable acquisition |
| GET | /groups/{groupId} | Actual group status, including closed/expired status; no automatic reassignment |
| GET | /share?sellerId=... | Optional variantId or groupId; approved origin URL, optional WhatsApp URL and actual alternatives |

Browse filters: page/pageSize, query, categoryId, sellerId, variantId, city, locality, postalCode, optional latitude+longitude and radiusKm, sort and mode. Sort values: recent, price_asc, price_desc, near_complete, distance. Mode: all, instant, group. InStockOnly defaults true. Page size is bounded by the existing pagination validator. PINs use six-digit syntax; location labels filter actual pickup addresses. A radius requires an actual coordinate pair and is bounded0.1–200km. Geographic distance/filtering runs in PostgreSQL before pagination. GPS is optional for ordinary browsing. A selected browse locality is not a home-address eligibility restriction: another locality's group can be joined with its explicit pickup commitment.

The nullable `brand` field returns only the existing public brand attribute when available; arbitrary variant metadata is not exposed. The catalogue is per variant, supporting premium/everyday products across eligible categories and retailer/wholesaler shops using the same architecture. Savings compare the same variant's actual Instant Buy and seller-authorized group price; no artificial reference price is introduced. Group previews are bounded, with a separately paginated complete group endpoint. Participant count represents qualifying purchase/receipt commitments, not a fabricated unique-person count for anonymous receipts.

## Authenticated APIs

/me routes require the existing Customer policy and active owned account. Owner IDs are derived from validated claims, never request fields. Existing register/login/logout, OTP/Google, profile completion, consents, addresses, support reads and pickup endpoints are reused.

| Method | Path after /me | Contract |
|---|---|---|
| GET / PUT | /preferences | Protected saved locality and language; idempotencyKey and expectedVersion on writes |
| POST | /reset-password | Recent verified OTP/Google session and existing Identity password policy; revokes all old tokens |
| POST | /groups | CustomerCreateGroupRequest; seller offer reference only |
| POST | /groups/{id}/quote | Existing CheckoutQuoteRequest wrapped with pickup and policy/fee information |
| POST | /groups/{id}/confirm | Existing protected CheckoutConfirmRequest and checkout status/recovery engine |
| POST | /instant-checkout/preview | CustomerInstantPreviewRequest |
| POST | /instant-orders | Existing CreateInstantOrderRequest plus accepted price and listing version |
| GET | /orders | Owned group/instant/legacy/demand history with source/status pagination |
| GET | /orders/{source}/{id} | Existing detailed order contracts plus safe pickup and allowed actions |
| GET | /notifications | Existing durable notifications with owned valid customer deep links |
| POST | /support-tickets | Existing support table; optional owned source-qualified order; persisted command idempotency |

Typed contracts are in src/GroupBuy.Application/CustomerMvpContracts.cs. Existing DTO extensions are additive. Customer order projection reuses the seller order read authority with explicit customer predicates on each source; it does not copy orders. Anonymous seller-assisted receipts remain on their existing bearer-authorized guest routes and are never claimed by an unrelated registered account.

## Purchasing examples and state rules

Create an empty group from actual server-returned seller offer terms:

```json
{"idempotencyKey":"customer-group-intent-001","offerId":"ACTUAL_SELLER_OFFER_ID"}
```

The server copies seller, variant, pickup location, fixed price, threshold and deadlines. Customers cannot set them. One customer's still-open group for the same offer prevents another distinct creation intent; exact retries recover the original ID. A new group is possible after confirmation while the seller offer is still valid. Native guards enforce provenance and authorized copied terms.

Request a group quote:

```json
{"quantity":6,"fulfillmentMode":"SellerPickup"}
```

Confirm the issued quote using its opaque quoteId. The existing server fingerprint rejects material term changes, including listing policy changes; a new customer acceptance is required. A raw legacy group payment request cannot bypass quote acceptance in Customer MVP mode. Quoting alone does not reserve stock; confirmation creates the existing order/hold. Actual verified/collected payment commits. At an authorized2500-paise/kg price and6kg threshold, 1+5, 2+2+2, single6, single8 and4+5 use that fixed price; threshold is not a capacity ceiling. Confirmed groups close to new participants. No customer is moved to another group without consent.

Instant preview:

```json
{"variantId":"ACTUAL_VARIANT_ID","locationId":"ACTUAL_PICKUP_ID","quantity":2}
```

Create the existing InstantOrder with accepted unit price and policy version:

```json
{"productVariantId":"ACTUAL_VARIANT_ID","sellerLocationId":"ACTUAL_PICKUP_ID","quantity":2,"idempotencyKey":"instant-intent-001","expectedUnitPriceMinor":3500,"expectedPolicyVersion":1}
```

A changed price/listing, invalid increment, unavailable seller/location or insufficient shared stock rejects acquisition. Retries recover the same hold/order; checkout URLs come only from the configured provider and existing initiation/reconciliation engine. Backend-verified payment, not a client redirect, grants financial success. Platform and pickup fees are zero. Listed seller product prices are charged without inventing separate tax/gateway fees; confirmed invoice/tax/charge policies remain external dependencies.

The existing signed quote confirmation, payment status/recovery, cancellation and pickup pass APIs remain the transition authority. Customers cannot mark fulfillment complete. Existing paid orders and original pickup commitments survive activation expiry, archival and mobile-stop changes. Refund initiation notifications reuse durable internal notifications and refer to the actual refund, with owned order links.

After group payment succeeds and the campaign confirms, inspect `GET /me/orders/GroupBuy/{orderId}`. Its `fulfillment` is the existing fulfillment response; when `allowedActions` contains `confirm_fulfillment_choice`, call the existing `POST /api/v1/mvp/customer/fulfillments/{fulfillmentId}/confirm-choice` before seller preparation. Once ready, use the existing `/pass` endpoint on that fulfillment. Display the returned secure pass only to its owner; do not place it in public links. Seller verification consumes it through the existing one-time redemption engine. The customer detail does not grant a completion action.

Group confirmation body:

```json
{"quoteId":"OPAQUE_QUOTE_RETURNED_BY_THE_SERVER"}
```

An instant preview for two units priced at 3500 paise returns these monetary fields (other fields follow `CustomerInstantPreview`):

```json
{"quantity":2,"unitPriceMinor":3500,"subtotalMinor":7000,"platformFeeMinor":0,"pickupFeeMinor":0,"totalMinor":7000,"policyVersion":1,"currency":"INR"}
```

Browse pagination defaults to page 1 and pageSize 20. Responses use `{ "items": [], "page": 1, "pageSize": 20, "total": 0 }`; an empty result is valid. Optional query parameters are genuinely optional. Send paired coordinates only after customer consent and selection, and retain explicit pickup acceptance independently of saved browse preferences.

## Authentication and error handling

Reuse existing bearer authentication and Customer authorization. Anonymous access to `/me` is rejected; an authenticated principal must satisfy the role and active-account checks. Foreign order/group fulfillment resources resolve through existing ownership guards, without exposing another customer's record. Register/login/OTP/Google and notification read-state contracts remain unchanged.

Business errors use existing ProblemDetails with `status`, `title`, `detail`, `instance`, `traceId` and `code`. For example, pickup-only checkout rejects new delivery with HTTP 503 and code `delivery_not_operational`. Disabled acquisition/provider features return 503; invalid quantities/filter syntax return 400; stale terms, optimistic concurrency and incompatible idempotency replays return 409; missing/foreign owned resources return 404. Authentication failures use the existing 401/403 authorization responses. Respect 429 rate limits. Never treat a 503, redirect, pending order or locally supplied success flag as verified payment or activation.

## Customer change inventory

New files: `src/GroupBuy.API/CustomerMvpEndpoints.cs`; `src/GroupBuy.Application/CustomerMvpContracts.cs`; `src/GroupBuy.Domain/CustomerMvp.cs`; `src/GroupBuy.Infrastructure/Database.CustomerMvp.cs`; `src/GroupBuy.Infrastructure/Marketplace.CustomerMvp.Core.cs`, `.Discovery.cs`, `.Orders.cs`; migration `20261204165938_CustomerMvpFoundation.cs` and its designer; `scripts/grant-customer-mvp-test-runtime.sql`; four `tests/GroupBuy.IntegrationTests/CustomerMvp*Tests.cs` files; this handoff and its validation report.

Existing files extended: API `Program.cs`, `SellerMvpPolicy.cs`; Application `CustomerProfileContracts.cs`, `InstantOrderContracts.cs`, `OperationsContracts.cs`; Domain `CustomerProfile.cs`, `Models.cs`, `Operations.cs`; Infrastructure `CustomerProfileService.cs`, `Database.cs`, `Marketplace.Checkout.cs`, `Marketplace.InstantOrders.cs`, `Marketplace.PhaseOne.cs`, `Marketplace.SellerMvp.Orders.cs`, and `Migrations/MarketplaceDbModelSnapshot.cs`. Existing shared changes add quote/price acceptance, customer scoping, additive notification/support fields and model registration. The entry hash manifest distinguishes these changes from the pre-existing Seller/Sprint worktree changes. No frontend source changes are included.

## Profile, recovery and support

Preferences contain language and optional saved city/locality/PIN/coordinates/radius, protected per customer at rest. A PUT with null location clears it. Existing account/profile/consent/address controls remain available. Password recovery uses an existing verified OTP or Google login, followed within five minutes by POST /me/reset-password with newPassword. Password-only sessions cannot reset without verification. Identity policies remain in force; reset increments token version and invalidates old sessions. Unverified legacy identities are not silently linked or taken over; existing identity-conflict handling remains.

Support categories: Payment, Quality, Quantity, GroupBuy, Pickup, Cancellation, Refund, Other. Supply idempotencyKey, subject, message and optionally both orderSource/orderId. Sources GroupBuy, InstantBuy, Demand, LegacyReservation must refer to that customer's order. Existing GET /api/v1/me/support-tickets reads the same history. Native database checks additionally reject foreign order reassignment.

Preference write example (null location clears saved location without affecting orders):

```json
{"idempotencyKey":"customer-preferences-001","expectedVersion":0,"preferredLanguage":"en","location":null}
```

First successful response:

```json
{"version":1,"preferredLanguage":"en","location":null}
```

Support example; replace the ID with an actual owned group order:

```json
{"idempotencyKey":"customer-support-001","category":"Pickup","subject":"Pickup assistance","message":"Please help with my collection.","orderSource":"GroupBuy","orderId":"ACTUAL_OWNED_ORDER_ID"}
```

The response is the existing support ticket (`id`, `category`, `subject`, `message`, `status`, `createdAt`, `updatedAt`, `resolvedAtUtc`) plus nullable `orderSource`/`orderId`. Source enum names are JSON strings under the existing serializer conventions. Use the returned order source together with its ID; identifiers alone do not identify a universal order table.

## Database and frontend integration

Migration20261204165938_CustomerMvpFoundation adds customer_mvp_preferences, nullable campaign offer/creator provenance and nullable support order references. Existing rows retain null references. FKs/checks/indexes and native provenance/ownership triggers are additive. Destructive Down is refused. No production migration or grants are executed. Runtime privilege validation uses only disposable roles/databases; production privileges need separately reviewed operational approval.

Reuse existing frontend routes: /store/{sellerId}?variantId=... and ?groupId=...; group orders /orders/{id}; instant orders /purchases/orders/{id}. No private token belongs in a URL. Sharing requires the approved HTTPS public frontend origin; .invalid URLs in tests are explicitly synthetic. Customer Frontend implementation is not part of this backend task.

## Validation and release dependencies

Frontend integration sequence:

1. Read capabilities from the intended development/test backend. Enable `CustomerMvp__Enabled=true` and `SellerMvp__Enabled=true` only in an authorized isolated environment; payment availability remains separately controlled by the existing provider flags. Do not infer enabled checkout from a visible price.
2. Browse anonymously with optional locality or consented coordinates. Resolve exact seller/variant/group IDs from public responses; use the permanent shop route for QR and sharing.
3. Authenticate with the existing customer flow before private reads or purchases. Preview instant terms, or fetch a group quote and display its price, expiry, quantity, pickup commitment and policies before confirmation.
4. Reuse the same idempotency key or issued quote for a retry of the same intent. On stale409, refresh and obtain fresh acceptance. On503 show unavailable checkout and retain the existing pending order; never manufacture a successful charge or checkout URL.
5. Use existing provider initiation/status/recovery contracts. Refresh owned history after server-verified payment. Follow `allowedActions` and the original fulfillment ID through choice confirmation, seller preparation and secure pickup.
6. Refresh history/notifications after transitions. Keep historical details accessible when acquisition becomes unavailable. Use owned source-qualified order IDs for support. Complete the separately deferred combined regression before release.

Validation passed: restore, final build (zero warnings/errors),83 focused unit cases,20 new Customer PostgreSQL cases,107 existing affected integration cases and3 final discovery/OpenAPI contract checks. EF pending-model, whitespace, secret/production-connection, preservation and owned-fixture cleanup checks passed. Full results, failed-attempt corrections and evidence are recorded in CUSTOMER_MVP_PHASE1_BACKEND_VALIDATION.md. No remaining Customer Phase1 backend implementation blocker was identified. The complete combined regression is deferred by founder decision until Customer and Admin work finishes. Earlier Seller and activation-correction evidence remains historical and is not represented as a new full-suite pass.

Carry forward the Seller Frontend's current246 unit passes,2 failures and9 worker startup errors; its earlier407-test pass is historical. Full current Chromium acceptance has no clean result (125/520 starts are not passes). Standalone screen-reader operation remains unverified. The corrected real-browser activation503 acceptance passed in the frontend report. PhonePe live/UAT marketplace qualification, verified settlement capability, actual compliance/cancellation/refund/tax/invoice policies, production configuration and final combined acceptance remain external release dependencies. No production launch is authorized by this implementation.
