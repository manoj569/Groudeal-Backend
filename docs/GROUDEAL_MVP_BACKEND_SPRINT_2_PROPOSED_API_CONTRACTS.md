# Executable contract checkpoint — 3 December 2026 IST

The original planning contract follows below as historical context. The executable checkpoint in this section takes precedence where names or shapes differ. Final focused acceptance is still IN PROGRESS. Do not infer implementation of a historical planned route absent from CommercialEndpoints.cs.

Executable DTO source: `src/GroupBuy.Application/CommercialContracts.cs`; endpoint source: `src/GroupBuy.API/CommercialEndpoints.cs`. The public commercial DTO uses integer paise; nested existing InstantOrderResponse uses decimal INR. UTC timestamps, serverTimeUtc, expectedVersion/headerVersion and immutable quotationRevisionId/termsDigest are authoritative. Draft POST generates its ID on the server. PATCH fully replaces requirements, including explicit nullable fields. A successful replay recovers the existing identity and current state; demand/selection responses expose replayed. All commercial mutation groups expose Idempotency-Replayed (true/false), including restricted-CORS exposure; manual quote retries return the originally applied revision even if later superseded. Owner-only aboveExpectedBudget is advisory; seller projections return null. No navigation or poll may write/select/charge.

CommercialPrice: seller-authorized tax-inclusive product subtotal and grossProductMinor equal the gross item total; taxMinor=null, taxTreatment=IncludedUnspecified, taxBreakdownStatus=NotCalculated. No fabricated rate/invoice. Commission/platform/delivery are zero for free pickup. paymentChargeMinor=null, paymentChargeStatus=ProviderConfirmationRequired; no provider charge is invented or silently added. totalMinor is the locked gross product amount. Live fee policy/provider capabilities remain a release dependency.

Feature CommercialDemand:Enabled defaults false. Direct selection also respects Commerce:InstantCheckoutEnabled; existing PhonePe checkout flags and readiness guards remain required. Production service areas remain unconfigured. Missing approved area/verified actual seller coordinates/explicit availability/commercial activation fails closed. Direct delivery is not executable and never auto-switches to pickup. Services are rejected from physical conversion.

Customer and seller routes require existing role/account/JWT checks; administration requires existing MFA Admin policy. Ownership is derived from actor. Customer exact coordinates, budget and instructions are encrypted and omitted from seller opportunities/quotation terms. All authenticated routes inherit existing no-store handling; existing pickup endpoint rate/attempt/replay protection remains authoritative.

Existing endpoints reused after selecting orderRef.id: `/api/v1/instant-orders/{id}/checkout`, payment/status/refund reads and unpaid cancellation; customer pickup-pass, seller ready/redeem. Validate exact existing checkout route in InstantOrderEndpoints.cs. No second payment or pickup API is created. Default old Instant order lists exclude sourceKind Demand; `/commercial-orders` lists those same underlying direct rows with immutable accepted snapshot.


Seller pricing history acceptance correction: GET /api/v1/seller/commercial/pricing-rules/{id}/revisions?page=1&pageSize=20 returns PageResponse<CommercialPricingRevisionView> (items/page/pageSize/total), sorted revisionNumber descending with stable ID tie-break. Fields: id (immutable pricing revision UUID), ruleId, revisionNumber, isCurrent (current rule pointer at read), slabs, effectiveFromUtc, effectiveUntilUtc, pricesIncludeApplicableTaxes, quoteTtlMinutes, createdAtUtc, serverTimeUtc. No mutation idempotency key, expectedVersion, authorization evidence or customer data is included. Use the existing current rule GET for the latest mutation version. Seller-owned paused rules remain readable; foreign/unknown rules return 404, customer role 403, guest 401; invalid pagination 400. No schema/migration change. This corrects a missing read surface in the earlier 42-route checkpoint, bringing the executable commercial inventory to 43 routes. Correction validated: dedicated immutable/paginated/owner history and existing firm-price tests passed on isolated PostgreSQL; no migration/model change.

Actual mapped route inventory (HTTP acceptance is progressively recorded in VALIDATION.md):

| Method | Route |
|---|---|
| GET | `/api/v1/commercial/capabilities` |
| GET | `/api/v1/commercial/products` |
| GET | `/api/v1/commercial/products/{id:guid}` |
| POST | `/api/v1/me/commercial-demands` |
| GET | `/api/v1/me/commercial-demands` |
| GET | `/api/v1/me/commercial-demands/{id:guid}` |
| PATCH | `/api/v1/me/commercial-demands/{id:guid}` |
| POST | `/api/v1/me/commercial-demands/{id:guid}/publish` |
| POST | `/api/v1/me/commercial-demands/{id:guid}/cancel` |
| POST | `/api/v1/me/commercial-demands/{id:guid}/request-quotes` |
| GET | `/api/v1/me/commercial-demands/{id:guid}/quotations` |
| POST | `/api/v1/me/commercial-demands/{id:guid}/quotations/{quotationId:guid}/select` |
| GET | `/api/v1/me/commercial-quotation-revisions/{id:guid}` |
| GET | `/api/v1/me/commercial-orders` |
| GET | `/api/v1/me/commercial-orders/{id:guid}` |
| GET | `/api/v1/seller/commercial/configuration` |
| GET | `/api/v1/seller/commercial/pricing-rules` |
| GET | `/api/v1/seller/commercial/pricing-rules/{id:guid}` |
| GET | `/api/v1/seller/commercial/pricing-rules/{id:guid}/revisions` |
| PUT | `/api/v1/seller/commercial/pricing-rules/{id:guid}` |
| POST | `/api/v1/seller/commercial/pricing-rules/{id:guid}/revisions` |
| POST | `/api/v1/seller/commercial/pricing-rules/{id:guid}/state` |
| GET | `/api/v1/seller/commercial/availability` |
| PUT | `/api/v1/seller/commercial/availability/{id:guid}` |
| GET | `/api/v1/seller/commercial/opportunities` |
| GET | `/api/v1/seller/commercial/opportunities/{id:guid}` |
| POST | `/api/v1/seller/commercial/opportunities/{id:guid}/quotations` |
| GET | `/api/v1/seller/commercial/quotations` |
| GET | `/api/v1/seller/commercial/quotations/{id:guid}` |
| POST | `/api/v1/seller/commercial/opportunities/{demandId:guid}/quotations/{id:guid}/revisions` |
| POST | `/api/v1/seller/commercial/quotations/{id:guid}/withdraw` |
| GET | `/api/v1/seller/commercial/orders` |
| GET | `/api/v1/seller/commercial/orders/{id:guid}` |
| POST | `/api/v1/seller/commercial/orders/{id:guid}/prepare` |
| GET | `/api/v1/admin/commercial/monitoring` |
| GET | `/api/v1/admin/commercial/demands` |
| GET | `/api/v1/admin/commercial/demands/{id:guid}/activity` |
| GET | `/api/v1/admin/commercial/unfulfilled-reasons` |
| GET | `/api/v1/admin/commercial/configuration` |
| PUT | `/api/v1/admin/commercial/products/{id:guid}` |
| POST | `/api/v1/admin/commercial/products/{id:guid}/state` |
| POST | `/api/v1/admin/commercial/sellers/{id:guid}/activation` |
| POST | `/api/v1/admin/commercial/locations/{id:guid}/verification` |

