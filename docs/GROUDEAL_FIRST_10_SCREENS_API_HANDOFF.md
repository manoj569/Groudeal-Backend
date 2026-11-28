# Groudeal — first 10 customer screens API handoff

Scope: screens 01–10 only. Backend .NET 10 / EF Core 10. JSON uses camelCase, string enums, ISO-8601 UTC timestamps, UUID strings, JSON numbers for decimal prices/quantities. Currency is INR; prices in these discovery DTOs are rupees per variant unit, not payment minor units. `unitQuantity` describes the package; available/reserved/committed quantities count variant units, not people. No frontend code, live checkout, fee/commission change or production operation is included.

## Readiness and environment

The API implementation supports frontend binding in a normal, migrated, configured nonproduction environment with real eligible data. Production launch is a separate decision. The existing restricted verifier at `127.0.0.1:5028` remains intentionally limited and is not a populated marketplace acceptance environment. Empty verifier results do not prove populated behavior.

- Production database writes, migrations, grants and live payment calls in this task: **zero**.
- `20261128121142_AddCatalogImages` is source-only. Founder approval is required before any production migration. Offline SQL is in `docs/first10-catalog-images.sql`.
- A production object-store implementation of `IImageStore` remains a deployment dependency. The provided `DevelopmentImageStore` works only in Development, with `Media:Enabled=true`, and never in read-only verification. Without media configuration, image fields are null/empty and uploads return 503. No paid provider was selected.
- Temporary `pune-central` / Pune Central / `411001` is supplied verification configuration only; it is **not** approved production delivery coverage. This change creates no service-area configuration.
- Optional approved promotional banners have no existing approval/content model. Home omits this unsupported feature; storefront banners are seller-owned media, not promotions.
- Existing seller-commerce commission defaults were preserved, despite the stated zero-commission business direction. Resolve this discrepancy separately before launch; this task does not change any financial calculation.

## Consolidated API map

All GETs below are public; they require no bearer token. Normal-host global rate limiting and errors apply. GET requests have no body. Existing customer identity may personalize `/group-buys/{id}/deal`; unauthenticated callers receive `participation:null` and an authentication join reason.

| Screen | Method and exact route | Reuse/change | Response |
|---|---|---|---|
| 01 Location | GET `/api/v1/discovery/service-area` | Reused | DiscoveryLocation |
| 02 Home | GET `/api/v1/discovery/home` | Reused; richer nested deal/category fields | DiscoveryHome |
| 02,05,07,08,10 Buy Now | GET `/api/v1/discovery/instant-products` | New missing public listing; existing price/inventory rules | PageResponse&lt;InstantProduct&gt; |
| 02,03 Deals | GET `/api/v1/discovery/deals/trending` | Extended | PageResponse&lt;DealCard&gt; |
| 02,03 Deals | GET `/api/v1/discovery/deals/near-you` | Extended; locality ordering, no invented distances | PageResponse&lt;DealCard&gt; |
| 02,03 Deals | GET `/api/v1/discovery/deals/new` | Extended | PageResponse&lt;DealCard&gt; |
| 04 Detail | GET `/api/v1/group-buys/{id}/deal` | Extended | GroupDealDetail |
| 06 Categories | GET `/api/v1/categories` | Extended metadata | PageResponse&lt;CategoryResponse&gt; |
| 06 Category | GET `/api/v1/categories/{slug}` | Extended metadata | CategoryResponse |
| 07 Category products | GET `/api/v1/categories/{slug}/discovery` | Extended with instant products/filters | CategoryDiscovery |
| 08 Search | GET `/api/v1/discovery/search` | Extended with instant products/sellers | DiscoverySearch |
| 08 Suggestions | GET `/api/v1/discovery/search/suggestions` | Extended with seller suggestions | DiscoverySuggestions |
| 02,07,08 Demands | GET `/api/v1/discovery/demands/popular` | Reused | PageResponse&lt;DemandCard&gt; |
| 02,09 Sellers | GET `/api/v1/sellers` | Existing route extended with location filters | PageResponse&lt;LocalSeller&gt; when filters supplied |
| 10 Storefront | GET `/api/v1/storefronts/{sellerId}` | Extended, old fields retained | SellerStorefront |
| Images | GET `/api/v1/media/{id}` | New | `image/png` bytes; 404 hidden/deleted/missing; 503 provider unavailable |

Existing `/api/v1/group-buys/deals`, `/api/v1/group-buys/{id}`, `/api/v1/products`, `/api/v1/products/{id}`, `/api/v1/sellers/{id}` and `/api/v1/variants/{id}/instant-offer` remain. Use the richer discovery/deal contracts above for approved screen binding. Do not build a second cart, reservation or payment engine.

## Common query, response and error contracts

`PageResponse<T>` is `{ "items": [], "page": 1, "pageSize": 20, "total": 0 }`. Bounds: page 1–100000; pageSize 1–100; defaults 1/20. `total` is the filtered count, not the current page length. Each nested search/category/storefront page is independently counted, using the requested page/pageSize. No cursor or hasMore field is added; compute `page*pageSize < total`. Stable UUID tie-breakers prevent ambiguous ordering. Fetch sections separately for independent pagination controls.

| Parameter | Type/default | Endpoints and semantics |
|---|---|---|
| postalCode | nullable six-digit string, first digit nonzero | All discovery, location-aware sellers and storefront. Never parse as a number. |
| serviceArea | nullable configured identifier, `[a-z0-9-]{1,80}` | Same endpoints; when both PIN and area are supplied, both must match. |
| categoryId | nullable UUID | Discovery filtering includes selected category and its direct children. Category route selects its own slug authoritatively. |
| page/pageSize | integers, 1/20 | Paginated routes; not home/location/suggestions. |
| search | nullable normalized string, 2–100 characters | Instant products, deal rankings, category discovery, storefront and location-filtered sellers. Raw input max 256; Unicode normalized; non-whitespace control characters rejected; whitespace is normalized. |
| minPrice/maxPrice | nullable decimal, 0–10000000, max 2 decimals | Instant/deal lists, category and storefront commerce sections; min <= max. Rupees per variant unit. |
| sort | nullable string | Deal rankings: `trending`, `new`, `near-you`, `name`, `price-asc`, `price-desc`, `ending-soon`. Default is route ranking. Instant products: `name` default; `price-asc`/`price-desc`; other recognized shared sort values fall back to name. Local sellers: `name` only. Storefront metadata products remain name/UUID ordered; use commerce sections for price ordering. |
| sellerId | nullable UUID | Instant/deal discovery. Storefront overrides with route seller ID. |
| inStockOnly | boolean false | Instant products; false returns real priced offers with zero availability and explicit `inStock:false`. |
| q | required normalized string, 2–100 chars | Search/suggestions only. Case-insensitive literal substring matching; suggestions use product/category prefixes where supported. Special characters are parameters, never SQL. |
| limit | integer 1–10, default 8 | Suggestions only. |

