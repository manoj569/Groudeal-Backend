# Backend Sprint 1 architecture and contracts

Date: 2 December 2026 (Asia/Calcutta). Baseline: `0be9194246cba2af923013515b3108023010c3f1`, `feature/physical-market`.

This document completes the approved **design** tasks S1-01–04. The commercial APIs, entities and workflows below are proposed for separately approved later implementation. Sprint 1 adds no route, DTO, business table or migration for them. Existing community demands are free interest and do not guarantee fulfillment. Existing group checkout quotes are not competing commercial seller quotations.

## Architecture and reuse

Traceability: ARCH-001/003/009/029, API-016/017, DEM-006/011/015/034/038/039/040/052–064, QUO-015/019/023/024/057/061/063/081, INS-009/010, INV-014–025/032, PAY-012/034–038.

Retain the modular monolith: Domain owns invariants and state, Application owns actor-aware contracts, Infrastructure owns transactional EF/Npgsql persistence and external adapters, API owns authenticated transport. No new service, message broker, generic order framework, parallel payment rail or inventory database is justified for the pilot.

| Boundary | Reuse | Later additive work |
|---|---|---|
| Customer/roles/ownership | Identity, Actor, current account/role/version checks, admin MFA, bounded ProblemDetails | Demand/quote owner and seller permissions checked on every operation |
| Community interest | DiscoveryDemandService, DemandContracts, customer membership and seller opportunities | Optional public community identity linked to separate private commercial request; no automatic conversion |
| Commercial request/pricing | Catalog ownership, authoritative variants/units, eligibility and serviceability | Private DemandRequest, versioned seller-authorized PricingRule/Slab/Availability and immutable QuoteRevision |
| Direct purchase | Marketplace.InstantOrders, existing InstantOrder/PhonePe mapping, cancellation guards and instant pickup pass | Demand provenance and later single-seller lines on existing direct aggregate |
| Conditional group purchase | Marketplace.PhaseOne/Checkout/OrderFulfillment, campaign PaymentOrder, webhook/refund/recovery jobs | Source-aware reads; retain real campaign identity, success/finalization and original provider operation |
| Stock | InventoryAvailability, seller-first locks, inventory Version, campaign allocations, existing direct holds | Extend the same formula and locks once for approved future lines/quoted orders |
| Evidence | Existing AuditLog/InternalNotification dedupe, trace IDs, structured safe logs | New commercial events written in the same local transaction; external channel consent/adapter separately approved |

No KYC document belongs in public catalog media. No ledger/settlement claim is implied by collection/refund support. No new live payment or notification capability is enabled.

## Proposed contract vocabulary and representation

All new identities are opaque UUIDs. Server UTC instants use ISO-8601 offsets; responses include `serverTimeUtc` for expiry UX. Money uses checked integer **paise**, currency `INR`; quantities use exact canonical decimal values, at most three fractional digits under the existing precision. Piece/Pack require whole counts. Unit quantity and pack identity must be explicit; kg↔g/litre↔ml normalization requires approved exact factors and catalog mapping, never an arbitrary Piece/Pack conversion. Existing decimal-INR instant DTOs remain unchanged.

`DemandRequest` has `id`, authenticated owner, optional `communityDemandId`, immutable revision history/current `version`, `status`, `categoryId`, optional canonical `productId`/variant, bounded `specification`/brand/preferences and substitution consent, positive `quantity`/`unit`, private location/address reference, requested radius, `requiredAtUtc`, optional budget in paise, `expiresAtUtc` and timestamps. Do not expose precise coordinates, contact details, private instructions, budget or accepted-price/payment identifiers through public community/share projections. Accept actual location only from the customer and validate coverage server-side; no invented service areas.

Proposed request lifecycle: `Draft → Published → Selected → Ordered`; unselected requests may become `Cancelled`/`Expired`. All mutations require owner, expected version and valid current state. Editing material specifications after publication creates a revision and invalidates unselected quotes; paid orders retain their accepted immutable terms. Public free-interest lifecycle is separate.