---
# Backend Sprint 2 proposed API contracts

Prepared 2 December 2026 (Asia/Calcutta). **DESIGN ONLY. Every endpoint marked NEW below is unimplemented.** No runtime DTO/OpenAPI/migration/client is created by this document. Founder implementation approval and decisions S2-D01–28 are required for affected branches. Read the implementation plan for exact schema/locks/files/tests and the decision register for unresolved policies.

Backend actual working tree: `feature/physical-market`, HEAD `0be9194246cba2af923013515b3108023010c3f1`, including uncommitted accepted Sprint 1 fixes. Frontend read-only alignment: `feature/mobile-first-responsive`, HEAD `bc51784ab34a4e844c1b7c2bdd20368f7ba58834`, including combined Sprint 1 acceptance. New commercial URLs must not replace free `/api/v1/discovery/demands` or create a third payment/pickup system.

Trace: DEM-001–048/064, QUO-005–081, INV-012/014–025/032, PAY-001–020/034–038, FUL-001–015, NOT-001–004/016–019/026–034, SEC-001–013/016–024/038, API-001–021; frontend FE-DEM-072–077, FE-API-001–026 and FE-QA-030. Illustrative samosa prices in the request are examples, not seeded/configured business data.

## Common wire contract and authorization profiles

Camel-case JSON; opaque dashed UUID identifiers; string enum names; ISO-8601 UTC instants/offset-aware inputs; responses expose `serverTimeUtc`. New money `*Minor` fields are JSON integers in **paise**, bounded to checked nonnegative `Number.MAX_SAFE_INTEGER` and actual approved provider/DB limits; totals ≥100 paise for existing checkout. The technical JSON bound is not a business transaction-limit approval. Quantities are decimal JSON numbers with at most three decimal places/maximum 1,000,000; versions positive safe JSON integers. Never calculate an authoritative payable/stock value in the browser.

**Quantity semantics must match existing orders:** `quantity` counts the chosen definition's variant/package units; `unit` and `unitQuantity` together define one priced unit. A 1 kg bulk definition with quantity 10 represents 10 kg; a 0.5 kg package with quantity 10 represents ten packages/5 kg and must be shown that way. Different package sizes are not automatically comparable/mappable. Definition/rule/variant/request snapshots must agree on unit/package. Explicit g/ml→kg/litre normalization is allowed only for an approved exact matching definition (normally unitQuantity=1); Piece/Pack remain whole counts. This prevents silently treating 10 packages as 10 kg. Broader normalized catalog/cart work remains Sprint 3.

Existing InstantOrderResponse `unitPrice`/`totalAmount` and InstantPaymentStatus total remain decimal **INR**; existing group/refund `*Minor` remain their current paise numbers. Additive source/preparation fields do not rename/retype legacy properties. Keep semantic `OrderRef:{source:"Demand",id}` even though reused PhonePe result `isInstantOrder:true` identifies the technical direct aggregate; it is not an instruction to label the purchase Instant Buy.

All private reads/writes are no-store. GET has no publication, matching refresh, selection, hold, checkout, cancellation or pass-rotation side effects. Existing general 64 KiB JSON transport budget remains; new bodies/JSON/spec/notes are bounded within it. No secret/pass/OTP/payment checkout URL is logged, put in public links or client persistent storage.

New response DTOs return nullable fields explicitly as null; unknown/unsupported ratings or discounts are omitted because no such current data source exists. PATCH omission means unchanged and explicit null clears only eligible draft fields. Key validation is `^[A-Za-z0-9:_-]{8,100}$`. All comparisons use backend-owned version/clock/snapshot values; client input is never a seller-activation/geo/tax approval.

Authorization profiles apply to **every** catalog row referring to them:

| Profile | Authentication, authorization and ownership | Default limits/errors |
|---|---|---|
| P | Public enabled capability/product-definition read only; no private price/rule/customer data | Bounded existing public throttles; 400 invalid filter/page, 503 feature/area configuration unavailable where applicable |
| C | Current authenticated active Customer; owner from Actor; no client CustomerId. Foreign/missing demand/revision/quote/order/receipt is 404; role/account ineligible 403, guest 401 | Existing customer-auth plus proposed commercial-write DB quotas; 429 bounded abuse; ownership checked again in mutation transaction |
| S | Current Seller owner, active approved retailer/account plus default-disabled commercial activation and required external attestation. Derive SellerId from Actor; foreign rule/window/quote/order 404. Opportunity access revalidates eligible category/location/radius/current request | Existing authenticated limits + successful mutation quota; no competitor prices/rules or customer precise point/address/contact/budget |
| A | Existing Admin with current role/account/MFA; bounded oversight. Activation/location review requires reason/version/evidence reference; price/tax rule amounts cannot be changed by admin | Existing admin rate policy; audit sensitive review/action; no raw KYC/bank/payment/pass data |

Pagination profile **L**: existing `PageResponse<T>{items,page,pageSize,total}`, default page=1/pageSize=20, page 1–100000/pageSize 1–100. Validate enums/allowlisted sorts before SQL. Sort stable by specified business key then UUID. Mutation rows are not paginated; history children may include PageResponse. Customer list totals are source-specific, not a global merged order total.

Idempotency profile **K** for NEW POST/PUT/PATCH commands: request `idempotencyKey` 8–100 safe token characters plus `expectedVersion` on existing mutable resource (0 for initial caller-supplied UUID create). Durable scope `(actor,operation,key)` includes route/resource/canonical payload hash. Identical replay returns same applied entity/revision/order identity with `replayed:true`; current status/version can be newer, reported separately from `appliedVersion`. Changed payload/resource/key scope returns 409 `idempotency_conflict`. Selection additionally has permanent one-demand/quote/order unique bindings. Proposed nonfinancial receipt window 30 days, financial selections retained with financial history; founder confirms retention. No blanket automatic client retry: recover uncertain state first; only deliberately retry the same intent/key, never create a fresh key to evade uncertainty. Existing reused routes retain their existing key/natural-idempotency semantics, not retrofitted K by documentation. Exceptions: C06's converted branch delegates existing natural cancellation without a separately committed commercial success receipt; S15 uses expected order state plus a one-time preparation timestamp because existing InstantOrder has no optimistic version property.

Transaction profiles referenced in each row:

