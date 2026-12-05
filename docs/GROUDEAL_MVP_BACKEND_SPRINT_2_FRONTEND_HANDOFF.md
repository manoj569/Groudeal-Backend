# Backend Sprint 2 frontend handoff

**READY FOR FRONTEND INTEGRATION AND COMBINED ACCEPTANCE — 3 December 2026 IST.** This is a backend source/focused acceptance checkpoint, not production release approval. The persistent executable contract is the leading section of GROUDEAL_MVP_BACKEND_SPRINT_2_PROPOSED_API_CONTRACTS.md; its historical planning section is clearly separated.

## Verified checkpoints

A: additive foundation and DTOs finalized; ten tables/two migrations applied on disposable PostgreSQL, generated Up SQL reviewed, no pending model changes.
B: authenticated demand draft/publish/full replacement edit/cancel/history and seller pricing/availability APIs verified.
C: bounded automatic generation, explicit manual opportunity/quote/revision/withdrawal, current-revision comparison and private owner/seller access verified.
D: atomic selection into existing InstantOrder, shared three-model stock authority, verified capture/refund-review, seller preparation and existing secure pickup verified.
E: 70 distinct accepted PostgreSQL integration cases (35 Sprint 2 + 35 compatibility/recovery), 15 unit cases, zero outstanding failures. Dependency/secret/whitespace/preservation/cleanup checks passed. Full backend and combined frontend regressions remain release gates.

## Exact integration surface

Forty-three new mapped routes are enumerated in the executable contract and implemented in src/GroupBuy.API/CommercialEndpoints.cs. DTOs are in src/GroupBuy.Application/CommercialContracts.cs. Domain enums serialize as their string names. Public capabilities/products are under /api/v1/commercial. Owned customer operations are under /api/v1/me/commercial-demands and /api/v1/me/commercial-orders. Seller operations are under /api/v1/seller/commercial. Admin configuration/monitoring/current demand/activity/reason reads and reviewed mutations are under /api/v1/admin/commercial.

Authentication uses existing Customer/Seller policies and active account checks; Admin requires existing MFA. Seller/customer authority comes from claims, never a client owner ID. Private foreign resources return 404. Existing no-store, restricted CORS, audit and rate limits apply. Idempotency-Replayed is an exposed true/false response header on commercial mutations; demand/selection bodies also carry replayed.

## Customer intent and recovery

POST draft generates its UUID. PATCH fully replaces requirements, including explicit null fields, with expectedVersion. Material edits/explicit automatic refresh create a new immutable demand revision and invalidate earlier quotations immediately. Never automatically publish/select/renew/charge because of route navigation, polling, refresh or logout.

Display current demandVersion, quotation headerVersion, immutable quotationRevisionId and termsDigest. Submit those exact accepted facts with one intent key; backend rechecks ownership/state/stock/capacity/price/timing under locks. Retry the same payload/route/key after uncertain response; mismatch gives 409. Selection replay returns the same direct order/hold, even after expiry. Owner demand detail recovers orderRef. A later command may have changed current state/version, so always render the returned state. Manual quote mutation retries recover the originally applied revision, which may now be Superseded.

Expected budget is private and advisory. aboveExpectedBudget appears only in owned customer quote/comparison responses; seller projection is null. Above-budget quotes remain selectable. Do not force cheapest seller or infer a discount from another seller's quote.

## Quantity, money and time

Quantity uses the exact variant unit/package; Piece/Pack are whole counts, supported weighted units have at most three decimals. Do not perform implicit package conversion. Slabs are whole-quantity, minimum inclusive/maximum exclusive, with nullable final maximum and no overlap. Missing authorization uses explicit manual fallback.

Commercial prices are integer **paise**. Nested existing InstantOrderResponse unitPrice/totalAmount remain decimal **INR**. ProductSubtotalMinor and GrossProductMinor are seller-authorized tax-inclusive gross item amounts. TaxMinor is null, taxTreatment IncludedUnspecified, taxBreakdownStatus NotCalculated. No invented rate/invoice. Commission/platform fee and pickup delivery fee are zero. paymentChargeMinor is null with paymentChargeStatus ProviderConfirmationRequired; no charge is silently added. Locked total is the gross item amount. Provider fee/statutory policy must be confirmed before live use.

UTC instants and serverTimeUtc are authoritative. Seller offset-bearing instants are normalized to UTC; render Asia/Kolkata locally. Default quote validity 30 minutes, seller 10–60 minutes, bounded by real acceptance/preparation/request constraints. Selection requires at least 360 seconds, holds at most ten minutes and never outlives the quote/cutoff; existing provider preparation requires 300 seconds plus its 30-second safety deduction. No renewal. A selected paid order continues through existing fulfillment independently of later quotation expiry.

## Location, availability and unsupported modes