`SellerPricingRule` binds authenticated seller, owned active variant/specification, unit, revision, seller-authorized quantity slabs, valid hours/capacity, fulfillment modes and acceptance/preparation constraints. Persist authorization/provenance. Automatic quoting is allowed only from an active authorized compatible revision; no fabricated seller price or assumed cheapest selection. Changes affect new quotes, never captured orders. Manual quotes use the **same** snapshot/expiry/ownership validation as automatic quotes.

`QuoteRevision` includes quote ID/revision, demand ID/version, seller ID, `Automatic|Manual`, optional rule ID/version (mandatory for automatic), exact variant/specification, quantity/unit, unit-price/slab snapshot, subtotal, delivery, separately disclosed approved gateway/statutory charges, commission `0`, platform fee `0`, total/currency, fulfillment location/mode, preparation/required-time commitments, issued/expiry times and status. The server computes all amounts; the customer supplies selections, never authoritative totals. Until statutory/provider commercials are approved, do not invent a rate or silently add a fee.

Proposed quote states: `Active → Selected → Ordered` or `Expired|Withdrawn|Superseded`. A manual revision increments revision, retains prior terms for audit, and supersedes only unselected offers. Selected price cannot be silently edited, extended or repriced; a material change requires explicit customer acceptance through a fresh approved intent before payment. Customer independently selects a preferred eligible seller; sorting by price is optional and does not select one.

### Validity and price lock

Proposed configurable default TTL is **30 minutes**, bounded by real seller availability and fulfillment feasibility. Effective expiry is the earliest of `issuedAtUtc + configured TTL`, request expiry and latest feasible acceptance cutoff derived from seller hours/preparation/required time. Bounds and holiday/time-zone treatment require product/operations confirmation before implementation. The API returns effective expiry and server time; frontend countdown is advisory. Expiry at the boundary is rejected using server time under lock.

A displayed quote is not a stock hold. At explicit selection/checkout, revalidate quote revision, request version, current owner/seller/account/catalog eligibility, coverage, feasibility and stock; bind the accepted immutable price/fee snapshot **before** starting payment. A separately bounded existing order hold cannot silently outlive approved quote/availability/payment constraints. Reject/requote if insufficient payment time remains. Expired holds and late capture follow existing compensation/recovery behavior, never revive capacity without authority.

Pricing slab semantics remain **unresolved**: whole-order versus incremental, exact boundaries/MOQ/MAX, overlap validation, package normalization, tie/matching precedence, eligible shared quantity and withdrawal/repricing consent. No executable slab algorithm or illustrative seller rule is added in Sprint 1.

## Proposed routes and concrete payloads — NOT IMPLEMENTED

Route names are handoff proposals, not advertised runtime capabilities. Later implementation must provide reviewed OpenAPI and frontend acceptance before enabling them.

| Method and route | Input | Output/status | Guard |
|---|---|---|---|
| POST `/api/v1/demand-requests` | Category/product/specification, quantity/unit, private location/radius, required time/preferences/budget; idempotency key | 201 private draft with version/timestamps | Customer; no owner ID from client |
| GET/PATCH `/api/v1/demand-requests/{id}` | PATCH expected version + material fields | 200 current private revision; 409 stale version | Customer owner; foreign/missing 404 |
| POST `/{id}/publish` or `/{id}/cancel` under demand-requests | Expected version + idempotency key | 200 resulting request | State/expiry/owner checked; paid cancellation not implied |
| GET `/api/v1/demand-requests/{id}/quotations` | Bounded page/pageSize | 200 quotes plus typed availability/no-quote reasons, effective expiry/server time | Request owner only; read does not reserve/select |
| POST `/api/v1/demand-requests/{id}/quote-requests` | Expected request version, explicit retry/manual request intent/key | 202 matching/manual-request state | Bounded dedup/rate limit; no guarantee of seller response |
| GET `/api/v1/seller/demand-requests` | Bounded eligible opportunity filters/page | 200 minimal compatible opportunity projection | Verified active seller; no competing quotes/customer PII |
| POST `/api/v1/seller/demand-requests/{id}/quotations` | Expected request version, owned variant, authorized terms/expiry/key | 201 immutable quote revision | Seller eligibility/availability/unit/amount constraints |
| PUT `/api/v1/seller/pricing-rules/{id}` | Expected rule version, explicit authorized slabs/availability/key | 200 new rule revision | Owning verified seller; unresolved slab semantics block activation |
| POST `/api/v1/seller/quotations/{id}/withdraw` | Expected quote revision/key | 200 withdrawn state | Owner seller; cannot withdraw accepted paid terms |
| POST `/api/v1/quotations/{id}/select` | `revision`, `requestVersion`, fulfillment choice, idempotency key | 200 selection ID, accepted snapshot, source-qualified existing order reference and hold expiry | Atomic owner/expiry/stock check; competing selection conflict |
| POST `/api/v1/me/cart/checkout` | Expected cart version/key, fulfillment selection | Existing direct order/payment identity, immutable line/fee totals | Later single-seller contract only; no mixed seller checkout |