| Code | Database effect / boundary |
|---|---|
| R | Read-only bounded owner/role projection, derives effective time/version status without writing |
| D | Customer command receipt/advisory + demand row; revision/header/audit/job/notification committed together; no stock/order/provider call |
| B | Owner seller command receipt then existing seller lock + rule/window/quote rows; price/config revision/audit/notification together; no order hold |
| V | Admin command receipt then seller/config row lock/version; default-disabled attestation or minimal definition state; no seller price/captured-money edit |
| Q | Selection: existing customer advisory, receipt, seller → demand → chosen quote/window/rule/inventory; one direct order/reservation/selection/snapshot/audit/notifications committed atomically; provider call afterwards |
| O | Existing order command under existing seller/state/payment/refund guards; no nested transaction. Converted-demand cancel delegates to this profile; preparation only timestamps a paid Demand-source order |

Error sets below are endpoint validation references, not optional checks. **E0** always applies: 400 malformed/bounds/enum/page, 401/403 role/account/MFA, 404 foreign/missing, 409 stale_version/idempotency_conflict, 429 rate_limited, 503 feature_unavailable/configuration_unavailable. Add: **ED** request state/location/time/unit; **EP** pricing/tax/window/activation; **EQ** quote version/expiry/withdrawal/safety; **EO** order/conversion/stock/payment window/cancellation policy. Full machine-code mapping is below. Responses use existing ProblemDetails shape with stable `code`/`traceId` and safe field errors; status-code-only ingress/transport failures must still be handled. These NEW codes are proposals, not claims about today's API.

## DTO field specification

| DTO | Required fields and rules | Optional/derived/private fields |
|---|---|---|
| CommercialCapabilities | enabled; supportedProductTypes; supportedRadiusKm `[1,2,5,10]`; pickupAvailable; deliveryAvailable; quoteDefaultTtlMinutes; reservationDefaultMinutes; minimumSelectionSeconds; moneyUnit=`Paise`; serverTimeUtc | Safe unavailable reason(s). Production area/activation absent → fail closed; never expose secrets/config values. Delivery capability false until shared direct delivery exists. |
| CommercialProductView | id (immutable definition revision ID), definitionKey/revision/version, active category, title, unit/unitQuantity, specificationDigest and bounded safe specification | brand, active flag. No seller prices/PII. Exact match only; frontend cannot infer title equality. |
| CommercialDemandDraftRequest | categoryId, description 1–500 chars, quantity/unit/unitQuantity, idempotencyKey; product or custom description; unit/package validated against chosen definition | definitionId/productId/productVariantId, specification object ≤4 KiB allowlisted scalar fields, brandPreference ≤100, actual customer point `{latitude,longitude}` ≤7 decimals with both values/ranges, localityLabel≤100/serviceArea, radiusKm, requiredAtUtc, fulfillmentPreference SellerPickup/FounderDelivery, expectedBudgetMinor, privateInstructions≤1000, notifyWhenAvailable/notifyBeforeExpiry. Minimum draft requires category/description/quantity/unit; location/time/mode may be absent until publish. Owner/timestamps/state/distance/price are not client fields. |
| ReviseCommercialDemandRequest | expectedVersion, idempotencyKey, full replacement draft fields or explicitly named changed fields | PATCH omission leaves unchanged; explicit null clears only a draft-optional field. Server creates a new immutable revision; converted edits forbidden. |
| DemandCommand | expectedVersion, idempotencyKey | cancellation reason≤200; no client state/amount/expiry override |
| QuoteRequestCommand | expectedVersion, idempotencyKey, mode=`Manual` or `RefreshAutomatic` | Manual deadline bounded by server; RefreshAutomatic explicitly appends identical/materially edited request revision and regenerates once; GET never refreshes. Manual request can be recorded once per bounded window. |
| CommercialDemandView | id, version/currentRevisionId/currentRevisionNumber, state, displayStatus, product/spec/quantity/unit/package, created/updated/expires/server UTC, matchingState, supported next actions | Owner-only location/private instructions/budget/preferences; sanitized outcome reasons; manual deadline; optional bound OrderRef/selection summary. Erased private fields return null with privateDataRemovedAtUtc, never an invented value. |
| PricingRuleCreateRequest | id in route, expectedVersion=0, idempotencyKey, owned variantId/locationId, definitionId, fulfillmentMode, initial revision | Definition/variant/category/unit/package compatibility checked server-side; sellerId not client authority |
| PricingRevisionRequest | expectedVersion, idempotencyKey, INR, effectiveFromUtc, unit/unitQuantity, minimum/maximum quantity, quoteTtlMinutes, taxTreatment/configured approved rate, ordered slabs `{minimumInclusive,maximumExclusive?,unitPriceMinor}` | effectiveUntilUtc optional; explicit seller authorization acknowledgment. Published revisions immutable; use a fresh revision, never edit historical terms. Unknown tax is not a selectable price; no automatic tax-rate default. |
| PricingRuleStateCommand | expectedVersion, idempotencyKey, active boolean | Controls new generation only; existing authorized quote honor/withdrawal policy explicit. No mass captured-price edit. |
| PricingRuleView | id/sellerId/location/variant/definition, version, active, current revision ID/number, own authorization/slab/effective/tax/TTL details | Authorized owner only; customer comparison excludes these internal slabs. Old revisions available in bounded own history. |
| AvailabilityWindowRequest/View | route id, expectedVersion (0 create), idempotencyKey, owned locationId/variantId, acceptFrom/UntilUtc, fulfillFrom/UntilUtc, preparationMinutes, capacityQuantity, attestedAtUtc/validUntilUtc, active | View adds version, committed/consumed/remaining commercial capacity as of server time. Exact approved bounds/no overlapping duplicate windows; cannot reduce below committed/consumed work. Actual seller inputs, not inferred hours. |
| SellerOpportunityView | demandId/currentRevisionId/version, safe category/product/spec/full quantity/unit/package, required time, coarse locality/radius, preference, manual deadline, canQuote/reason | No customer identity/contact/address/exact point/budget, competing quote or private instructions. Source-specific opportunity ID is not public demand membership. |
| ManualQuotationRequest | expectedDemandVersion, optional expectedQuotationVersion on revision, idempotencyKey, own variantId/locationId/windowId, offered specification+digest, full requested quantity/unit/package, availableQuantity, authorized gross unit price/tax treatment, preparationMinutes, requestedTtlMinutes | permitted sellerNotes≤500; declared available quantity must cover the full request and fit actual stock/capacity. Client cannot set computed totals/distance/expiry/commission. Explicit manual source; custom offer specification must be reviewed by customer. |
| CommercialQuoteView | quotationId/headerVersion, quotationRevisionId/revision, demandId/demandVersion, source Automatic/Manual, effective state, seller id/displayName/approved display, business pickup location, actual straight-line distanceMetres/basis, actual offered product/variant/spec digest, quantity/unit/package, price breakdown, fulfillment mode, preparationMinutes, issued/expires/server times, termsDigest, selectionEligibility | ratings and discount absent/null unless actual authoritative data exists; no fabricated scores/savings. Eligibility `{canSelect,reasonCodes,checkedAtUtc}` is indicative until transaction; no stock hold. Availability boolean/checked time, not a promised reservation. Current/older revision distinction explicit. No private rule table/competitor context/customer point. |
| CommercialPriceBreakdown | unitPriceGrossMinor; productSubtotalMinor (tax-exclusive base); taxMinor; grossProductMinor (=base+tax); deliveryFeeMinor; paymentChargeMinor; commissionMinor=0; platformFeeMinor=0; totalMinor (=gross+delivery+payment); currency INR; taxTreatment | Rate only if approved/configured, no guessed percentage. Tax-inclusive price is split once, not added twice. Pickup delivery fee=0; no customer gateway surcharge until separately permitted/approved. |
| QuoteComparisonResult | demandId/demandVersion, quotations:PageResponse<CommercialQuoteView>, matchingState, generated/checked/server times, overallOutcome, reasonCodes, availableActions | manual status/deadline, `complete`/incomplete/failure indicator, explicit alternative links to existing discovery. No seller-internal rejection rows or private seller configuration. |
| SelectCommercialQuotationRequest | expectedDemandVersion, expectedQuotationVersion, quotationRevisionId, termsDigest, idempotencyKey | Offered specification acceptance included in termsDigest review. Fulfillment selection must match displayed quote; no client prices/taxes/order state/customerId/sellerId. |
| PrepareCommercialOrderRequest | idempotencyKey, expectedOrderStatus=`Paid` | Seller owner/current paid/refund/activation guards and one-time timestamp under existing seller lock. Do not invent an order Version field that the existing aggregate does not have. |
| CommercialSelectionResult | selectionId, demandId/demandVersion, quotationId/revisionId, OrderRef `{source:"Demand",id}`, accepted immutable breakdown/spec/qty/unit, hold `{expiresAtUtc,status:"PendingPayment"}`, serverTimeUtc, replayed/appliedVersion | Existing checkout/status/detail/refund/pass/ready URLs as authorized action descriptors. No new provider identity or pass created by selection. |
| CommercialOrderView | OrderRef, existing direct order status, own demand/quote provenance and accepted snapshot, required time, preparation/readiness/completion timestamps, fulfillmentPhase, authoritative canCancel/canRequestPickupPass/recovery flags | Existing payment/refund/provider state references without secrets, source-specific list total. Header acquisition stays Converted; UI status derives from this record. |
| AdminDemandView / AdminActivityView | demand/revision/state/current outcome/coarse area/category, created/expiry/converted source reference; bounded quote activity and safe audit IDs/times | Owner ID only for authorized oversight; no plaintext private point/address/instructions/budget in general list. Detailed PII requires separately approved necessary purpose, not a broad list. |
| UnfulfilledDemandSummary | createdFrom/ToUtc, asOfUtc, distinct current unfulfilledDemandCount, category/area/reason buckets, matching incomplete/manual-pending counts | Current state for demands created in period, not historic conversion-rate reconstruction. Reason buckets overlap; no PII/seller competitor price analytics. |
| CommercialActivationCommand | expectedVersion, idempotencyKey, desiredEnabled, reviewedEvidenceReference≤200, reason≤200 | Admin MFA, actual applicable external verification required; attestation is not full KYC implementation. Default disabled. |
| CommercialCoordinateVerificationCommand | expectedVersion, idempotencyKey, currentLocationDigest, reviewedEvidenceReference, reason | Admin attests actual existing coordinates/address; cannot invent a point. Missing pair →409; seller supplies corrected new location through existing profile flow. |
| ProductDefinitionCommand | expectedVersion (0 new immutable row), idempotencyKey, definitionKey/revision, category/title/brand/unit/package/specification; state command only toggles active | Admin curates identity, never seller-authorized unit price. New material specification gets new versioned row ID. |

