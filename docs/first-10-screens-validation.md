# First 10 screens — implementation and verification report

Date: 2026-11-28. Branch: `feature/physical-market`. Read with `first-10-screens-audit.md` and `GROUDEAL_FIRST_10_SCREENS_API_HANDOFF.md`.

## Existing functionality reused

Service-area resolution/configuration, public category catalogue and hierarchy, demand discovery/membership/explicit creation, seller classification and approval, product/variant catalogue, campaign pricing tiers/progress, inventory commitments, instant pricing/orders, group detail and checkout eligibility, authentication/token revocation/Admin MFA, rate policies, ProblemDetails, PhonePe checkout/status/webhook/refund/reconciliation, notifications and fulfillment remain the existing systems. No parallel order/payment/inventory/catalogue was introduced. Existing monetary values and commission defaults were not changed.

## Extensions and additions

Discovery gains variant/seller identifiers, unit data, actual capacity/tier/image fields and database-side price/search/sort filters. Search/category responses add instant offers; search adds sellers. Existing sellers and storefront routes gain location-based discovery using shared eligibility. Storefront preserves its old fields. Product/category responses add media metadata. Public catalogue visibility now rejects suspended owners and inactive category parents; legacy seller reads reject missing active pickup locations. Product gallery loading is batched rather than per result.

The new public API is GET `/api/v1/discovery/instant-products`. Media adds a metadata-only entity/table, constrained slots, secure PNG validation, IImageStore with fail-closed development implementation, authenticated seller/admin mutation endpoints and public visibility-checked media reads. The shared free-stock query is extracted with the same arithmetic as the existing authoritative checks; no financial transition was changed. Discovery now recognizes already-configured PhonePe group availability without activating payments.

## Screen matrix

| Screen | Existing capability | Added capability | Binding readiness | Deployment/verification dependencies | Executed coverage |
|---|---|---|---|---|---|
| 01 Location | Configured area/PIN resolution | None needed | READY FOR FRONTEND BINDING | Approved environment service-area configuration; no new production area | Discovery service-area validation and missing-configuration cases |
| 02 Home | Location/category/deal/demand previews | Richer cards, separate instant/seller feeds | READY FOR FRONTEND BINDING | Real eligible data; optional promotions omitted | Existing bounded home SQL/plan and paid-ranking cases |
| 03 Group listings | Three discovery rankings | Search/price/sort, IDs/units/capacity/tiers/images | READY FOR FRONTEND BINDING | Paid-deal flags; restricted verifier stays empty | First10 deal cards/filters and existing paid-progress/ranking cases |
| 04 Deal detail | Pricing/progress/fulfillment/join eligibility | Product description, IDs, reference price, bounds, gallery | READY FOR FRONTEND BINDING | Normal host; no live checkout exercised | First10 deal-detail identifiers, price, bounds and gallery contract |
| 05 Buy Now | Instant pricing/shared inventory/order rules | Public bounded instant offer listing | READY FOR FRONTEND BINDING | Existing instant schema/SELECT permissions; checkout activation independent | First10 stock/filters plus PhonePe instant payment/refund reconciliation |
| 06 Categories | Catalogue/slugs/hierarchy | Sort/active/image metadata | READY FOR FRONTEND BINDING | Images optional; no production seed | Category metadata/children and authenticated category-image API cases |
| 07 Category products | Category/deals/demands | Instant products/shared commerce filters | READY FOR FRONTEND BINDING | Normal migrated environment | First10 populated category/instant-product consistency |
| 08 Search | Product/category/deal/demand/suggestions | Instant offers/local sellers and offer flags | READY FOR FRONTEND BINDING | New nested fields intentionally unavailable in restricted verifier | Literal-special-character search, suggestions, explicit demand and populated search |
| 09 Local sellers | Approved retailer registry | Local pickup, search/category, media/navigation | READY FOR FRONTEND BINDING | Always supply selected location; no invented reviews/distances | First10 populated seller listing and shared seller eligibility via storefront |
| 10 Storefront | Existing seller catalogue/variants/locations | Owner/local eligibility, commerce pages/categories/media | READY FOR FRONTEND BINDING | Normal host; production image provider still required for uploads | First10 populated storefront and unavailable-resource/owner cases |

These statuses describe code/contract readiness in a normal configured isolated environment, not populated production acceptance or production launch. The currently restricted verifier is PARTIALLY READY for the combined experience: its existing safe discovery GETs remain available, paid deals stay empty, and new-table endpoints are BLOCKED pending separately approved schema/permissions/host changes. Never weaken verifier safeguards to remove this limitation.