Service-area selection is backend authoritative: no configuration => HTTP 503 `service_area_unconfigured`; malformed PIN => 400 `invalid_postal_code`; malformed area => 400 `invalid_service_area`. Valid unsupported input returns 200 `state:"unsupported", supported:false` and empty lists. Multiple configured areas without selection return `selection_required`; store the successful location context and include it in subsequent discovery requests. A single configured area can be selected automatically by the existing resolver.

Errors use existing ProblemDetails: `{ "type":"about:blank", "title":"invalid_price_filter", "status":400, "detail":"Use prices between 0 and 10000000, at most two decimals, with minPrice <= maxPrice.", "instance":"/api/v1/discovery/instant-products", "traceId":"example-trace", "code":"invalid_price_filter" }` (illustrative; type/traceId/instance vary). Validation errors may include `errors` keyed by property. Binding failures use existing 400 conventions. Handle 401/403 for protected media operations, 404 missing/hidden resources, 409 concurrent constraints, 413 oversized media, 415 unsupported media, 429 rate limiting and 503 configuration/verification restrictions. Never display raw SQL/provider errors.

## Screen-specific binding instructions

### 01 — Location selection

**READY FOR FRONTEND BINDING** using the existing service-area API. Query postalCode and/or serviceArea; no authentication or request body. Render displayName from the successful response; null values are meaningful for unsupported/selection-required states. Do not locally invent supported PINs or equate discovery selection with delivery eligibility. Examples: appendix 01.

### 02 — Homepage

**READY FOR FRONTEND BINDING** in a configured normal host. Reuse home for location, discoverable categories, nearYou, trendingDeals, popularDemands and newDeals. Each preview is bounded to six; categories to 20. Load Buy Now and nearby sellers separately with pageSize 6 through instant-products and location-filtered sellers. This avoids an oversized home payload. No approved promotional API exists; omit that optional block. Empty sections are valid and must not trigger demo data. Prices, progress and quantities are server-calculated. Examples: appendix 02 plus 05/09.

### 03 — Group Deals listing

**READY FOR FRONTEND BINDING** using the three existing ranking routes with additive shared filters. `paidQuantity` counts qualifying paid variant units; `reservedQuantity` and `committedQuantity` have different meanings. `availableQuantity` excludes active checkout holds. `minimumQuantity` is the first tier threshold; detail supplies allowed per-order quantity bounds. Savings are nullable when no valid reference comparison exists. Tiers contain real stored quantities/prices. DeliveryAvailable is a coarse configured capability, not approval for a customer address. Use campaign id for detail. Disabled payment/pilot flags intentionally suppress paid-deal discovery. Restricted verification returns empty deals. Examples: appendix 03.

### 04 — Group Deal details

**READY FOR FRONTEND BINDING** with existing detail plus additive productDescription, sellerId, variantId, referenceUnitPrice, minimumQuantity, maximumQuantity and images. Route id is the campaign UUID. Product description differs from campaign description. `canJoin` and `joinUnavailableReason` are authoritative for this response; checkout must still revalidate later. Existing reasons include payments_unavailable, seller_unavailable, deal_closed, capacity_unavailable, already_joined, fulfillment_unavailable and authentication_required. Existing closed-but-public campaigns can be viewed with `canJoin:false`; unpublished/ineligible/missing resources return 404. Compare response serviceArea with the selected context before navigation. Preserve service/membership types and seller-redemption semantics; do not label all types as physical delivery. Actual checkout execution is outside this task. Examples: appendix 04.

### 05 — Buy Now

**READY FOR FRONTEND BINDING** through the new public instant-products listing. One row represents a variant at a deterministic eligible local pickup location. UnitPrice is the stored InstantUnitPrice, never group price or a fabricated discount. Shared available stock subtracts all group commitments and held/paid/ready instant orders. `instantPurchaseEligible` expresses offer/stock eligibility; `checkoutEnabled` reports the separate existing hold-creation switch, not proof that live PhonePe is enabled. Keep checkout unavailable when disabled. Stock is a snapshot; existing checkout locks/revalidates it. No payment call is needed to list products. Examples: appendix 05.

### 06 — Categories

**READY FOR FRONTEND BINDING** through existing categories routes. Catalogue categories may be active without local products/deals. Use home/category discovery's `isDiscoverable` for current local content; do not infer it from `isActive`. Build the hierarchy by parentCategoryId, order by sortOrder/id, navigate by returned slug. Category imageUrl is nullable; no fake image. Existing category seed is unchanged and no data was inserted into production. Examples: appendix 06 and schema.

### 07 — Category products

**READY FOR FRONTEND BINDING** using the extended existing category-discovery route. Response has location, category, locally discoverable subcategories, deals, demands and instantProducts. Pass selected location, search and desired commerce filters; the slug wins over a contradictory categoryId. Empty source pages are valid. Missing/inactive categories return 404. Demand ranking retains its existing popularity semantics; price filters apply to commerce, not demands. Examples: appendix 07.

### 08 — Search and suggestions

**READY FOR FRONTEND BINDING** using existing search and suggestions. Search now adds independent instantProducts/sellers pages while retaining deals, demands, products, categories, noResults and createDemand. Products include hasEligibleDeal/hasInstantOffer; `purchasable` means either eligible kind, not that payments are activated. Suggestion types: category/product/deal/demand/seller; UUID targets and text are backend supplied. Debounce in the UI and handle 429. NoResults is based on filtered totals, not an empty later page. `createDemand` is only a navigation handoff; it never creates data. Its POST route requires authenticated Customer policy and explicit user confirmation, handled outside these screens. Examples: appendix 08.

### 09 — Local Sellers

**READY FOR FRONTEND BINDING** by extending GET sellers with postalCode/serviceArea. Always supply selected location for this screen. Location-filtered responses retain old seller fields and add storefrontPath, categoryIds, logoUrl and bannerUrl; only active approved retailers with active owners and active public pickup locations are returned. Search matches business name. Category filtering uses eligible local catalogue products. No ratings, hours or distance are fabricated. GET sellers without location/category/search retains its legacy catalogue response for compatibility; do not use that global fallback for nearby discovery. Examples: appendix 09.

### 10 — Seller Storefront

**READY FOR FRONTEND BINDING** through the existing storefront route. Preserve products (catalogue metadata/variants) and locations, and bind new instantProducts/deals/categories/logoUrl/bannerUrl/verificationStatus. Seller UUID is the navigation identifier; storefrontPath is `/store/{sellerId}`. Route ownership overrides query sellerId. Only eligible locally visible retailers can be addressed; inactive/unapproved/wholesale/suspended-owner/unsupported-location storefronts return 404. Filter products by search/category; price and stock controls apply to commerce sections. Examples: appendix 10.