Budget is proposed advisory comparison information, owner-private; above-budget offers may be shown with a warning and explicit customer choice, never use the budget to fabricate seller pricing or charge without selection. Confirm S2-D28 before implementation. Text validation limits PII/HTML/control characters; SQL uses parameters; custom instructions stay encrypted/private and are not a seller opportunity field.

Quote pickup address/product/seller display is the actual issue-time snapshot, not a promise that current catalog text may replace accepted terms. Server-only location/availability/tax-policy digests are revalidated against source changes; a changed physical pickup or preparation/time commitment requires a fresh quote, not silent reassignment. Tax-policy provenance is audited, not fabricated or exposed as a customer compliance certification. Seller opportunity locality comes from approved coarse area metadata, not a raw customer-entered address label. Existing approved postal-area filtering is not claimed to be a polygon geofence; verified pins determine radius, and direct delivery remains unavailable until its separately approved coverage implementation.

## NEW public and customer endpoint catalog

Each row inherits E0 and the referenced auth, K/L and transaction profiles; these specify validation/errors/ownership/idempotency/pagination for that endpoint in addition to its DTO. **All rows in this section are proposed, not existing.**

| ID | Method / route | Auth; request → response/status | Validation / additional error set | Idempotency / paging | DB transaction and reuse |
|---|---|---|---|---|---|
| P01 | GET `/api/v1/commercial-demand-capabilities` | P; none → CommercialCapabilities 200 | No private config; disabled capabilities returned explicitly | Read only, no paging | R; existing approved-area/feature gate logic reused |
| P02 | GET `/api/v1/commercial-products` | P; category/search≤100/page → PageResponse<CommercialProductView> 200 | Active curated definitions only, valid category/filter | L; sort title/id | R; existing categories/catalog ownership conventions; new exact definition projection |
| P03 | GET `/api/v1/commercial-products/{id}` | P; UUID → CommercialProductView 200 | Active definition or 404 | Read only | R; no pricing/matching side effect |
| C01 | POST `/api/v1/demand-requests` | C; CommercialDemandDraftRequest → CommercialDemandView 201 (replay original identity) | ED; minimum draft fields, current active category/product/definition if supplied | K; no paging | D; draft/revision/receipt only, no generation/stock/payment |
| C02 | GET `/api/v1/demand-requests` | C; state/page → PageResponse<CommercialDemandView> 200 | ED; own requests only | L; created desc/id | R; separate namespace from existing free mine list |
| C03 | GET `/api/v1/demand-requests/{id}` | C; UUID → CommercialDemandView 200 | ED; owner/expiry projection, can-edit/cancel/current source | Read only | R; no background job creation or expiry writes |
| C04 | PATCH `/api/v1/demand-requests/{id}` | C; ReviseCommercialDemandRequest → CommercialDemandView 200 | ED; Draft/Open only, current version; invalidates old quote eligibility by revision | K | D; new immutable revision/audit/job if Open; no hold |
| C05 | POST `/api/v1/demand-requests/{id}/publish` | C; DemandCommand → CommercialDemandView 202 + owned Location URL | ED/EP; actual point, supported radius, future requiredAt, mode, approved area, complete spec/unit | K | D; Open revision + durable generation job/internal event atomically; no provider |
| C06 | POST `/api/v1/demand-requests/{id}/cancel` | C; DemandCommand → CommercialDemandView 200 | ED/EO; unconverted cancel; converted unpaid delegates existing order guard, paid policy conflict | K for new request command; existing order natural semantics retained | D if unconverted; O delegation if converted, never nested D+O transaction or duplicated financial state |
| C07 | POST `/api/v1/demand-requests/{id}/quote-requests` | C; QuoteRequestCommand → CommercialDemandView 202 | ED/EQ; Open/current, bounded explicit Manual or RefreshAutomatic, manual deadline/refresh quota | K | D; manual request event or fresh revision+generation job; not a GET retry |
| C08 | GET `/api/v1/demand-requests/{id}/quotations` | C; page/source/eligibility/sort → QuoteComparisonResult 200 | EQ; owner, allowlisted source/sort. Empty business result 200, matching error/incomplete separately marked | L; default seller displayName/location/id; optional total asc/expiry/distance/source, stable ID tie-break | R; reuse safe seller/catalog projection; no automatic cheapest selection or stock hold |
| C09 | GET `/api/v1/quotation-revisions/{id}` | C; UUID → CommercialQuoteView 200 | EQ; demand owner; older revision Superseded and unselectable | Read only | R; resolves revision-scoped notification safely |
| C10 | POST `/api/v1/quotations/{id}/select` | C; SelectCommercialQuotationRequest → CommercialSelectionResult 200 | EQ/EO; current hash/version/expiry, ≥360 s, stock/full unit/capacity/source/activation/tax/feasibility | K + lifetime unique demand/revision/order; same intent recovers original | Q; **selection includes conversion**. No second independently mutating convert endpoint |
| C11 | GET `/api/v1/demand-requests/{id}/order` | C; UUID → CommercialOrderView 200 | EO; owner; 404 no conversion; recover same binding even expired order | Read only | R; existing InstantOrder identity/status/refund projection, not a new order |
| C12 | GET `/api/v1/me/commercial-demand-orders` | C; order status/page → PageResponse<CommercialOrderView> 200 | EO; customer owner + SourceKind Demand | L; created desc/id | R; existing direct rows; separate source count, no merged-history ordering claim |