Example proposed select input:

```json
{"revision":3,"requestVersion":2,"fulfillmentMode":"SellerPickup","idempotencyKey":"customer-generated-unique-intent"}
```

Response shape: `selectionId`, `quoteId`, `revision`, `snapshot` (quantity/unit, subtotal/delivery/approved charge components/total/currency), `orderRef:{source:"Demand",id}`, `holdExpiresAtUtc`, `serverTimeUtc`. IDs are generated by the backend; no payment/pass credentials appear in public links. Successful replay returns the original binding; same key with different payload returns 409. The transaction that binds selection and order cannot expose a completed selection without its durable order identity.

Proposed errors use existing ProblemDetails envelope (`status`, `title`, `code`, `traceId`, optional field errors): 400 invalid quantity/unit/specification/time, 401 unauthenticated, 403 ineligible role/account, 404 foreign/missing resource, 409 `stale_version|quote_expired|quote_superseded|selection_conflict|stock_unavailable|idempotency_conflict`, 429 attempt/rate limit, 503 provider/media/coverage capability unavailable. These **new codes are proposals**, not existing response promises. No enumeration of another customer's demands/quotes/orders.

No-quote result distinguishes `NoAuthorizedRule`, `NoCompatibleSeller`, `UnavailableAtRequiredTime`, `OutsideApprovedArea`, `InsufficientStock`, `AwaitingManualQuote`, `Expired` and `NoResponse`; names need final API review. Display manual quotation request, explicit specification/time/quantity adjustment or independently selected existing Group/Instant alternatives. Never auto-convert free interest, fabricate a quote, force sharing, promise a discount or charge on a GET.

## Common order-source and single-seller cart design

`OrderRef = { source: GroupBuy|InstantBuy|Demand, id }` is a proposed read discriminator. GroupBuy retains its real campaign PaymentOrder/reservation/fulfillment/provider identities. InstantBuy retains InstantOrder, existing payment mapping and secure instant pickup. Demand should extend the existing direct aggregate with source/provenance, not create a third payment/pickup system or fake campaign. A validated source-to-aggregate bridge is an application boundary, not a second order ledger. Source-qualified ownership lookup precedes every payment/pass/fulfillment action.

Future additive direct columns: SourceKind with backward-compatible existing-order default and nullable accepted DemandQuote/Revision reference; eventual order lines/cart. Exact schema requires Sprint 2 review. Unique accepted-quote/order and customer-intent constraints enforce one conversion; all captured financial history stays immutable. No migration/backfill is performed now. Future rehearsal must reconcile one-line historic header totals/quantity/stock/provider identity before readers switch; do not sum both header and lines.

Cart design is one customer, one seller, one currency and one compatible fulfillment selection per checkout, with independently validated line IDs/variant quantities and expected cart version. Multiple products are mandatory later; multi-seller checkout is deferred beyond MVP. Proposed pilot simplification keeps conditional group participation separate from direct cart checkout. Mixing quoted and instant lines requires explicit approval of expiry/price/fulfillment compatibility; single-seller approval alone does not authorize it. Reject cross-seller lines before holding any stock. One atomic all-line hold, one existing direct order/provider identity; fail all lines if any is unavailable. No partial charges/order on a failed cart transaction.