## Image management contract

Image URL format is always relative `/api/v1/media/{uuid}`. Resolve against the API origin (or same-origin proxy); never treat it as a storage key. Missing image => null URL / empty gallery. Gallery ordering is sortOrder then UUID; the lowest active slot is primary. Slot 0–9 supports up to ten product images. Replacement creates a fresh UUID and makes the old reference unavailable; deletion is idempotent. Public reads recheck resource visibility.

| Method | Route | Policy/body |
|---|---|---|
| PUT / DELETE | `/api/v1/seller/products/{id}/images/{slot}` | Seller plus product ownership |
| PUT / DELETE | `/api/v1/seller/profile/logo` | Seller plus own approved retail profile |
| PUT / DELETE | `/api/v1/seller/profile/banner` | Seller plus own approved retail profile |
| PUT / DELETE | `/api/v1/admin/categories/{id}/image` | Existing MFA-protected Admin policy |

PUT takes a **raw PNG body**, `Content-Type: image/png`, optional URL-encoded `altText` query (0–200 characters, no controls). Do not send multipart/form-data or an external URL. DELETE has no body and returns 204. PUT returns ImageReference: `{ "id":"00000000-0000-4000-8000-000000000001", "url":"/api/v1/media/00000000-0000-4000-8000-000000000001", "contentType":"image/png", "width":1, "height":1, "byteLength":70, "sortOrder":0, "altText":"Example image" }` (illustrative). No filename/storage key/credentials are returned.

Allowed format is deliberately narrow: noninterlaced 8-bit RGB/RGBA PNG without metadata/animation, <=2 MiB, <=4096 px/side, decoded pixel data <=32 MiB. Export browser uploads into this supported format first. JPEG/WebP/SVG/GIF and metadata-bearing PNG are currently rejected; JPEG/WebP support requires a separately chosen vetted decoder. Signature, chunk structure, CRC, decompression, scanline filters and exact decoded size are validated. No URL fetching, executable formats or database blob storage exists. Request bodies are read with a hard bound even without Content-Length. Generated storage keys prevent path traversal. Database constraints and locks prevent conflicting active slots; blob replacement commits metadata before deleting superseded bytes. Failed physical deletion leaves an unreachable orphan and requires operational cleanup; it cannot resurrect a public image.

## Verification limitations and deployment checklist

The existing ReadOnlyVerification entry point remains Development-only, dedicated verifier-role/TLS-only, loopback-bound, GET-only and read-only-session checked. It maps only its existing safe route allowlist. It uses only DisabledPaymentGateway and registers no media writer, normal Marketplace or background worker. Readiness remains 503. Deal discovery stays empty. Search/category responses in this mode have instantProducts/sellers null where applicable and no purchasable products. New instant/seller/storefront/media endpoints are not mapped by this host. Direct service calls also reject new schema reads in verification mode. Do not expand production grants or weaken this allowlist for UI demonstrations.

Before a normal environment can use media: review/apply the additive migration under separate approval; review runtime SELECT/INSERT/UPDATE on catalog_images under separate approval; select/register persistent production IImageStore and lifecycle/backup policy; enable media only when those dependencies are satisfied. New stock discovery requires existing instant_orders/inventory/campaign tables and appropriate runtime SELECT; the restricted verifier's current permissions do not establish this. Production service-area and PhonePe activation require separate approval and remain unchanged.

Forward integration work: replace demo arrays with the mapped GETs, retain selected location, bind explicit null/unavailable/empty states, use real slugs/UUIDs, keep sections paginated, and use backend flags for navigation. Do not add fake prices, photos, participation counts, seller reviews or delivery coverage. For loading, show skeletons while requests are pending; for 200 empty, show an honest empty state; for 503, show feature unavailable rather than silently falling back to fixtures.

## Automated verification and exact schemas/examples

See `first-10-screens-validation.md` for executed results and changed-file inventory. The following schemas and full JSON examples are generated from the actual DTOs and isolated HTTP tests. Examples are synthetic test records, **not production data**; IDs/PINs/localities must never be copied into configuration or used as an allowlist.

## Contract schemas (generated)

Types below are CLR contract types: Guid = UUID string; Decimal = JSON number (rupees or variant-unit quantity as described above); DateTimeOffset = UTC timestamp; Boolean = JSON boolean; Int32 = integer; String = string. IReadOnlyList is a JSON array. Nullable indicates whether JSON null is valid. PageResponse uses the common items/page/pageSize/total wrapper documented above.

### DiscoveryLocation

| JSON field | C# contract type | Nullable |
|---|---|---|
| state | String | no |
| supported | Boolean | no |
| postalCode | String | yes |
| serviceArea | String | yes |
| displayName | String | yes |

### DiscoveryCategory

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| parentCategoryId | Nullable&lt;Guid&gt; | yes |
| name | String | no |
| slug | String | no |
| description | String | no |
| isDiscoverable | Boolean | no |
| sortOrder | Int32 | no |
| isActive | Boolean | no |
| imageUrl | String | yes |
| type | String | no |

### DiscoveryHome

| JSON field | C# contract type | Nullable |
|---|---|---|
| location | DiscoveryLocation | no |
| categories | IReadOnlyList&lt;DiscoveryCategory&gt; | no |
| nearYou | IReadOnlyList&lt;DealCard&gt; | no |
| trendingDeals | IReadOnlyList&lt;DealCard&gt; | no |
| popularDemands | IReadOnlyList&lt;DemandCard&gt; | no |
| newDeals | IReadOnlyList&lt;DealCard&gt; | no |

### DealCard

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| productId | Guid | no |
| categoryId | Guid | no |
| title | String | no |
| productName | String | no |
| sellerName | String | no |
| effectiveUnitPrice | Decimal | no |
| referenceUnitPrice | Nullable&lt;Decimal&gt; | yes |
| discountPercent | Nullable&lt;Decimal&gt; | yes |
| paidQuantity | Decimal | no |
| minimumQuantity | Decimal | no |
| targetQuantity | Decimal | no |
| nextTierQuantity | Nullable&lt;Decimal&gt; | yes |
| nextTierUnitPrice | Nullable&lt;Decimal&gt; | yes |
| progressPercent | Decimal | no |
| status | CampaignStatus | no |
| publishedAtUtc | DateTimeOffset | no |
| endsAtUtc | DateTimeOffset | no |
| serviceArea | String | no |
| locality | String | no |
| pickupAvailable | Boolean | no |
| deliveryAvailable | Boolean | no |
| sellerId | Guid | no |
| variantId | Guid | no |
| variantName | String | no |
| unit | UnitOfMeasure | no |
| unitQuantity | Decimal | no |
| reservedQuantity | Decimal | no |
| committedQuantity | Decimal | no |
| availableQuantity | Decimal | no |
| startsAtUtc | Nullable&lt;DateTimeOffset&gt; | yes |
| imageUrl | String | yes |
| tiers | IReadOnlyList&lt;GroupDealTier&gt; | yes |
| type | String | no |