## NEW seller endpoint catalog

Seller opportunities omit competing prices and customer PII. All writes derive seller identity, enforce current active/approved/attested commercial eligibility, validate actual owned product/location and use receipt/row locks. Existing seller profile/onboarding remains separate.

Manual opportunity listing/detail/submission requires an explicit live customer manual-request window on the current Open request. Publication starts automatic matching; C07 Manual opens that window. An eligible seller does not need an automatic pricing slab to propose a manual price, but all other eligibility/unit/window/tax/authorization checks remain. No silent unsolicited-bid access to unrelated private drafts.

| ID | Method / route | Auth; request → response/status | Validation / additional error set | Idempotency / paging | DB transaction and reuse |
|---|---|---|---|---|---|
| S01 | GET `/api/v1/seller/commercial-pricing-rules` | S; active/variant/page → PageResponse<PricingRuleView> 200 | EP, own seller only | L; variant/location/id | R; existing catalog/profile ownership reused |
| S02 | GET `/api/v1/seller/commercial-pricing-rules/{id}` | S; revision/page → PricingRuleView + bounded revision history 200 | EP; own rule/revision only | L for history | R; no rule leakage through customer APIs |
| S03 | PUT `/api/v1/seller/commercial-pricing-rules/{id}` | S; PricingRuleCreateRequest → PricingRuleView 201 | EP; new UUID/version0, owned matching variant/location/definition, valid full initial revision | K | B; rule/revision/slabs/receipt/audit atomic, no InstantUnitPrice/campaign-tier change |
| S04 | POST `/api/v1/seller/commercial-pricing-rules/{id}/revisions` | S; PricingRevisionRequest → PricingRuleView 200 | EP; bounds/gap/overlap/effective/authorization/tax; publication makes terms immutable | K | B; append revision/publish guard; no historical quote/amount rewrite |
| S05 | POST `/api/v1/seller/commercial-pricing-rules/{id}/state` | S; PricingRuleStateCommand → PricingRuleView 200 | EP; owner/version; new-generation state only | K | B; audit; explicit existing-quote withdrawal policy retained |
| S06 | GET `/api/v1/seller/commercial-availability` | S; location/variant/time range/page → PageResponse<AvailabilityWindowView> 200 | EP; bounded date range/own rows | L; fulfillFrom/id | R; no fabricated operating hours |
| S07 | PUT `/api/v1/seller/commercial-availability/{id}` | S; AvailabilityWindowRequest → AvailabilityWindowView 201/200 | EP; real dated window/unit/stock-independent capacity, freshness, no overlapping duplicate capacity, cannot lower below held/consumed | K | B; existing seller lock serializes capacity against conversion; no physical stock counter |
| S08 | GET `/api/v1/seller/commercial-demand-opportunities` | S; category/required-time/page → PageResponse<SellerOpportunityView> 200 | EP/ED; eligible actual category/location/radius/window; no pricing slab needed for manual opportunity | L; requiredAt/id | R; new private commercial projection; existing community opportunities unchanged |
| S09 | GET `/api/v1/seller/commercial-demand-opportunities/{id}` | S; UUID → SellerOpportunityView 200 | ED/EP; current eligible request/revision only; forbidden PII omitted | Read only | R; recheck eligibility per read, no durable public customer contact |
| S10 | POST `/api/v1/seller/demand-requests/{id}/quotations` | S; ManualQuotationRequest → own CommercialQuoteView 201 | ED/EP/EQ; current request/manual window, full quantity/exact unit, own variant/spec consent, actual price/tax/window/notes | K | B; immutable quote revision/receipt/audit/customer notification; no order/hold |
| S11 | GET `/api/v1/seller/commercial-quotations/{id}` | S; revision/page → own quote + bounded revision history 200 | EQ; only its seller quote; no competing offers | L for history | R; seller current offer/result state, minimal demand terms |
| S12 | POST `/api/v1/seller/commercial-quotations/{id}/revisions` | S; ManualQuotationRequest + expectedQuotationVersion → own CommercialQuoteView 200 | EQ/EP; Available/current/unconverted only; old revision superseded | K | B; same locks as selection, no mutable old terms |
| S13 | POST `/api/v1/seller/commercial-quotations/{id}/withdraw` | S; DemandCommand (quote version) → own CommercialQuoteView 200 | EQ; Available only, converted conflict | K | B; lifecycle/audit/notice, not order cancellation |
| S14 | GET `/api/v1/seller/commercial-demand-orders` | S; status/required-time/page → PageResponse<CommercialOrderView> 200 | EO; own seller and Demand source; selected request alone is not paid/preparable | L; requiredAt/id | R; same direct order row; new safe source projection |
| S15 | POST `/api/v1/seller/instant-orders/{id}/prepare` | S; PrepareCommercialOrderRequest → existing InstantOrderResponse with additive preparation/source fields 200 | EO; Demand source Paid, expected state, no refund/invalid activation, immutable timestamp on replay | K with natural one-time timestamp/state guard; no paging | O; existing aggregate/lock only, no new InstantOrderStatus value. Legacy InstantBuy preparation expansion stays later scope |