## Database review and deployment/rollback

New migration: `20261128121142_AddCatalogImages`. It creates only `catalog_images`; no existing table/column is dropped or renamed and no existing data/seed is changed. Fields include owning seller/product/category identifiers, kind/slot, generated storage key, alt text, dimensions/byte length, active flag and timestamps. Foreign keys restrict deletion and enforce composite seller/product ownership. Checks constrain owner combinations, supported kinds, slot/dimension/byte ranges. Unique indexes support generated keys and one active image per product slot, seller logo/banner or category. The composite owner index supports FK lookups. No speculative catalogue index was added.

`docs/first10-catalog-images.sql` is generated offline from the preceding PhonePe checkout-state migration and reviewed to create the new table, its indexes/constraints and migration-history entry only. No production connection was opened. Migration execution is pending explicit founder approval. The normal runtime role will require separately reviewed image metadata permissions; production grants were not changed. Existing verifier permissions are not expanded and no production migrator credentials were used.

Deployment order: retain backup/recovery evidence; approve migration and runtime permission changes separately; apply through the existing deployment process; register an approved persistent production IImageStore; then enable media. Discovery can return null images while media remains disabled. Development blobs are held under the API content root `.local/catalog-media`; this directory is ignored and is not durable production storage. Metadata survives restart but media availability depends on the chosen provider lifecycle. Failed blob cleanup logs a bounded error type; reconcile unreachable files under an approved provider retention policy.

Rollback normally disables media and rolls back the application while retaining the additive table/data. The migration is deliberately forward-only: Down throws before any reverse operations, preserving image metadata and preventing a downgrade from partially removing newer schema before reaching older forward-only guards. Retain metadata/blob backups; any exceptional schema rollback requires a separately reviewed manual plan and explicit approval.

## Test evidence

The initial attempt `.local/first10-bb1f2caf774a4275b9eca30ed319f4fc` passed restore/build/248 unit tests, then exposed an EF constructor-projection translation failure and was interrupted during a long host pause. It is not claimed as passing. Only its verified owned test runner/testhost were stopped; its harness stopped the owned fresh PostgreSQL cluster and verified zero remaining owned PostgreSQL/TLS/API processes.

After using an EF-translatable member projection, `.local/first10-fd61cf0c4a744c778d4e220b5cd59c75` passed restore/build (zero warnings/errors), 6 focused unit tests, all 248 unit tests and all 15 new PostgreSQL cases. No model change remained beyond the generated migration; final diff/scan/cleanup completed. Extra HTTP upload/storage safety tests and bounded product-gallery batching were subsequently added, requiring the final regression run recorded below.

The broader run `.local/first10-fc388f5f380a40f28cc63f0c1f1e0b51` passed 100 of 101 PostgreSQL cases; the sole failure proved that a downgrade could partially remove later migrations before encountering an older forward-only guard. The new migration now refuses Down immediately, preserving the unchanged existing upgrade/data-preservation assertion. That failed run completed cleanup and is not claimed green. Final evidence directory: `.local/first10-556d8c1b7e29453db06f30de1ab5c095`; results are recorded below.

The harness is a task-scoped adaptation of existing `scripts/verify-module7-readiness.ps1`, saved as ignored `.local/first10-gate.ps1`. It uses existing PostgreSQL 17 binaries, fresh GUID data directory/password, a free loopback port excluding 55432, a fresh generated test database, scoped temporary environment and owned-process cleanup. The fixture rejects nonloopback/protected endpoints. It never uses the production verifier, Neon connection, protected container/volume/network/database or protected roles. It runs full unit tests and a PostgreSQL regression selection for discovery, first-10 screens, Module 5, Module 7 and PhonePe instant/group payment/refund behavior. Test failures do not weaken assertions or production guards. No real payment/refund request is initiated.

### Final verified results

The corrected broader run `.local/first10-556d8c1b7e29453db06f30de1ab5c095` passed **125/125 PostgreSQL tests** in 7.0444 minutes, including the unchanged historical upgrade/data-preservation assertion, existing discovery/Module 5/Module 7 tests and 24 explicitly selected PhonePe instant-payment, instant-refund and group-payment reconciliation scenarios. No cases failed or were skipped. EF and owned-process cleanup passed.

Final provider review then hardened failed create-new writes so a duplicate key cannot delete an existing blob, and made concurrent/missing-file reads return unavailable rather than an IO failure. These provider-only changes were tested with a focused preservation test and a complete final build/unit/screen-API rerun using `.local/first10-final-media.ps1`.