### GroupDealDetail

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| type | GroupDealType | no |
| title | String | no |
| description | String | no |
| productId | Guid | no |
| categoryId | Guid | no |
| productName | String | no |
| variantName | String | no |
| unit | UnitOfMeasure | no |
| unitQuantity | Decimal | no |
| seller | GroupDealSeller | no |
| originatingDemandId | Nullable&lt;Guid&gt; | yes |
| demandTitle | String | yes |
| interestedCount | Int32 | no |
| reconfirmedCount | Nullable&lt;Int32&gt; | yes |
| committedMemberCount | Int32 | no |
| paidMemberCount | Int32 | no |
| progress | GroupDealProgress | no |
| tiers | IReadOnlyList&lt;GroupDealTier&gt; | no |
| status | CampaignStatus | no |
| startsAtUtc | DateTimeOffset | no |
| endsAtUtc | DateTimeOffset | no |
| serverTimeUtc | DateTimeOffset | no |
| serviceArea | String | no |
| capacity | Decimal | no |
| availableQuantity | Decimal | no |
| finalUnitPrice | Nullable&lt;Decimal&gt; | yes |
| terms | String | no |
| fulfillmentOptions | IReadOnlyList&lt;OrderFulfillmentMode&gt; | no |
| pickupLocation | PickupResponse | yes |
| cancellation | GroupDealCancellation | no |
| canJoin | Boolean | no |
| joinUnavailableReason | String | yes |
| participation | GroupDealParticipation | yes |
| sellerId | Guid | no |
| variantId | Guid | no |
| productDescription | String | no |
| referenceUnitPrice | Decimal | no |
| minimumQuantity | Decimal | no |
| maximumQuantity | Decimal | no |
| images | IReadOnlyList&lt;ImageReference&gt; | yes |

### GroupDealSeller

| JSON field | C# contract type | Nullable |
|---|---|---|
| displayName | String | no |
| verified | Boolean | no |

### GroupDealParticipation

| JSON field | C# contract type | Nullable |
|---|---|---|
| interested | Boolean | no |
| activeOrderCount | Int32 | no |
| paidOrderCount | Int32 | no |

### GroupDealCancellation

| JSON field | C# contract type | Nullable |
|---|---|---|
| cancellationDeadlineUtc | DateTimeOffset | no |
| cancellationBeforeFinalization | Boolean | no |
| failureBehavior | String | no |
| betterTierBehavior | String | no |

### GroupDealProgress

| JSON field | C# contract type | Nullable |
|---|---|---|
| committedQuantity | Decimal | no |
| currentTier | GroupDealTier | yes |
| nextTier | GroupDealTier | yes |
| quantityNeededForNextTier | Nullable&lt;Decimal&gt; | yes |
| highestTierReached | Boolean | no |

### GroupDealTier

| JSON field | C# contract type | Nullable |
|---|---|---|
| minimumQuantity | Decimal | no |
| unitPrice | Decimal | no |

### InstantProduct

| JSON field | C# contract type | Nullable |
|---|---|---|
| productId | Guid | no |
| variantId | Guid | no |
| categoryId | Guid | no |
| name | String | no |
| description | String | no |
| variantName | String | no |
| unit | UnitOfMeasure | no |
| unitQuantity | Decimal | no |
| sellerId | Guid | no |
| sellerName | String | no |
| sellerLocationId | Guid | no |
| unitPrice | Decimal | no |
| currency | String | no |
| availableQuantity | Decimal | no |
| inStock | Boolean | no |
| pickupAvailable | Boolean | no |
| locationEligible | Boolean | no |
| instantPurchaseEligible | Boolean | no |
| checkoutEnabled | Boolean | no |
| imageUrl | String | yes |

### CategoryResponse

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| parentCategoryId | Nullable&lt;Guid&gt; | yes |
| name | String | no |
| slug | String | no |
| description | String | no |
| sortOrder | Int32 | no |
| isActive | Boolean | no |
| imageUrl | String | yes |

### CategoryDiscovery

| JSON field | C# contract type | Nullable |
|---|---|---|
| location | DiscoveryLocation | no |
| category | DiscoveryCategory | no |
| subcategories | IReadOnlyList&lt;DiscoveryCategory&gt; | no |
| deals | PageResponse&lt;DealCard&gt; | no |
| demands | PageResponse&lt;DemandCard&gt; | no |
| instantProducts | PageResponse&lt;InstantProduct&gt; | yes |

### DiscoverySearch

| JSON field | C# contract type | Nullable |
|---|---|---|
| location | DiscoveryLocation | no |
| query | String | no |
| deals | PageResponse&lt;DealCard&gt; | no |
| demands | PageResponse&lt;DemandCard&gt; | no |
| products | PageResponse&lt;DiscoveryProduct&gt; | no |
| categories | PageResponse&lt;DiscoveryCategory&gt; | no |
| noResults | Boolean | no |
| createDemand | DemandHandoff | yes |
| instantProducts | PageResponse&lt;InstantProduct&gt; | yes |
| sellers | PageResponse&lt;LocalSeller&gt; | yes |

### DiscoveryProduct

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| categoryId | Guid | no |
| name | String | no |
| slug | String | no |
| hasEligibleDeal | Boolean | no |
| hasInstantOffer | Boolean | no |
| imageUrl | String | yes |
| type | String | no |
| purchasable | Boolean | no |

### DemandCard

| JSON field | C# contract type | Nullable |
|---|---|---|
| demandId | Nullable&lt;Guid&gt; | yes |
| productId | Nullable&lt;Guid&gt; | yes |
| categoryId | Nullable&lt;Guid&gt; | yes |
| title | String | no |
| source | String | no |
| serviceArea | String | no |
| locality | String | no |
| interestedCustomers | Int32 | no |
| updatedAtUtc | DateTimeOffset | no |
| type | String | no |
| isFree | Boolean | no |
| guaranteesFulfillment | Boolean | no |

### DemandHandoff

| JSON field | C# contract type | Nullable |
|---|---|---|
| query | String | no |
| createMethod | String | no |
| createRoute | String | no |
| requiresAuthentication | Boolean | no |
| createsAutomatically | Boolean | no |

### DiscoverySuggestions

| JSON field | C# contract type | Nullable |
|---|---|---|
| location | DiscoveryLocation | no |
| query | String | no |
| items | IReadOnlyList&lt;DiscoverySuggestion&gt; | no |