Shared demand groups compatible interest/quantity only. Each customer separately accepts terms, selects a seller, owns an individual commitment/order/payment/fulfillment and cancellation rights. Never use one customer's authorization to spend another's money. Improved group pricing, joining/leaving and withdrawal rules require founder/seller confirmation. No merged payments, silent captured-price changes, referral wallet/cashback or platform-funded discounts.

## Shared inventory and transaction specification

Existing `InventoryAvailability.Rows` computes free quantity from physical `Inventory.AvailableQuantity` minus all campaign `CommittedQuantity` minus direct pending-unexpired/Paid/ReadyForPickup holds. A campaign allocation already reserves its stock: do not subtract its paid customer reservations again. Fulfillment consumes physical quantity and releases corresponding allocation/hold exactly once in the existing flow. Confirmed sold is an order/fulfillment fact, not a new mutable counter to subtract a second time. Terminal/expired/cancelled direct states no longer hold stock; late capture must not revive an expired hold.

For future cart/quote conversion, lock seller first, then variants/other shared resources in deterministic sorted-ID order, matching current seller-first mutation paths. Recompute authoritative free stock inside the transaction, validate all lines/eligibility/versions/accepted snapshots, create one durable order/hold and audit/notification intent, then commit. Reuse xmin/Version and unique keys; do not rely on frontend availability or read-then-write without locks. Quote selection versus direct/group allocation must serialize through the same seller authority.

Payment gateway requests occur outside long database locks using the existing durable provider identity/idempotency/lease/recovery pattern; a remote request and PostgreSQL commit are not a distributed ACID transaction. Response loss returns existing order/recovery state; never issue another charge to resolve uncertainty. Expiry, unpaid cancellation, failed payment, campaign failure, retries and fulfillment must claim a guarded transition under lock and release/consume once. Paid cancellation/refund policy is unresolved; retain existing restrictions until separately approved. Quantities cannot become negative or exceed physical capacity across any source.

### Later implementation acceptance vectors (design, not runtime passes)

| Race/input | Required outcome |
|---|---|
| Group allocation and direct/quoted/cart checkout compete for last unit | At most available physical capacity committed; loser typed conflict, no payment intent |
| Same quote selected concurrently/replayed after lost response | One accepted snapshot/order/hold/provider identity; identical replay recovers it |
| Same key with altered quantity/seller/quote revision | 409; original order unchanged |
| Stock/availability changes after quote display | Revalidate under lock; fail/requote with no silent price increase |
| Hold expiry versus capture | Existing valid claim wins; invalid late capture enters durable compensation/recovery, never oversells |
| Duplicate cancel/expiry/failure events | Release once; never credit stock twice |
| Multiple cart lines including one unavailable/cross-seller line | Entire checkout rejected atomically; no partial hold/charge |
| Shared demand participant leaves/price improves | Individual accepted money/commitments preserved until approved explicit consent/policy |
| Foreign owner/seller, expired revision, invalid unit | No private data or side effect; typed owner/state validation |
| Service request | Service capacity/redemption contract; never fabricated physical delivery/pickup |

## Pilot simplifications and unresolved approvals

Reuse existing catalog variants, existing orders/payment recovery, free pickup, current audit/notification infrastructure and founder-managed approved-area group delivery. Keep one locality/five sellers/100 customers as a target, never configuration invented by this sprint. No new enterprise orchestration, warehouse or multi-seller checkout. Preserve mandatory automatic **and** manual quotes, individual seller selection, multi-product single-seller cart, inventory integrity, zero fees and optional WhatsApp-first Share & Save in their approved later sprints. Screen reuse can reduce the proposed 82-view baseline; it cannot delete mandatory behavior.

Founder review is still needed for slab algorithm, shared commitment consent, selected quote/hold/payment-window policy, cart source composition, paid cancellation/refunds/no-show/late capture, approved fees/tax/legal/settlement calendar, provider marketplace capabilities, real seller availability and pilot service area. Sprint 1 records these decisions without activating business rules or Sprint 2.