Final-source evidence: `.local/first10-416ff844894b41b89c811fece6fc7104`.

| Check | Result |
|---|---|
| dotnet restore | Passed |
| dotnet build | Passed; 0 warnings, 0 errors |
| Focused image/storage unit tests | 9/9 passed |
| Complete unit suite | 251/251 passed |
| Broad PostgreSQL regression selection | 125/125 passed before the final provider-only hardening |
| Final first-10-screen/API PostgreSQL rerun | 16/16 passed after provider hardening; these overlap the broad selection, not 16 additional unique cases |
| Final integration runtime | 49.8741 seconds |
| EF pending-model changes | None beyond the generated migration |
| Diff whitespace validation | Passed |
| Secret scan across all 38 changed/added files | Zero findings |
| Production-connection scan | One preexisting verifier hostname allowlist retained; zero newly introduced production connection strings/endpoints |
| Owned fixture cleanup | PostgreSQL PID absent, zero new TLS PostgreSQL PID files, zero new backend API processes; temporary sleep guard released; zero remaining test media files |

The full integration suite was not executed; only the stated 125-case regression selection and 16-case final rerun were executed. No selected tests were skipped. All databases and payment inputs were isolated/synthetic. No result is inferred from empty production/verifier data. Final DTO schemas and all 11 response examples were regenerated by the final successful HTTP export test. Two leftover 70-byte PNGs from the interrupted attempt were identified by exact synthetic fixture content and validated backend-local paths, then removed individually; no unrelated files were deleted.

Final decision: **CONDITIONAL GO FOR FRONTEND INTEGRATION** in a normal migrated/configured nonproduction environment. The limited existing verifier is not a replacement for that environment. Production schema/grants, persistent media provider, approved areas/data and financial-policy approval remain external deployment dependencies, not permission granted by this implementation.

## Security and operational limits

All original uncommitted read-only verification changes were preserved. Its role/TLS/loopback/GET-only/read-only-session/startup checks, restricted routes, disabled workers/payments and readiness 503 remain. No live production verification call was made in this task. Testing its limited discovery service behavior does not claim validation of a production database grant rollout.

Media is explicitly unavailable in Production until a provider is registered; format support is intentionally PNG-only, metadata-free, bounded and pixel-validated. No external URL fetch, private storage key response, arbitrary filename, image executable/SVG acceptance, database blob or external account was introduced. New mutations enforce existing role/MFA policies, seller ownership, active approval and serialized replacement. Public DTOs omit owner contact/identity/bank data. Images on inactive resources become inaccessible.

No production service-area or financial configuration changed. Promotions, ratings, opening hours, distance calculation, frontend development, screens 11–65 and live checkout execution are outside scope. Production image deployment, service-area approval, data population and resolution of existing commission defaults remain founder/operations dependencies. Integration readiness is conditional on using the appropriate normal environment, not on bypassing the restricted verifier.

## Changed-file inventory

Generated below from the final working tree; no files are deleted. The four initial dirty files include preexisting changes and are not wholly attributable to this task. No commit, push, merge, checkout/reset/stash or deployment was performed.