### DiscoverySuggestion

| JSON field | C# contract type | Nullable |
|---|---|---|
| type | String | no |
| id | Guid | no |
| text | String | no |

### LocalSeller

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| businessName | String | no |
| description | String | no |
| verificationStatus | VerificationStatus | no |
| tradeType | SellerTradeType | no |
| storefrontPath | String | no |
| pickupLocations | IReadOnlyList&lt;PickupResponse&gt; | no |
| categoryIds | IReadOnlyList&lt;Guid&gt; | no |
| logoUrl | String | yes |
| bannerUrl | String | yes |
| sellerType | SellerType | no |

### PickupResponse

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| addressLine1 | String | no |
| addressLine2 | String | yes |
| area | String | no |
| city | String | no |
| state | String | no |
| postalCode | String | no |

### SellerStorefront

| JSON field | C# contract type | Nullable |
|---|---|---|
| sellerId | Guid | no |
| businessName | String | no |
| description | String | no |
| locations | IReadOnlyList&lt;StorefrontLocation&gt; | no |
| products | PageResponse&lt;StorefrontProduct&gt; | no |
| verificationStatus | VerificationStatus | no |
| logoUrl | String | yes |
| bannerUrl | String | yes |
| instantProducts | PageResponse&lt;InstantProduct&gt; | yes |
| deals | PageResponse&lt;DealCard&gt; | yes |
| categories | IReadOnlyList&lt;DiscoveryCategory&gt; | yes |

### StorefrontProduct

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| name | String | no |
| description | String | no |
| variants | IReadOnlyList&lt;VariantResponse&gt; | no |
| imageUrl | String | yes |

### StorefrontLocation

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| addressLine1 | String | no |
| addressLine2 | String | yes |
| area | String | no |
| city | String | no |
| state | String | no |
| postalCode | String | no |
| pickupEnabled | Boolean | no |

### VariantResponse

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| sku | String | no |
| variantName | String | no |
| unitOfMeasure | UnitOfMeasure | no |
| unitQuantity | Decimal | no |
| attributesJson | String | no |

### ImageReference

| JSON field | C# contract type | Nullable |
|---|---|---|
| id | Guid | no |
| url | String | no |
| contentType | String | no |
| width | Int32 | no |
| height | Int32 | no |
| byteLength | Int32 | no |
| sortOrder | Int32 | no |
| altText | String | no |

- `UnitOfMeasure`: `Kilogram`, `Litre`, `Piece`, `Pack`
- `CampaignStatus`: `Draft`, `PendingApproval`, `Scheduled`, `Open`, `TargetReached`, `AwaitingSellerConfirmation`, `Confirmed`, `FulfillmentInProgress`, `Completed`, `Expired`, `Cancelled`, `Failed`, `MinimumReached`, `Finalizing`, `Successful`, `Preparing`, `ReadyForFulfillment`
- `SellerTradeType`: `Retailer`, `Wholesaler`
- `SellerType`: `Grocery`, `Fashion`, `Electronics`, `VehicleDealer`, `PropertyDeveloper`, `Other`
- `VerificationStatus`: `Pending`, `Approved`, `Rejected`
- `GroupDealType`: `Product`, `Service`, `Membership`
- `OrderFulfillmentMode`: `SellerPickup`, `FounderDelivery`


## Example 01-location

Illustrative serialized isolated-test response; not a production record.

```json
{
  "state": "supported",
  "supported": true,
  "postalCode": "900014",
  "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
  "displayName": "Synthetic locality"
}
```


## Example 02-home

Illustrative serialized isolated-test response; not a production record.

```json
{
  "location": {
    "state": "supported",
    "supported": true,
    "postalCode": "900014",
    "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
    "displayName": "Synthetic locality"
  },
  "categories": [
    {
      "id": "10000000-0000-0000-0000-000000000001",
      "parentCategoryId": null,
      "name": "Grocery",
      "slug": "grocery",
      "description": "",
      "isDiscoverable": true,
      "sortOrder": 0,
      "isActive": true,
      "imageUrl": null,
      "type": "category"
    },
    {
      "id": "10000000-0000-0000-0000-000000000003",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Rice",
      "slug": "rice",
      "description": "",
      "isDiscoverable": true,
      "sortOrder": 2,
      "isActive": true,
      "imageUrl": null,
      "type": "category"
    }
  ],
  "nearYou": [
    {
      "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
      "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
      "categoryId": "10000000-0000-0000-0000-000000000003",
      "title": "Rice group deal",
      "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "sellerName": "Public Synthetic Shop",
      "effectiveUnitPrice": 80.0,
      "referenceUnitPrice": 100.0,
      "discountPercent": 20.0,
      "paidQuantity": 0.0,
      "minimumQuantity": 10.0,
      "targetQuantity": 100.0,
      "nextTierQuantity": 10.0,
      "nextTierUnitPrice": 80.0,
      "progressPercent": 0,
      "status": "Open",
      "publishedAtUtc": "2026-11-28T14:15:16.180727+00:00",
      "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
      "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "locality": "Synthetic locality",
      "pickupAvailable": true,
      "deliveryAvailable": false,
      "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
      "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
      "variantName": "1 kg",
      "unit": "Kilogram",
      "unitQuantity": 1.0,
      "reservedQuantity": 0.0,
      "committedQuantity": 100.0,
      "availableQuantity": 100.0,
      "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
      "imageUrl": null,
      "tiers": [
        {
          "minimumQuantity": 10.0,
          "unitPrice": 80.0
        },
        {
          "minimumQuantity": 20.0,
          "unitPrice": 60.0
        }
      ],
      "type": "deal"
    }
  ],
  "trendingDeals": [
    {
      "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
      "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
      "categoryId": "10000000-0000-0000-0000-000000000003",
      "title": "Rice group deal",
      "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "sellerName": "Public Synthetic Shop",
      "effectiveUnitPrice": 80.0,
      "referenceUnitPrice": 100.0,
      "discountPercent": 20.0,
      "paidQuantity": 0.0,
      "minimumQuantity": 10.0,
      "targetQuantity": 100.0,
      "nextTierQuantity": 10.0,
      "nextTierUnitPrice": 80.0,
      "progressPercent": 0,
      "status": "Open",
      "publishedAtUtc": "2026-11-28T14:15:16.180727+00:00",
      "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
      "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "locality": "Synthetic locality",
      "pickupAvailable": true,
      "deliveryAvailable": false,
      "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
      "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
      "variantName": "1 kg",
      "unit": "Kilogram",
      "unitQuantity": 1.0,
      "reservedQuantity": 0.0,
      "committedQuantity": 100.0,
      "availableQuantity": 100.0,
      "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
      "imageUrl": null,
      "tiers": [
        {
          "minimumQuantity": 10.0,
          "unitPrice": 80.0
        },
        {
          "minimumQuantity": 20.0,
          "unitPrice": 60.0
        }
      ],
      "type": "deal"
    }
  ],
  "popularDemands": [],
  "newDeals": [
    {
      "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
      "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
      "categoryId": "10000000-0000-0000-0000-000000000003",
      "title": "Rice group deal",
      "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "sellerName": "Public Synthetic Shop",
      "effectiveUnitPrice": 80.0,
      "referenceUnitPrice": 100.0,
      "discountPercent": 20.0,
      "paidQuantity": 0.0,
      "minimumQuantity": 10.0,
      "targetQuantity": 100.0,
      "nextTierQuantity": 10.0,
      "nextTierUnitPrice": 80.0,
      "progressPercent": 0,
      "status": "Open",
      "publishedAtUtc": "2026-11-28T14:15:16.180727+00:00",
      "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
      "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "locality": "Synthetic locality",
      "pickupAvailable": true,
      "deliveryAvailable": false,
      "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
      "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
      "variantName": "1 kg",
      "unit": "Kilogram",
      "unitQuantity": 1.0,
      "reservedQuantity": 0.0,
      "committedQuantity": 100.0,
      "availableQuantity": 100.0,
      "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
      "imageUrl": null,
      "tiers": [
        {
          "minimumQuantity": 10.0,
          "unitPrice": 80.0
        },
        {
          "minimumQuantity": 20.0,
          "unitPrice": 60.0
        }
      ],
      "type": "deal"
    }
  ]
}
```