S15 is a **new command on an existing route family**, not an existing route. Its actual implementation must preserve existing ready/redeem preconditions and place source-specific checks behind SourceKind Demand.

## NEW admin endpoint catalog

| ID | Method / route | Auth; request → response/status | Validation / additional error set | Idempotency / paging | DB transaction and reuse |
|---|---|---|---|---|---|
| A01 | GET `/api/v1/admin/commercial-demand-requests` | A; state/category/area/created range/page → PageResponse<AdminDemandView> 200 | ED; ≤30-day range, bounded safe filters/projection | L; created desc/id | R; current acquisition facts, no raw point/contact/budget |
| A02 | GET `/api/v1/admin/commercial-demand-requests/{id}` | A; UUID → AdminDemandView with quote/order summaries 200 | ED/EQ; linked authorized facts, no arbitrary financial action | L for child history | R; audit-linked oversight |
| A03 | GET `/api/v1/admin/commercial-quotation-activity` | A; seller/state/source/date/page → PageResponse<AdminActivityView> 200 | EQ; valid bounded filters; no seller-price edit | L; created desc/id | R; current quote/revision/selection facts |
| A04 | GET `/api/v1/admin/commercial-demand-unfulfilled` | A; createdFrom/To/category/area → UnfulfilledDemandSummary 200 | ED; ≤30-day window/current-latest-revision distinct denominator | Aggregate bounded result, category/area bucket limit100 | R; latest persisted outcomes, not invented historical funnel/PII |
| A05 | GET `/api/v1/admin/commercial-demand-requests/{id}/audit` | A; page → PageResponse<safe audit> 200 | ED; linked entity/version/action/trace only | L; time desc/id | R; reuse AuditLog, no private request-body log |
| A06 | PUT `/api/v1/admin/commercial-products/{id}` | A; ProductDefinitionCommand → CommercialProductView 201 | EP; new immutable spec row/category/unit/digest; no seller-price input | K | V; minimal curated matching identity, no catalog rebuild |
| A07 | POST `/api/v1/admin/commercial-products/{id}/state` | A; state/version/key/reason → CommercialProductView 200 | EP; activation state only; material edit requires new definition revision ID | K | V; safe existing quote eligibility derives current allowed definition state |
| A08 | POST `/api/v1/admin/sellers/{id}/commercial-activation` | A; CommercialActivationCommand → activation status/version/review timestamps 200 | EP; actual approved evidence reference; default disabled, active/approved seller required | K | V; seller row lock/audit, no raw KYC/provider/bank/settlement write |
| A09 | POST `/api/v1/admin/seller-locations/{id}/commercial-verification` | A; CommercialCoordinateVerificationCommand → verification state/digest/version 200 | EP; both actual coordinates present/address digest current; no invented point/update to historic address | K | V; existing seller/location lock and reviewed metadata only |

## EXISTING endpoints to reuse — not newly implemented by Sprint 2

| Existing route | Current request/response and actor | Reuse and compatibility boundary |
|---|---|---|
| POST `/api/v1/instant-orders/{id}/checkout` | Customer owner, existing PhonePeCheckoutResult `{localOrderId,merchantOrderId,state,checkoutUrl?,expiresAtUtc?,amountMinor,currency,isInstantOrder}` | Reuse bound Demand direct ID, exact existing amount/provider mapping/unknown-response recovery; source supplied by authoritative order, not inferred from isInstantOrder UI label. No new payment route/merchant ID. |
| GET `/api/v1/me/instant-orders/{id}` | Customer owner, existing InstantOrderResponse (INR decimals) | Add nullable source/demand/quote/preparation fields, preserve old fields/IDs. Canonical payment/pass actions use this direct ID. |
| GET `/api/v1/me/instant-orders/{id}/payment-status` | Customer owner, existing InstantPaymentStatus | Payment verification/CanRetry authority retained; redirect is not proof. No automatic initiation from read. |
| POST `/api/v1/me/instant-orders/{id}/cancel` | Customer owner; current unpaid-only guard | Reuse same order cancellation; paid policy remains unsupported/review required. No quote withdrawal masquerading as paid cancellation. |
| GET `/api/v1/me/instant-orders/{id}/refunds` | Customer owner, existing InstantRefundResponse array | Original mapping/refund status, paise; no new paid refund entitlement or payout. |
| POST `/api/v1/me/instant-orders/{id}/pickup-pass` | Customer owner, existing FulfillmentPass; ready/paid/attempt/regeneration limits | Explicit secret issuance, not a GET or blindly replayable K command. QR/6-digit secret stays private/no-store/log-free. |
| POST `/api/v1/seller/instant-orders/{id}/ready` and `/redeem` | Seller owner, existing direct readiness/SecretRequest verification | Existing one-time pass/lockout/refund/stock guards, source Demand eligibility added without legacy-source change. Customer cannot self-complete. |
| GET `/api/v1/me/instant-orders`; GET `/api/v1/seller/instant-orders` | Existing owner lists with current PageResponse | Preserve default legacy InstantBuy view; optional explicit source filter/additive source props planned, new commercial list uses same storage. No separate direct inventory/payment authority. |
| GET/POST `/api/v1/me/notifications/...` existing list/unread/read routes | Recipient-owned existing NotificationResponse | Append resource/description mappings for commercial revision IDs, existing dedupe/read/paging. No external-message success claimed. |
| GET `/api/v1/mvp/admin/jobs`; POST `/{id}/retry` | Existing Admin/MFA, expectedRetryCount | Reuse ledger, add allowed commercial terminal/retry stage handling; unsupported stages remain rejected. |
| Existing `/api/v1/discovery/demands/...`, discovery instant/group/seller/category routes and seller profile/catalog/inventory/instant price | Current free-interest/current catalog/ownership contracts | Unchanged; explicit alternative navigation only. Free request does not become commercial order; Group tier and Instant price semantics are not replaced by new slabs. |

Existing reused API error titles/codes are retained unless a separately reviewed additive mapper is implemented; do not assume all today's BusinessException failures already emit the proposed commercial codes below. Actual future OpenAPI/contract tests must reconcile error routing precisely.

## Status, money, expiry and no-quotation unions

| Stored acquisition | Customer display projection | Authority/action |
|---|---|---|
| Draft | Draft / Expired if time elapsed | Owner edit/publish/cancel if current; no quote/stock/payment |
| Open + generation pending/running | AwaitingQuotations | Bounded read polling; no false empty success |
| Open + eligible offers | QuotationsAvailable | Customer independently compares/selects any eligible ID/revision |
| Open + manual window open | ManualQuotationsPending (may coexist with offers) | Explicit request, deadline/server time; response not guaranteed |
| Open + complete no available offer | NoQuotationsAvailable / ManualDeadlineExpired / NoSellerResponse | Typed reasons and explicit next actions below |
| Converted + direct PendingPayment | QuotationSelected before a provider attempt, then PaymentPending from existing checkout state | Same order/checkout intent; original hold expiry; neither means paid |
| Converted + direct Paid | Confirmed or Preparing if preparation timestamp exists | Existing verified payment and seller action, not demand state update |
| Converted + ReadyForPickup/Completed | ReadyForPickup / Completed | Existing pass/readiness/redemption authority |
| Converted + Expired/Cancelled/RefundPending/Refunded | OrderExpired / Cancelled / RefundPending / Refunded | Existing order/payment/refund state; original acquisition remains Converted |
| Expired / Cancelled | Expired / Cancelled | Terminal request; replacement is explicit new intent |