| Working-tree file | Change | Reason |
|---|---|---|
| `src/GroupBuy.API/DiscoveryEndpoints.cs` | Modified | Reuse discovery queries; add bounded instant/seller projections, filters, images and PhonePe availability; retain verifier guards. |
| `src/GroupBuy.API/Endpoints.cs` | Modified | Extend existing routes with shared discovery filters; retain legacy contracts. |
| `src/GroupBuy.API/Program.cs` | Modified | Preserve preexisting verification entry; register/map image services in normal host only. |
| `src/GroupBuy.API/SellerCommerceEndpoints.cs` | Modified | Extend existing storefront with location/filter-aware shared commerce/media sections; preserve financial defaults. |
| `src/GroupBuy.Application/Contracts.cs` | Modified | Add backward-compatible public DTO fields and discovery/storefront contracts. |
| `src/GroupBuy.Application/DiscoveryContracts.cs` | Modified | Reuse discovery queries; add bounded instant/seller projections, filters, images and PhonePe availability; retain verifier guards. |
| `src/GroupBuy.Application/GroupDealContracts.cs` | Modified | Add backward-compatible public DTO fields and discovery/storefront contracts. |
| `src/GroupBuy.Application/SellerCommerceContracts.cs` | Modified | Add backward-compatible public DTO fields and discovery/storefront contracts. |
| `src/GroupBuy.Infrastructure/Database.cs` | Modified | Register the new image metadata EF configuration. |
| `src/GroupBuy.Infrastructure/DiscoveryQueries.cs` | Modified | Reuse discovery queries; add bounded instant/seller projections, filters, images and PhonePe availability; retain verifier guards. |
| `src/GroupBuy.Infrastructure/DiscoveryService.cs` | Modified | Reuse discovery queries; add bounded instant/seller projections, filters, images and PhonePe availability; retain verifier guards. |
| `src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs` | Modified | Add actual detail identifiers, description/reference price/quantity bounds/gallery and approved delivery capability. |
| `src/GroupBuy.Infrastructure/Marketplace.Operations.cs` | Modified | Extract/reuse identical shared free-stock accounting for listing and authoritative checks. |
| `src/GroupBuy.Infrastructure/Marketplace.cs` | Modified | Add image metadata and batched product/category galleries; tighten public seller visibility. |
| `src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs` | Modified | Additive image metadata schema and model snapshot; source-only, forward-only migration. |
| `src/GroupBuy.Infrastructure/PublicCatalog.cs` | Modified | Shared active-owner/category-parent/retailer eligibility and pickup-safe seller catalogue. |
| `src/GroupBuy.Infrastructure/SellerCommerceService.cs` | Modified | Extend existing storefront with location/filter-aware shared commerce/media sections; preserve financial defaults. |
| `tests/GroupBuy.IntegrationTests/DiscoveryTests.cs` | Modified | Make existing test class partial to reuse unchanged setup and assertions. |
| `docs/GROUDEAL_FIRST_10_SCREENS_API_HANDOFF.md` | Added | Audit, exact frontend contracts/examples, validation evidence and operational dependencies. |
| `docs/first-10-screens-audit.md` | Added | Audit, exact frontend contracts/examples, validation evidence and operational dependencies. |
| `docs/first-10-screens-validation.md` | Added | Audit, exact frontend contracts/examples, validation evidence and operational dependencies. |
| `docs/first10-catalog-images.sql` | Added | Offline review SQL for the new migration; never executed against production. |
| `src/GroupBuy.API/CatalogImageEndpoints.cs` | Added | Metadata-only media foundation, safe development provider, validated content and authorized lifecycle. |
| `src/GroupBuy.API/ReadOnlyVerification.cs` | Added | Preexisting verifier implementation preserved; not introduced by this task. |
| `src/GroupBuy.Application/CatalogDiscoveryContracts.cs` | Added | Reuse discovery queries; add bounded instant/seller projections, filters, images and PhonePe availability; retain verifier guards. |
| `src/GroupBuy.Domain/CatalogImage.cs` | Added | Metadata-only media foundation, safe development provider, validated content and authorized lifecycle. |
| `src/GroupBuy.Infrastructure/CatalogImageService.cs` | Added | Metadata-only media foundation, safe development provider, validated content and authorized lifecycle. |
| `src/GroupBuy.Infrastructure/Database.CatalogImages.cs` | Added | Metadata-only media foundation, safe development provider, validated content and authorized lifecycle. |
| `src/GroupBuy.Infrastructure/DevelopmentImageStore.cs` | Added | Metadata-only media foundation, safe development provider, validated content and authorized lifecycle. |
| `src/GroupBuy.Infrastructure/DiscoveryCatalog.cs` | Added | Reuse discovery queries; add bounded instant/seller projections, filters, images and PhonePe availability; retain verifier guards. |
| `src/GroupBuy.Infrastructure/InventoryAvailability.cs` | Added | Extract/reuse identical shared free-stock accounting for listing and authoritative checks. |
| `src/GroupBuy.Infrastructure/Marketplace.CatalogMedia.cs` | Added | Add image metadata and batched product/category galleries; tighten public seller visibility. |
| `src/GroupBuy.Infrastructure/Migrations/20261128121142_AddCatalogImages.Designer.cs` | Added | Additive image metadata schema and model snapshot; source-only, forward-only migration. |
| `src/GroupBuy.Infrastructure/Migrations/20261128121142_AddCatalogImages.cs` | Added | Additive image metadata schema and model snapshot; source-only, forward-only migration. |
| `src/GroupBuy.Infrastructure/PngImage.cs` | Added | Metadata-only media foundation, safe development provider, validated content and authorized lifecycle. |
| `tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs` | Added | Populated discovery, cross-screen compatibility, media security, verification restrictions and exact contract exports. |
| `tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs` | Added | Populated discovery, cross-screen compatibility, media security, verification restrictions and exact contract exports. |
| `tests/GroupBuy.UnitTests/First10ImageTests.cs` | Added | Populated discovery, cross-screen compatibility, media security, verification restrictions and exact contract exports. |