## Example 03-deals

Illustrative serialized isolated-test response; not a production record.

```json
{
  "items": [
    {
      "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
      "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
      "categoryId": "10000000-0000-0000-0000-000000000003",
      "title": "Rice group deal",
      "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "sellerName": "Public Synthetic Shop",
      "effectiveUnitPrice": 80.0,
      "referenceUnitPrice": 100.0,
      "discountPercent": 20.0,
      "paidQuantity": 0.0,
      "minimumQuantity": 10.0,
      "targetQuantity": 100.0,
      "nextTierQuantity": 10.0,
      "nextTierUnitPrice": 80.0,
      "progressPercent": 0,
      "status": "Open",
      "publishedAtUtc": "2026-11-28T14:15:16.180727+00:00",
      "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
      "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "locality": "Synthetic locality",
      "pickupAvailable": true,
      "deliveryAvailable": false,
      "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
      "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
      "variantName": "1 kg",
      "unit": "Kilogram",
      "unitQuantity": 1.0,
      "reservedQuantity": 0.0,
      "committedQuantity": 100.0,
      "availableQuantity": 100.0,
      "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
      "imageUrl": null,
      "tiers": [
        {
          "minimumQuantity": 10.0,
          "unitPrice": 80.0
        },
        {
          "minimumQuantity": 20.0,
          "unitPrice": 60.0
        }
      ],
      "type": "deal"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


## Example 04-deal-detail

Illustrative serialized isolated-test response; not a production record.

```json
{
  "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
  "type": "Product",
  "title": "Rice group deal",
  "description": "",
  "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
  "categoryId": "10000000-0000-0000-0000-000000000003",
  "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
  "variantName": "1 kg",
  "unit": "Kilogram",
  "unitQuantity": 1.0,
  "seller": {
    "displayName": "Public Synthetic Shop",
    "verified": true
  },
  "originatingDemandId": null,
  "demandTitle": null,
  "interestedCount": 0,
  "reconfirmedCount": null,
  "committedMemberCount": 0,
  "paidMemberCount": 0,
  "progress": {
    "committedQuantity": 0.0,
    "currentTier": null,
    "nextTier": {
      "minimumQuantity": 10.0,
      "unitPrice": 80.0
    },
    "quantityNeededForNextTier": 10.0,
    "highestTierReached": false
  },
  "tiers": [
    {
      "minimumQuantity": 10.0,
      "unitPrice": 80.0
    },
    {
      "minimumQuantity": 20.0,
      "unitPrice": 60.0
    }
  ],
  "status": "Open",
  "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
  "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
  "serverTimeUtc": "2026-11-28T14:15:17.4149551+00:00",
  "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
  "capacity": 100.0,
  "availableQuantity": 100.0,
  "finalUnitPrice": null,
  "terms": "",
  "fulfillmentOptions": [
    "SellerPickup"
  ],
  "pickupLocation": {
    "id": "d0c42e1d-77aa-43b1-9736-dbecc881b79f",
    "addressLine1": "Synthetic public pickup counter",
    "addressLine2": null,
    "area": "Synthetic locality",
    "city": "Synthetic city",
    "state": "",
    "postalCode": "900014"
  },
  "cancellation": {
    "cancellationDeadlineUtc": "2026-11-28T16:15:16.180589+00:00",
    "cancellationBeforeFinalization": true,
    "failureBehavior": "Captured payments are queued for refund if the group fails.",
    "betterTierBehavior": "A lower final tier queues a refund of the price difference."
  },
  "canJoin": false,
  "joinUnavailableReason": "authentication_required",
  "participation": null,
  "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
  "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
  "productDescription": "",
  "referenceUnitPrice": 100.0,
  "minimumQuantity": 1.0,
  "maximumQuantity": 100.0,
  "images": []
}
```


## Example 05-buy-now

Illustrative serialized isolated-test response; not a production record.

```json
{
  "items": [
    {
      "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
      "variantId": "ab354c72-1a25-4e9e-aec5-d3fc93e478b6",
      "categoryId": "10000000-0000-0000-0000-000000000003",
      "name": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
      "description": "",
      "variantName": "1 kg",
      "unit": "Kilogram",
      "unitQuantity": 1.0,
      "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
      "sellerName": "Public Synthetic Shop",
      "sellerLocationId": "d0c42e1d-77aa-43b1-9736-dbecc881b79f",
      "unitPrice": 19.5,
      "currency": "INR",
      "availableQuantity": 12.0,
      "inStock": true,
      "pickupAvailable": true,
      "locationEligible": true,
      "instantPurchaseEligible": true,
      "checkoutEnabled": false,
      "imageUrl": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


## Example 06-categories

Illustrative serialized isolated-test response; not a production record.

```json
{
  "items": [
    {
      "id": "10000000-0000-0000-0000-000000000001",
      "parentCategoryId": null,
      "name": "Grocery",
      "slug": "grocery",
      "description": "",
      "sortOrder": 0,
      "isActive": true,
      "imageUrl": null
    },
    {
      "id": "10000000-0000-0000-0000-000000000002",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Wheat & Flour",
      "slug": "wheat-flour",
      "description": "",
      "sortOrder": 1,
      "isActive": true,
      "imageUrl": null
    },
    {
      "id": "10000000-0000-0000-0000-000000000003",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Rice",
      "slug": "rice",
      "description": "",
      "sortOrder": 2,
      "isActive": true,
      "imageUrl": null
    },
    {
      "id": "10000000-0000-0000-0000-000000000004",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Dal & Pulses",
      "slug": "dal-pulses",
      "description": "",
      "sortOrder": 3,
      "isActive": true,
      "imageUrl": null
    },
    {
      "id": "10000000-0000-0000-0000-000000000005",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Cooking Oil",
      "slug": "cooking-oil",
      "description": "",
      "sortOrder": 4,
      "isActive": true,
      "imageUrl": null
    },
    {
      "id": "10000000-0000-0000-0000-000000000006",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Sugar & Salt",
      "slug": "sugar-salt",
      "description": "",
      "sortOrder": 5,
      "isActive": true,
      "imageUrl": null
    },
    {
      "id": "10000000-0000-0000-0000-000000000007",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Daily Essentials",
      "slug": "daily-essentials",
      "description": "",
      "sortOrder": 6,
      "isActive": true,
      "imageUrl": null
    }
  ],
  "page": 1,
  "pageSize": 10,
  "total": 7
}
```


## Example 07-category

Illustrative serialized isolated-test response; not a production record.

```json
{
  "location": {
    "state": "supported",
    "supported": true,
    "postalCode": "900014",
    "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
    "displayName": "Synthetic locality"
  },
  "category": {
    "id": "10000000-0000-0000-0000-000000000003",
    "parentCategoryId": "10000000-0000-0000-0000-000000000001",
    "name": "Rice",
    "slug": "rice",
    "description": "",
    "isDiscoverable": true,
    "sortOrder": 2,
    "isActive": true,
    "imageUrl": null,
    "type": "category"
  },
  "subcategories": [],
  "deals": {
    "items": [
      {
        "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
        "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "categoryId": "10000000-0000-0000-0000-000000000003",
        "title": "Rice group deal",
        "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "sellerName": "Public Synthetic Shop",
        "effectiveUnitPrice": 80.0,
        "referenceUnitPrice": 100.0,
        "discountPercent": 20.0,
        "paidQuantity": 0.0,
        "minimumQuantity": 10.0,
        "targetQuantity": 100.0,
        "nextTierQuantity": 10.0,
        "nextTierUnitPrice": 80.0,
        "progressPercent": 0,
        "status": "Open",
        "publishedAtUtc": "2026-11-28T14:15:16.180727+00:00",
        "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
        "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "locality": "Synthetic locality",
        "pickupAvailable": true,
        "deliveryAvailable": false,
        "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
        "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
        "variantName": "1 kg",
        "unit": "Kilogram",
        "unitQuantity": 1.0,
        "reservedQuantity": 0.0,
        "committedQuantity": 100.0,
        "availableQuantity": 100.0,
        "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
        "imageUrl": null,
        "tiers": [
          {
            "minimumQuantity": 10.0,
            "unitPrice": 80.0
          },
          {
            "minimumQuantity": 20.0,
            "unitPrice": 60.0
          }
        ],
        "type": "deal"
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "demands": {
    "items": [],
    "page": 1,
    "pageSize": 20,
    "total": 0
  },
  "instantProducts": {
    "items": [
      {
        "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "variantId": "ab354c72-1a25-4e9e-aec5-d3fc93e478b6",
        "categoryId": "10000000-0000-0000-0000-000000000003",
        "name": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "description": "",
        "variantName": "1 kg",
        "unit": "Kilogram",
        "unitQuantity": 1.0,
        "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
        "sellerName": "Public Synthetic Shop",
        "sellerLocationId": "d0c42e1d-77aa-43b1-9736-dbecc881b79f",
        "unitPrice": 19.5,
        "currency": "INR",
        "availableQuantity": 12.0,
        "inStock": true,
        "pickupAvailable": true,
        "locationEligible": true,
        "instantPurchaseEligible": true,
        "checkoutEnabled": false,
        "imageUrl": null
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  }
}
```


## Example 08-search

Illustrative serialized isolated-test response; not a production record.

```json
{
  "location": {
    "state": "supported",
    "supported": true,
    "postalCode": "900014",
    "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
    "displayName": "Synthetic locality"
  },
  "query": "rice",
  "deals": {
    "items": [
      {
        "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
        "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "categoryId": "10000000-0000-0000-0000-000000000003",
        "title": "Rice group deal",
        "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "sellerName": "Public Synthetic Shop",
        "effectiveUnitPrice": 80.0,
        "referenceUnitPrice": 100.0,
        "discountPercent": 20.0,
        "paidQuantity": 0.0,
        "minimumQuantity": 10.0,
        "targetQuantity": 100.0,
        "nextTierQuantity": 10.0,
        "nextTierUnitPrice": 80.0,
        "progressPercent": 0,
        "status": "Open",
        "publishedAtUtc": "2026-11-28T14:15:16.180727+00:00",
        "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
        "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "locality": "Synthetic locality",
        "pickupAvailable": true,
        "deliveryAvailable": false,
        "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
        "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
        "variantName": "1 kg",
        "unit": "Kilogram",
        "unitQuantity": 1.0,
        "reservedQuantity": 0.0,
        "committedQuantity": 100.0,
        "availableQuantity": 100.0,
        "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
        "imageUrl": null,
        "tiers": [
          {
            "minimumQuantity": 10.0,
            "unitPrice": 80.0
          },
          {
            "minimumQuantity": 20.0,
            "unitPrice": 60.0
          }
        ],
        "type": "deal"
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "demands": {
    "items": [],
    "page": 1,
    "pageSize": 20,
    "total": 0
  },
  "products": {
    "items": [
      {
        "id": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "categoryId": "10000000-0000-0000-0000-000000000003",
        "name": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "slug": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "hasEligibleDeal": true,
        "hasInstantOffer": true,
        "imageUrl": null,
        "type": "product",
        "purchasable": true
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "categories": {
    "items": [
      {
        "id": "10000000-0000-0000-0000-000000000003",
        "parentCategoryId": "10000000-0000-0000-0000-000000000001",
        "name": "Rice",
        "slug": "rice",
        "description": "",
        "isDiscoverable": true,
        "sortOrder": 2,
        "isActive": true,
        "imageUrl": null,
        "type": "category"
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "noResults": false,
  "createDemand": null,
  "instantProducts": {
    "items": [
      {
        "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "variantId": "ab354c72-1a25-4e9e-aec5-d3fc93e478b6",
        "categoryId": "10000000-0000-0000-0000-000000000003",
        "name": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "description": "",
        "variantName": "1 kg",
        "unit": "Kilogram",
        "unitQuantity": 1.0,
        "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
        "sellerName": "Public Synthetic Shop",
        "sellerLocationId": "d0c42e1d-77aa-43b1-9736-dbecc881b79f",
        "unitPrice": 19.5,
        "currency": "INR",
        "availableQuantity": 12.0,
        "inStock": true,
        "pickupAvailable": true,
        "locationEligible": true,
        "instantPurchaseEligible": true,
        "checkoutEnabled": false,
        "imageUrl": null
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "sellers": {
    "items": [],
    "page": 1,
    "pageSize": 20,
    "total": 0
  }
}
```


## Example 08-suggestions

Illustrative serialized isolated-test response; not a production record.

```json
{
  "location": {
    "state": "supported",
    "supported": true,
    "postalCode": "900014",
    "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
    "displayName": "Synthetic locality"
  },
  "query": "ri",
  "items": [
    {
      "type": "category",
      "id": "10000000-0000-0000-0000-000000000003",
      "text": "Rice"
    },
    {
      "type": "deal",
      "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
      "text": "Rice group deal"
    },
    {
      "type": "product",
      "id": "6de2f03b-5125-4f81-ab78-059b9b695463",
      "text": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0"
    }
  ]
}
```


## Example 09-sellers

Illustrative serialized isolated-test response; not a production record.

```json
{
  "items": [
    {
      "id": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
      "businessName": "Public Synthetic Shop",
      "description": "Synthetic public grocery storefront",
      "verificationStatus": "Approved",
      "tradeType": "Retailer",
      "storefrontPath": "/store/6d492319-5d85-43b8-9f67-768e9f4c3c23",
      "pickupLocations": [
        {
          "id": "d0c42e1d-77aa-43b1-9736-dbecc881b79f",
          "addressLine1": "Synthetic public pickup counter",
          "addressLine2": null,
          "area": "Synthetic locality",
          "city": "Synthetic city",
          "state": "",
          "postalCode": "900014"
        }
      ],
      "categoryIds": [
        "10000000-0000-0000-0000-000000000003"
      ],
      "logoUrl": null,
      "bannerUrl": null,
      "sellerType": "Grocery"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


## Example 10-storefront

Illustrative serialized isolated-test response; not a production record.

```json
{
  "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
  "businessName": "Public Synthetic Shop",
  "description": "Synthetic public grocery storefront",
  "locations": [
    {
      "id": "d0c42e1d-77aa-43b1-9736-dbecc881b79f",
      "addressLine1": "Synthetic public pickup counter",
      "addressLine2": null,
      "area": "Synthetic locality",
      "city": "Synthetic city",
      "state": "",
      "postalCode": "900014",
      "pickupEnabled": true
    }
  ],
  "products": {
    "items": [
      {
        "id": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "name": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "description": "",
        "variants": [
          {
            "id": "96086dd5-1cab-4244-aa10-985ecd29e194",
            "sku": "5bf3cf97a20a497e82d55b5c220c0a7e",
            "variantName": "1 kg",
            "unitOfMeasure": "Kilogram",
            "unitQuantity": 1.0,
            "attributesJson": "{}"
          },
          {
            "id": "ab354c72-1a25-4e9e-aec5-d3fc93e478b6",
            "sku": "7e98278805fc42659b4165cfb746ce68",
            "variantName": "1 kg",
            "unitOfMeasure": "Kilogram",
            "unitQuantity": 1.0,
            "attributesJson": "{}"
          }
        ],
        "imageUrl": null
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "verificationStatus": "Approved",
  "logoUrl": null,
  "bannerUrl": null,
  "instantProducts": {
    "items": [
      {
        "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "variantId": "ab354c72-1a25-4e9e-aec5-d3fc93e478b6",
        "categoryId": "10000000-0000-0000-0000-000000000003",
        "name": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "description": "",
        "variantName": "1 kg",
        "unit": "Kilogram",
        "unitQuantity": 1.0,
        "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
        "sellerName": "Public Synthetic Shop",
        "sellerLocationId": "d0c42e1d-77aa-43b1-9736-dbecc881b79f",
        "unitPrice": 19.5,
        "currency": "INR",
        "availableQuantity": 12.0,
        "inStock": true,
        "pickupAvailable": true,
        "locationEligible": true,
        "instantPurchaseEligible": true,
        "checkoutEnabled": false,
        "imageUrl": null
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "deals": {
    "items": [
      {
        "id": "6eef9b73-9164-4522-8cd9-b66309abe468",
        "productId": "6de2f03b-5125-4f81-ab78-059b9b695463",
        "categoryId": "10000000-0000-0000-0000-000000000003",
        "title": "Rice group deal",
        "productName": "Rice synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "sellerName": "Public Synthetic Shop",
        "effectiveUnitPrice": 80.0,
        "referenceUnitPrice": 100.0,
        "discountPercent": 20.0,
        "paidQuantity": 0.0,
        "minimumQuantity": 10.0,
        "targetQuantity": 100.0,
        "nextTierQuantity": 10.0,
        "nextTierUnitPrice": 80.0,
        "progressPercent": 0,
        "status": "Open",
        "publishedAtUtc": "2026-11-28T14:15:16.180727+00:00",
        "endsAtUtc": "2026-11-28T16:15:16.180589+00:00",
        "serviceArea": "synthetic-ebb26923698e4ae9bfa2348e073cd7b0",
        "locality": "Synthetic locality",
        "pickupAvailable": true,
        "deliveryAvailable": false,
        "sellerId": "6d492319-5d85-43b8-9f67-768e9f4c3c23",
        "variantId": "96086dd5-1cab-4244-aa10-985ecd29e194",
        "variantName": "1 kg",
        "unit": "Kilogram",
        "unitQuantity": 1.0,
        "reservedQuantity": 0.0,
        "committedQuantity": 100.0,
        "availableQuantity": 100.0,
        "startsAtUtc": "2026-11-28T12:15:16.180585+00:00",
        "imageUrl": null,
        "tiers": [
          {
            "minimumQuantity": 10.0,
            "unitPrice": 80.0
          },
          {
            "minimumQuantity": 20.0,
            "unitPrice": 60.0
          }
        ],
        "type": "deal"
      }
    ],
    "page": 1,
    "pageSize": 20,
    "total": 1
  },
  "categories": [
    {
      "id": "10000000-0000-0000-0000-000000000003",
      "parentCategoryId": "10000000-0000-0000-0000-000000000001",
      "name": "Rice",
      "slug": "rice",
      "description": "",
      "isDiscoverable": true,
      "sortOrder": 2,
      "isActive": true,
      "imageUrl": null,
      "type": "category"
    }
  ]
}
```