Quote revisions derive Available, Superseded, ConvertedToOrder, Expired, Withdrawn or Invalidated from current header/version/time/request/safety. Revised/Selected are audit events; selected and order conversion commit together. A stale worker cannot extend expiry or make an old revision selectable. Once selected, price/spec is locked; a natural quote clock expiring later does not edit/cancel an already valid paid order. Hold/capture uses its own bounded expiry and current eligibility. No independent demand Preparing/Delivery/Refunded state is persisted.

Phase-specific guards are required: selection checks Available; capture checks the Converted selection/order binding, original accepted amount and valid hold; paid pickup checks existing paid/account/seller/refund/pass safety, not a still-Available quotation or still-open acceptance window. A quote's natural expiry/current price-rule replacement must not disable legitimate paid preparation/readiness hours later. Feature-disable blocks new acquisition/quotation/selection, not owner historical/recovery reads or existing verified payment/refund/paid pickup under their normal controls. This preserves financial obligations without reactivating expired unpaid holds.

Proposed validity default 30 minutes (configurable 10–60); effective quote expiry is the minimum of issue+TTL, demand expiry, authorized rule horizon, seller acceptance window, required time minus actual preparation. Proposed hold is min(selection+10min, effective quote/request/cutoff), no renewal, selectable remaining time ≥360s. Current PhonePe preparation requires 300s plus 30s buffer and rechecks at initiation. UI shows **quote and reservation countdowns separately** using server clock; never extends one on retry or expects a full ten minutes from a nearly expired quote.

| No-quote code | Meaning / permitted next actions |
|---|---|
| NoEligibleNearbySeller | Completed known search; explicit radius/requirements/time edit, manual request if eligible opportunities exist, current Instant/Group discovery alternatives |
| NoMatchingProduct | No compatible definition/owned variant; explicit custom/manual or specification review; no title-only substitute |
| InsufficientStock | Full requested quantity unavailable; edit quantity/new intent, explicit alternatives; no phantom reserved quantity |
| NoAuthorizedPricingSlab | Matching seller/product without approved applicable band; manual request, never assumed Instant/nearest-tier discount |
| SellerClosed | Actual configured acceptance window excludes request; choose feasible time only by explicit customer edit |
| AvailabilityUnconfigured / AvailabilityStale | No current seller capacity/hour attestation; do not label known closed time or fabricate preparation |
| FulfillmentDeadlineUnavailable / CheckoutWindowTooShort | Actual prep/payment cannot fit; extend required time or obtain fresh terms explicitly |
| DeliveryUnavailable / OutsideApprovedArea | Direct delivery unsupported or configured coverage excludes customer; no silent pickup substitution; edit mode only with customer consent |
| ManualQuotationsPending | Manual response window open; show deadline/optional notification, not final no-response |
| ManualDeadlineExpired / NoSellerResponse | Closed manual window with no eligible response; explicit new request/edits/current alternatives |
| CoordinatesRequired / SellerCoordinatesUnverified | Reliable radius cannot be determined; collect actual customer point/verified seller pin, never zero distance |
| TaxConfigurationRequired / CommercialActivationRequired | Seller cannot supply legally/configurably selectable price; no zero-tax/compliance assumption |
| AmountBelowCheckoutMinimum / AmountAboveApprovedLimit | Exact rounded amount cannot use the existing provider minimum/approved maximum; explicit quantity/offer review, no fabricated fee/round-up to make checkout appear valid |
| MatchingFailed / MatchingCapacityExceeded | Infrastructure/exhausted job/bounded search incomplete; show operational retry/recovery state, not definitive no eligible seller |

`overallOutcome` distinguishes HasOffers, MatchingPending, ManualPending, NoAvailableOffers, Expired, Converted, Failed and Incomplete. Reasons are bounded aggregate customer-safe facts; no list of competitor private prices/addresses or internal seller rule failures. `availableActions` is an allowlisted enum with owner-safe route descriptors: EditRadius, EditQuantity, EditSpecification, EditRequiredTime, RequestManual, RefreshAutomatic, NotifyWhenAvailable, ExploreInstantBuy, ExploreGroupBuy, ViewFreeCommunityInterest. Invite/share actions remain optional Sprint 4 capability; do not advertise a functioning referral/attribution/combined-order endpoint now. Admin current-unfulfilled aggregate uses unique request IDs/current revision, not a fabricated historical funnel.

## Error and recovery contract

| HTTP | Proposed machine codes / circumstances | Frontend recovery |
|---|---|---|
| 400 | invalid_quantity, invalid_unit, invalid_package, invalid_specification, invalid_radius, invalid_coordinates, invalid_required_time, invalid_page, invalid_tax_configuration, commercial_product_type_unsupported | Preserve inputs, show safe field errors; no automatic rewrite of quantity/spec/time |
| 401 / 403 | unauthenticated / forbidden, seller_ineligible, commercial_activation_required, mfa_required | Existing auth return/current-role flow; never infer success from login redirect |
| 404 | not_found | Generic foreign/missing private resource; no owner/price/address enumeration |
| 409 | stale_version, idempotency_conflict, demand_not_editable, demand_expired, demand_already_converted, quotation_already_exists, quote_superseded, quote_expired, quote_withdrawn, quote_invalidated, stock_unavailable, capacity_unavailable, checkout_window_too_short, paid_cancellation_policy_required, pricing_overlap, invalid_location_verification | Reread owned resource/original binding. New money/spec requires explicit renewed review; do not silently select another seller or issue another key/order |
| 429 | rate_limited | Bounded Retry-After where available; retain same intent, no new key spam |
| 503 | commercial_unavailable, service_area_unconfigured, delivery_unavailable, provider_unavailable, matching_unavailable | Preserve draft/status; show explicit unavailable/recovery. Unknown provider result requires existing status retrieval, not another charge |

All safe new errors use `{type,title,status,code,traceId,errors?}`. Business outcome reasons above belong in successful comparison responses; not every no seller result is HTTP 503. A network timeout/proxy response is not proof the transaction failed: selection recovery via C11/C03/receipt returns authoritative original order; payment recovery via existing payment-status/checkout state; pass issuance has its separate rotation semantics and must not use generic retry. A committed selection replay can return an expired/paid/completed order identity; it must never create a fresh hold.

## Frontend Sprint 2 handoff and acceptance boundary

The following TypeScript notation is a **wire-shape review aid in this document**, not a created frontend implementation. It makes the financial/selection/status boundary explicit; other DTO fields and nullability follow the field register above.