Require an actual customer-selected point, supported radius and configured area. Seller actual coordinate/address digest must be reviewed; public business pickup data are snapshotted. No postal centroid, fictional PIN/coordinate or fabricated distance. Customer exact point, budget and instructions are encrypted and omitted from seller opportunities/quotation terms. Sellers see only necessary product/quantity/coarse area/time facts and their own quotes.

Sellers declare dated acceptance/fulfillment windows, preparation time, fresh attestation and dedicated residual commercial capacity. Capacity is separate from physical stock and covers completed/prepared work appropriately. The backend checks both. Quote stock is an indicative snapshot, never a hold.

Free SellerPickup is executable. FounderDelivery preference yields explicit DeliveryUnavailable, never silent pickup. Services cannot become physical orders; existing service redemption stays separate. Production service areas remain intentionally unconfigured and fail closed. Capability configurationReady/pickupAvailable reflect missing configuration.

## Existing order/payment/pickup APIs reused

Use orderRef.id from selection:
- POST /api/v1/instant-orders/{id}/checkout: existing PhonePe-compatible checkout, original payment mapping/idempotency.
- GET /api/v1/me/instant-orders/{id}, payment/status/refunds reads and POST /api/v1/me/instant-orders/{id}/cancel: existing owned recovery/unpaid cancellation.
- GET /api/v1/me/commercial-orders and /{id}: same direct rows with immutable accepted snapshot, sourceKind Demand, requiredAtUtc and current payment/preparation/fulfillment display.
- POST /api/v1/seller/commercial/orders/{id}/prepare: paid source order only; retries cannot repeat preparation.
- POST /api/v1/seller/instant-orders/{id}/ready and /redeem; POST /api/v1/me/instant-orders/{id}/pickup-pass: existing secure opaque QR + six-digit backup, attempt lock and exactly-once inventory debit. Customer cannot complete its own order.

Default legacy Instant list excludes Demand. Existing campaign order/profile counters retain their original meanings; commercial collection totals are explicit and must not be mislabeled as global counts. Paid cancellation remains the existing support/policy-required path; never infer a new automatic entitlement. Invalid/late/cancelled captures use existing RefundPending/full-refund review infrastructure, never another hold/order.

Notification resource types are role-aware: customers can resolve owned demand/quotation revisions. Seller quotation notices should open the seller's own quotation inbox and match its returned revision/header, never a customer-only private route. Expired/superseded notices may safely open the inbox. Internal records are durable; no external WhatsApp/email/SMS sends were enabled.

## Integration and release gates

CommercialDemand:Enabled defaults off. Selection also requires Commerce:InstantCheckoutEnabled; actual checkout retains all PhonePe flags/provider checks. Use a fresh isolated integration database with synthetic fixtures/simulated payments for combined acceptance. No long-lived acceptance API/database is left running by this task. Do not repurpose the protected Sprint 5.1 environment or enable production configuration.

Remaining release dependencies: confirmed PhonePe marketplace/fee capabilities, applicable verified KYC/evidence, actual approved pilot area/coordinates/operating data, tax/invoice/retention/paid cancellation/refund/settlement policy, hosted TLS/media acceptance and complete backend/combined frontend regression. No production grant/migration/payment/payout/hosting approval is inferred.

Direct checkpoint communication is explicitly authorized only to the existing chat “Integrate APIs for first 10 screens”. Contract/status messages contain no credentials, production connections or customer private data. Backend has not edited frontend files.


Pilot safety bounds: automatic matching examines at most 50 rules/20 sellers; opportunity filtering is bounded to 100 candidate current requests; configuration snapshots are bounded to the first 100 rows. Public definition/history APIs paginate. An exceeded matching bound is Incomplete or an explicit capacity error, never a definitive no-seller result. Do not present these bounded snapshots as unlimited catalog/marketplace coverage.


Coordinate inputs accept at most seven decimal places as actual latitude/longitude pairs; preserve the selected point and apply that precision before submission. Required/availability times must be explicit ISO instants; UTC output is authoritative. Keep the original submitted intent payload for recovery rather than rebuilding it from a later resource snapshot.



Acceptance follow-up: frontend correctly identified that stored seller pricing revisions had no historical GET. Added seller-owned paginated GET /api/v1/seller/commercial/pricing-rules/{id}/revisions. Dedicated DTO CommercialPricingRevisionView exposes id, ruleId, revisionNumber, isCurrent, slabs, effectiveFromUtc, effectiveUntilUtc, pricesIncludeApplicableTaxes, quoteTtlMinutes, createdAtUtc and serverTimeUtc. Newest revision first; PageResponse envelope. No mutation keys, authorization evidence or customer data exposed. History stays readable when its own rule is paused. No migration or price/selection behavior change. Correction focused validation PASSED: two PostgreSQL integration tests and fifteen unit cases, Release build, EF no-pending-model, security/whitespace and cleanup checks. Retain the earlier accepted evidence.