```typescript
type UUID = string;
type UtcInstant = string; // ISO-8601, server-derived where returned
type Minor = number; // checked safe integer paise; never decimal INR
type AcquisitionState = "Draft" | "Open" | "Converted" | "Expired" | "Cancelled";
type QuoteState = "Available" | "Superseded" | "ConvertedToOrder"
  | "Expired" | "Withdrawn" | "Invalidated";
type MatchingState = "Pending" | "Running" | "Complete" | "Failed" | "Incomplete";
interface PageResponse<T> { items: T[]; page: number; pageSize: number; total: number; }
interface OrderRef { source: "Demand"; id: UUID; }
interface CommercialPriceBreakdown {
  unitPriceGrossMinor: Minor;
  productSubtotalMinor: Minor; // base excluding included tax
  taxMinor: Minor;
  grossProductMinor: Minor; // base + tax
  deliveryFeeMinor: Minor;
  paymentChargeMinor: Minor;
  commissionMinor: 0;
  platformFeeMinor: 0;
  totalMinor: Minor; // gross product + delivery + permitted payment charge
  currency: "INR";
  taxTreatment: "InclusiveSpecified" | "NotApplicable";
  taxRateBps: number | null; // approved configuration only
}
interface SelectionEligibility {
  canSelect: boolean;
  reasonCodes: string[]; // closed reviewed code list from this contract
  checkedAtUtc: UtcInstant;
}
interface CommercialQuoteView {
  quotationId: UUID;
  headerVersion: number;
  quotationRevisionId: UUID;
  revision: number;
  demandId: UUID;
  demandVersion: number;
  source: "Automatic" | "Manual";
  state: QuoteState;
  seller: { id: UUID; displayName: string; approved: boolean };
  sellerLocation: {
    id: UUID; addressLine1: string; addressLine2: string | null;
    area: string; city: string; state: string; postalCode: string;
  };
  product: {
    productId: UUID; variantId: UUID; description: string; variantName: string;
    specification: Record<string, string | number | boolean>;
    specificationDigest: string;
  };
  quantity: number;
  unit: "Kilogram" | "Litre" | "Piece" | "Pack";
  unitQuantity: number;
  price: CommercialPriceBreakdown;
  distanceMetres: number;
  distanceBasis: "CustomerSelectedAndSellerVerifiedCoordinates";
  fulfillmentMode: "SellerPickup"; // direct delivery not executable in Sprint 2
  preparationMinutes: number;
  issuedAtUtc: UtcInstant;
  expiresAtUtc: UtcInstant;
  serverTimeUtc: UtcInstant;
  termsDigest: string;
  selectionEligibility: SelectionEligibility;
  stockAvailability: { available: boolean; availableQuantity: number; checkedAtUtc: UtcInstant };
}
interface QuoteComparisonResult {
  demandId: UUID;
  demandVersion: number;
  quotations: PageResponse<CommercialQuoteView>;
  matchingState: MatchingState;
  overallOutcome: "HasOffers" | "MatchingPending" | "ManualPending"
    | "NoAvailableOffers" | "Expired" | "Converted" | "Failed" | "Incomplete";
  reasonCodes: string[];
  availableActions: string[]; // allowlisted action enum defined above
  manualDeadlineUtc: UtcInstant | null;
  lastMatchedAtUtc: UtcInstant | null;
  serverTimeUtc: UtcInstant;
  complete: boolean;
}
interface SelectCommercialQuotationRequest {
  expectedDemandVersion: number;
  expectedQuotationVersion: number;
  quotationRevisionId: UUID;
  termsDigest: string; // 64 hex chars; reviewed specification/price/mode
  idempotencyKey: string;
}
interface CommercialSelectionResult {
  selectionId: UUID;
  demandId: UUID;
  demandVersion: number;
  quotationId: UUID;
  quotationRevisionId: UUID;
  orderRef: OrderRef;
  acceptedSnapshot: {
    price: CommercialPriceBreakdown;
    specificationDigest: string;
    quantity: number;
    unit: "Kilogram" | "Litre" | "Piece" | "Pack";
    unitQuantity: number;
  };
  hold: { status: "PendingPayment"; expiresAtUtc: UtcInstant };
  serverTimeUtc: UtcInstant;
  replayed: boolean;
  appliedVersion: number;
}
```

These are the proposed names for frontend planning: quote money uses `price:CommercialPriceBreakdown`; selection uses `acceptedSnapshot` and `orderRef`; comparison uses `quotations:PageResponse<CommercialQuoteView>`, not an untyped list. Ratify this contract at founder/frontend freeze; future generated OpenAPI and focused tests must conform or identify a reviewed difference. Action descriptors reference existing owned order operations and never contain pass/payment credentials. Nullable fields are explicit null, not zero/verified/available. No sample seller, coordinate, locality, price, rating or real order is fabricated to populate this planning contract.

Read-only reuse candidates in `D:/Manoj/Group-Buy/Group-Buying Frontend`: `D:/Manoj/Group-Buy/Group-Buying Frontend/src/api.ts`, `D:/Manoj/Group-Buy/Group-Buying Frontend/src/demand/api.ts`, `D:/Manoj/Group-Buy/Group-Buying Frontend/src/demand/create.tsx`, `D:/Manoj/Group-Buy/Group-Buying Frontend/src/demand/pages.tsx`, `D:/Manoj/Group-Buy/Group-Buying Frontend/src/demand/shared.tsx`, current seller catalog/profile/order helpers and current customer payment/pass/history components. They are **not edited by this plan**. Reuse loading/empty/error/auth/owner query patterns, not the semantic claim that free-interest APIs already implement commercial quotes.

Frontend plan should cover: separate commercial draft entry/detail/list; real coordinate/radius/time input; owner-safe query keys with account+request+revision; comparison/source/no-quote/manual-pending states; optional independent sorts; explicit full specification/price/expiry review; one select-and-convert command/key; existing source-aware checkout/result/status/pass flow; seller slab/window/opportunity/manual quote editor; minimal admin activation/location/definition/monitoring. Existing 82-screen baseline can reuse routes/dialogs; no fixed new-screen count is invented here. No complete cart/sharing/KYC/settlement UI implied.

Freeze these contracts jointly before implementation: wire field names/units/package meaning, tax base/gross/fee identity, actual coordinate input, supported physical/pickup scope, state/error unions, effective TTL/minimum checkout time, independent seller selection, default legacy instant list/source filter, direct provider isInstantOrder technical discriminator and new notification resource resolver. Exact future generated OpenAPI/examples remain implementation acceptance artifacts, not present endpoints.

Focused frontend scenarios after authorization: no-autowrite reload/back/auth return, stale/expired quote/revision/terms, stock conflict, two selection clicks/response loss, manual-no-response, package/paise/INR formatting, private cache clearing on logout, Source Demand order tracking, paid readiness and secret handling, current free-interest/Group/Instant compatibility. Full combined regression remains a later mandatory release gate. No test, browser, live payment, real notification, migration or frontend mutation is executed during planning.
