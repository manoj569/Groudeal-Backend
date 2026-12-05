# Groudeal MVP backend API inventory

Audit date: 2026-12-02 (Asia/Calcutta). Branch feature/physical-market; commit 0be9194246cba2af923013515b3108023010c3f1; initial working tree clean. Origin matches github.com/manoj569/Groudeal-Backend. Static audit/planning only: no build/test rerun, DB connection, migration generation/execution, worker start, frontend edit, production/config change, commit, push or deployment. Only the eight named Markdown reports are deliverables.

EXISTING means mapped in source, not deployed/provider-approved. PROPOSED means unimplemented planning. Source links refer to this frozen baseline. Historical passes are not new qualification. Full 521-case gate remains deferred: 357 passed, one setup/registration failure spanning Windows sleep, 163 incomplete. Never classified passed.

## Inventory scope and common contract

212 exact method/route/mode records, including ranking/channel/media loops, seller/admin fulfillment helper expansion, health and framework OpenAPI. ReadOnlyVerification duplicate paths are a mutually exclusive startup mode, not duplicate normal-host registration. /health/development is conditional. Test harness helper routes are not shipping APIs.

Base /api/v1; camelCase JSON/string enums/UUID/UTC. Instant amount decimals are INR; group/refund minor values are paise. PageRequest defaults 1/20, guard page 1–100000 and pageSize 1–100 where used; unpaged arrays are not implicitly paged. Separate histories have separate totals/order, not a global cross-source ledger.

Global no-store/security headers, IP limiter and current JWT account/role/version apply. Admin means MFA plus current role. Seller profile onboarding begins with authenticated ownership, not necessarily an existing Seller role. Provider-authenticated webhook is public at bearer middleware but not an unauthenticated money mutation. HTTP errors may be ProblemDetails(code/traceId), bare status or framework validation; do not assume every body is identical.

Rows give exact mapping and execution/validation source, service response signature and local codes plus transitive guards. DTO fields follow. Static route/operation test references are not proof every branch passed. DB symbols are direct method symbols; transitive helper security/stock/price relationships remain source-authoritative. No complete runtime/schema qualification is claimed during this static audit.

| Method | EXISTING route | Mode | Purpose | Auth/rate | Request/body/query DTO | Response/signature | Mapping | Validation/execution | Errors | Pagination | Ownership | Idempotency | Entities/DB symbols | Service | Test references | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| GET | /api/v1/admin/audit-logs | Normal API | AdminAudit | Admin; admin | int? page, int? pageSize, string? action, string? entityType, Guid? actorId, Guid? entityId, DateTimeOffset? fromUtc, DateTimeOffset? toUtc | public async Task&lt;PageResponse&lt;AdminAuditResponse&gt;&gt; AdminAudit | [src/GroupBuy.API/AdministrationEndpoints.cs:22](../src/GroupBuy.API/AdministrationEndpoints.cs#L22) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:90](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L90) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | AuditLogs, UsersProfile | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/campaigns | Normal API | AdminCampaigns | Admin; admin | int? page, int? pageSize, CampaignStatus? status, string? search, bool? failedOnly | public async Task&lt;PageResponse&lt;AdminCampaignResponse&gt;&gt; AdminCampaigns | [src/GroupBuy.API/AdministrationEndpoints.cs:16](../src/GroupBuy.API/AdministrationEndpoints.cs#L16) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:40](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L40) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Campaigns, Sellers | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/campaigns/{id:guid} | Normal API | AdminCampaign | Admin; admin | Guid id | public async Task&lt;AdminCampaignResponse&gt; AdminCampaign | [src/GroupBuy.API/AdministrationEndpoints.cs:17](../src/GroupBuy.API/AdministrationEndpoints.cs#L17) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:47](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L47) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | Campaigns | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/categories | Normal API | AdminCategories | Admin; admin | int? page, int? pageSize, bool? active, string? search | public async Task&lt;PageResponse&lt;AdminCategoryResponse&gt;&gt; AdminCategories | [src/GroupBuy.API/AdministrationEndpoints.cs:18](../src/GroupBuy.API/AdministrationEndpoints.cs#L18) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:49](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L49) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Categories | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| DELETE | /api/v1/admin/categories/{id:guid}/image | Normal API | Change | Admin; admin | async(Guid id | 204 NoContent | [src/GroupBuy.API/CatalogImageEndpoints.cs:24](../src/GroupBuy.API/CatalogImageEndpoints.cs#L24) | [src/GroupBuy.Infrastructure/CatalogImageService.cs:11](../src/GroupBuy.Infrastructure/CatalogImageService.cs#L11) | forbidden, invalid_image_kind, invalid_image_metadata, media_unconfigured, not_found | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | AuditLogs, CatalogImages, Categories, Products, Sellers, UsersProfile | CatalogImageService | [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/admin/categories/{id:guid}/image | Normal API | Upload | Admin; admin | Raw image/png body; route owner/slot, optional altText query; advertised 2 MiB conflicts with global 64 KiB | private static async Task&lt;IResult&gt; Upload | [src/GroupBuy.API/CatalogImageEndpoints.cs:23](../src/GroupBuy.API/CatalogImageEndpoints.cs#L23) | [src/GroupBuy.API/CatalogImageEndpoints.cs:27](../src/GroupBuy.API/CatalogImageEndpoints.cs#L27) | image_too_large, unsupported_image_format | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | See service/helper entity register | CatalogImageService | [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/dashboard/summary | Normal API | AdminSummary | Admin; admin | No body / named-handler parameters | public async Task&lt;AdminSummaryResponse&gt; AdminSummary | [src/GroupBuy.API/AdministrationEndpoints.cs:13](../src/GroupBuy.API/AdministrationEndpoints.cs#L13) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:12](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L12) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | Campaigns, Reservations, Sellers | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/discovery/demands/ | Normal API | AdminDemands | Admin; admin | DemandStatus? status, DemandType? type, Guid? categoryId, string? serviceArea, int? page, int? pageSize | public async Task&lt;PageResponse&lt;DemandDetail&gt;&gt; AdminDemands | [src/GroupBuy.API/DiscoveryEndpoints.cs:35](../src/GroupBuy.API/DiscoveryEndpoints.cs#L35) | [src/GroupBuy.Infrastructure/DemandReads.cs:50](../src/GroupBuy.Infrastructure/DemandReads.cs#L50) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/discovery/demands/{id:guid} | Normal API | AdminDemand | Admin; admin | Guid id | public async Task&lt;AdminDemandDetail&gt; AdminDemand | [src/GroupBuy.API/DiscoveryEndpoints.cs:36](../src/GroupBuy.API/DiscoveryEndpoints.cs#L36) | [src/GroupBuy.Infrastructure/DemandReads.cs:80](../src/GroupBuy.Infrastructure/DemandReads.cs#L80) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | AuditLogs, DiscoveryDemands | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/discovery/demands/{id:guid}/audit | Normal API | DemandAuditHistory | Admin; admin | Guid id, int? page, int? pageSize | public async Task&lt;PageResponse&lt;DemandAudit&gt;&gt; DemandAuditHistory | [src/GroupBuy.API/DiscoveryEndpoints.cs:37](../src/GroupBuy.API/DiscoveryEndpoints.cs#L37) | [src/GroupBuy.Infrastructure/DemandReads.cs:87](../src/GroupBuy.Infrastructure/DemandReads.cs#L87) | demand_not_found | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | AuditLogs, DiscoveryDemands | IDiscovery | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/admin/discovery/demands/{id:guid}/close | Normal API | CloseDemand | Admin; admin | async (Guid id | 204 NoContent | [src/GroupBuy.API/DiscoveryEndpoints.cs:43](../src/GroupBuy.API/DiscoveryEndpoints.cs#L43) | [src/GroupBuy.Infrastructure/DiscoveryDemandService.cs:108](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L108) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/admin/discovery/demands/{id:guid}/moderate | Normal API | ModerateDemand | Admin; admin | async (Guid id, ModerateDemandRequest request | 204 NoContent | [src/GroupBuy.API/DiscoveryEndpoints.cs:38](../src/GroupBuy.API/DiscoveryEndpoints.cs#L38) | [src/GroupBuy.Infrastructure/DemandReads.cs:95](../src/GroupBuy.Infrastructure/DemandReads.cs#L95) | invalid_transition, validation_failed | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | See service/helper entity register | IDiscovery | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/group-buys/pending | Normal API | PendingCampaigns | Admin; admin | int? page, int? pageSize | public async Task&lt;PageResponse&lt;CampaignResponse&gt;&gt; PendingCampaigns | [src/GroupBuy.API/Endpoints.cs:47](../src/GroupBuy.API/Endpoints.cs#L47) | [src/GroupBuy.Infrastructure/Marketplace.cs:240](../src/GroupBuy.Infrastructure/Marketplace.cs#L240) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Campaigns | IMarketplace | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/admin/group-buys/{id:guid}/approve | Normal API | ReviewCampaign | Admin; admin | Guid id, ReviewRequest r | public async Task&lt;CampaignResponse&gt; ReviewCampaign | [src/GroupBuy.API/Endpoints.cs:48](../src/GroupBuy.API/Endpoints.cs#L48) | [src/GroupBuy.Infrastructure/Marketplace.cs:244](../src/GroupBuy.Infrastructure/Marketplace.cs#L244) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | Campaigns | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/admin/group-buys/{id:guid}/cancel | Normal API | CancelDeal | Admin; admin | Guid id, ReviewRequest r | public async Task&lt;CampaignResponse&gt; CancelDeal | [src/GroupBuy.API/GroupDealEndpoints.cs:11](../src/GroupBuy.API/GroupDealEndpoints.cs#L11) | [src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs:26](../src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs#L26) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Terminal-state guard; duplicate handling per rail; paid instant rejected | PaymentOrders, Reservations | IGroupDeals | [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/group-buys/{id:guid}/offer | Normal API | Offer | Admin; admin | Guid id | public async Task&lt;GroupDealOffer&gt; Offer | [src/GroupBuy.API/GroupDealEndpoints.cs:15](../src/GroupBuy.API/GroupDealEndpoints.cs#L15) | [src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs:16](../src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs#L16) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | Campaigns, PriceTiers, Products, Sellers, Variants | IGroupDeals | [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/admin/group-buys/{id:guid}/reject | Normal API | ReviewCampaign | Admin; admin | Guid id, ReviewRequest r | public async Task&lt;CampaignResponse&gt; ReviewCampaign | [src/GroupBuy.API/Endpoints.cs:49](../src/GroupBuy.API/Endpoints.cs#L49) | [src/GroupBuy.Infrastructure/Marketplace.cs:244](../src/GroupBuy.Infrastructure/Marketplace.cs#L244) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | Campaigns | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/operations/health | Normal API | OperationsHealth | Admin; admin | No body / named-handler parameters | public async Task&lt;OperationsHealthResponse&gt; OperationsHealth | [src/GroupBuy.API/OperationsEndpoints.cs:39](../src/GroupBuy.API/OperationsEndpoints.cs#L39) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:303](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L303) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | Campaigns | IOperations | [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/pickups | Normal API | AdminPickups | Admin; admin | int? page, int? pageSize, PickupStatus? status, Guid? campaignId | public async Task&lt;PageResponse&lt;AdminPickupResponse&gt;&gt; AdminPickups | [src/GroupBuy.API/AdministrationEndpoints.cs:21](../src/GroupBuy.API/AdministrationEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:68](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L68) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Reservations | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/products | Normal API | AdminProducts | Admin; admin | int? page, int? pageSize, ResourceStatus? status, string? search | public async Task&lt;PageResponse&lt;SellerProductResponse&gt;&gt; AdminProducts | [src/GroupBuy.API/AdministrationEndpoints.cs:19](../src/GroupBuy.API/AdministrationEndpoints.cs#L19) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:54](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L54) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Products | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/reservations | Normal API | AdminReservations | Admin; admin | int? page, int? pageSize, ReservationStatus? status, Guid? campaignId | public async Task&lt;PageResponse&lt;AdminReservationResponse&gt;&gt; AdminReservations | [src/GroupBuy.API/AdministrationEndpoints.cs:20](../src/GroupBuy.API/AdministrationEndpoints.cs#L20) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:60](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L60) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Campaigns, Reservations | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/sellers | Normal API | AdminSellers | Admin; admin | int? page, int? pageSize, VerificationStatus? status, string? search | public async Task&lt;PageResponse&lt;AdminSellerResponse&gt;&gt; AdminSellers | [src/GroupBuy.API/AdministrationEndpoints.cs:14](../src/GroupBuy.API/AdministrationEndpoints.cs#L14) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:23](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L23) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Sellers | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/sellers/pending | Normal API | PendingSellers | Admin; admin | int? page, int? pageSize | public async Task&lt;PageResponse&lt;SellerReviewResponse&gt;&gt; PendingSellers | [src/GroupBuy.API/Endpoints.cs:44](../src/GroupBuy.API/Endpoints.cs#L44) | [src/GroupBuy.Infrastructure/Marketplace.cs:217](../src/GroupBuy.Infrastructure/Marketplace.cs#L217) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Sellers | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/admin/sellers/{id:guid} | Normal API | AdminSeller | Admin; admin | Guid id | public async Task&lt;AdminSellerResponse&gt; AdminSeller | [src/GroupBuy.API/AdministrationEndpoints.cs:15](../src/GroupBuy.API/AdministrationEndpoints.cs#L15) | [src/GroupBuy.Infrastructure/Marketplace.Administration.cs:30](../src/GroupBuy.Infrastructure/Marketplace.Administration.cs#L30) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | Sellers | IAdministration | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/admin/sellers/{id:guid}/approve | Normal API | ReviewSeller | Admin; admin | Guid id, ReviewRequest r | public async Task&lt;SellerReviewResponse&gt; ReviewSeller | [src/GroupBuy.API/Endpoints.cs:45](../src/GroupBuy.API/Endpoints.cs#L45) | [src/GroupBuy.Infrastructure/Marketplace.cs:222](../src/GroupBuy.Infrastructure/Marketplace.cs#L222) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | Sellers | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/admin/sellers/{id:guid}/reject | Normal API | ReviewSeller | Admin; admin | Guid id, ReviewRequest r | public async Task&lt;SellerReviewResponse&gt; ReviewSeller | [src/GroupBuy.API/Endpoints.cs:46](../src/GroupBuy.API/Endpoints.cs#L46) | [src/GroupBuy.Infrastructure/Marketplace.cs:222](../src/GroupBuy.Infrastructure/Marketplace.cs#L222) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | Sellers | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/email/request-otp | Normal API | Request | Public; customer-login | OtpRequest r | public async Task&lt;ChallengeResponse&gt; Request | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:22](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L22) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:43](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L43) | challenge_rate_limited | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | CustomerChallenges | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/email/verify-otp | Normal API | Verify | Public; customer-login | OtpVerification r | public async Task&lt;object&gt; Verify | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:23](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L23) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:66](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L66) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | AuditLogs, CustomerChallenges, Users | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/google | Normal API | Google | Public; customer-login | GoogleCredential r | public async Task&lt;object&gt; Google | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:13](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L13) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:132](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L132) | authentication_unavailable | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | AuditLogs, UsersProfile | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/login | Normal API | Login | Public; auth | LoginRequest r | private async Task&lt;CustomerLogin&gt; Login | [src/GroupBuy.API/Endpoints.cs:13](../src/GroupBuy.API/Endpoints.cs#L13) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:167](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L167) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | See service/helper entity register | IIdentityService | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/AuthenticationRateTests.cs:1](../tests/GroupBuy.IntegrationTests/AuthenticationRateTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/DatabaseHardeningTests.cs:1](../tests/GroupBuy.IntegrationTests/DatabaseHardeningTests.cs#L1); [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/RuntimePermissionsTests.cs:1](../tests/GroupBuy.IntegrationTests/RuntimePermissionsTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/logout | Normal API | Logout | Authenticated; global | async | 204 NoContent | [src/GroupBuy.API/Endpoints.cs:15](../src/GroupBuy.API/Endpoints.cs#L15) | [src/GroupBuy.Infrastructure/IdentityService.cs:55](../src/GroupBuy.Infrastructure/IdentityService.cs#L55) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | Users | IIdentityService | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/auth/me | Normal API | Me | Authenticated; global | No body / named-handler parameters | public async Task&lt;CustomerProfile&gt; Me | [src/GroupBuy.API/Endpoints.cs:14](../src/GroupBuy.API/Endpoints.cs#L14) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:169](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L169) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | UserConsents, UserLogins, Users, UsersProfile | IIdentityService | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/AuthenticationRateTests.cs:1](../tests/GroupBuy.IntegrationTests/AuthenticationRateTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/DatabaseHardeningTests.cs:1](../tests/GroupBuy.IntegrationTests/DatabaseHardeningTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/RuntimePermissionsTests.cs:1](../tests/GroupBuy.IntegrationTests/RuntimePermissionsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/mfa/enrollment | Normal API | Enrollment | Public; mfa | MfaChallengeRequest r | public async Task&lt;MfaEnrollmentResponse&gt; Enrollment | [src/GroupBuy.API/AdminSecurityEndpoints.cs:8](../src/GroupBuy.API/AdminSecurityEndpoints.cs#L8) | [src/GroupBuy.Infrastructure/AdminMfaService.cs:69](../src/GroupBuy.Infrastructure/AdminMfaService.cs#L69) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | See service/helper entity register | IAdminMfa | [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/MfaTestSupport.cs:1](../tests/GroupBuy.IntegrationTests/MfaTestSupport.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/mfa/verify | Normal API | Verify | Public; mfa | MfaVerifyRequest r | public async Task&lt;MfaTokenResponse&gt; Verify | [src/GroupBuy.API/AdminSecurityEndpoints.cs:9](../src/GroupBuy.API/AdminSecurityEndpoints.cs#L9) | [src/GroupBuy.Infrastructure/AdminMfaService.cs:78](../src/GroupBuy.Infrastructure/AdminMfaService.cs#L78) | invalid_code_shape | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | AcceptedMfaCodes | IAdminMfa | [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/MfaTestSupport.cs:1](../tests/GroupBuy.IntegrationTests/MfaTestSupport.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/mobile/request-otp | Normal API | Request | Public; customer-login | OtpRequest r | public async Task&lt;ChallengeResponse&gt; Request | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:22](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L22) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:43](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L43) | challenge_rate_limited | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | CustomerChallenges | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/mobile/verify-otp | Normal API | Verify | Public; customer-login | OtpVerification r | public async Task&lt;object&gt; Verify | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:23](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L23) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:66](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L66) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | AuditLogs, CustomerChallenges, Users | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/auth/register | Normal API | Register | Public; auth | async (RegisterRequest r | 201 public async Task&lt;UserResponse&gt; Register | [src/GroupBuy.API/Endpoints.cs:12](../src/GroupBuy.API/Endpoints.cs#L12) | [src/GroupBuy.Infrastructure/IdentityService.cs:14](../src/GroupBuy.Infrastructure/IdentityService.cs#L14) | registration_failed | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | AuditLogs, UsersProfile | IIdentityService | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/AuthenticationRateTests.cs:1](../tests/GroupBuy.IntegrationTests/AuthenticationRateTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/DatabaseHardeningTests.cs:1](../tests/GroupBuy.IntegrationTests/DatabaseHardeningTests.cs#L1); [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeCheckoutInitiationTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeCheckoutInitiationTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/RuntimePermissionsTests.cs:1](../tests/GroupBuy.IntegrationTests/RuntimePermissionsTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1); [tests/GroupBuy.IntegrationTests/TestHostDiagnostics.cs:1](../tests/GroupBuy.IntegrationTests/TestHostDiagnostics.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/categories | Normal API | Categories | Public; global | int? page, int? pageSize | internal IQueryable&lt;DiscoveryCategory&gt; Categories | [src/GroupBuy.API/Endpoints.cs:16](../src/GroupBuy.API/Endpoints.cs#L16) | [src/GroupBuy.Infrastructure/DiscoveryQueries.cs:154](../src/GroupBuy.Infrastructure/DiscoveryQueries.cs#L154) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | Categories, DiscoveryDemands, Interests, UsersProfile | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/categories/{slug} | Normal API | Category | Public; global | string slug | public async Task&lt;CategoryDiscovery&gt; Category | [src/GroupBuy.API/Endpoints.cs:17](../src/GroupBuy.API/Endpoints.cs#L17) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:115](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L115) | not_found | Unpaged | Public eligible projection | Read-only | Categories | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/categories/{slug}/discovery | Normal API | Category | Public; global | string slug, [AsParameters] DiscoveryFilter filter, int? page, int? pageSize | public async Task&lt;CategoryDiscovery&gt; Category | [src/GroupBuy.API/DiscoveryEndpoints.cs:27](../src/GroupBuy.API/DiscoveryEndpoints.cs#L27) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:115](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L115) | not_found | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | Categories | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/categories/{slug}/discovery | ReadOnlyVerification only | Category | Public; global | string slug, string? postalCode, string? serviceArea, int? page, int? pageSize | public async Task&lt;CategoryDiscovery&gt; Category | [src/GroupBuy.API/ReadOnlyVerification.cs:54](../src/GroupBuy.API/ReadOnlyVerification.cs#L54) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:115](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L115) | not_found | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | Categories | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/deals/near-you | Normal API | Deals | Public; global | [AsParameters] DiscoveryFilter filter, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DealCard&gt;&gt; Deals | [src/GroupBuy.API/DiscoveryEndpoints.cs:21](../src/GroupBuy.API/DiscoveryEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:13](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L13) | invalid_sort | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | PriceTiers | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/deals/near-you | ReadOnlyVerification only | Deals | Public; global | string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DealCard&gt;&gt; Deals | [src/GroupBuy.API/ReadOnlyVerification.cs:52](../src/GroupBuy.API/ReadOnlyVerification.cs#L52) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:13](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L13) | invalid_sort | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | PriceTiers | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/deals/new | Normal API | Deals | Public; global | [AsParameters] DiscoveryFilter filter, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DealCard&gt;&gt; Deals | [src/GroupBuy.API/DiscoveryEndpoints.cs:21](../src/GroupBuy.API/DiscoveryEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:13](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L13) | invalid_sort | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | PriceTiers | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/deals/new | ReadOnlyVerification only | Deals | Public; global | string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DealCard&gt;&gt; Deals | [src/GroupBuy.API/ReadOnlyVerification.cs:52](../src/GroupBuy.API/ReadOnlyVerification.cs#L52) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:13](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L13) | invalid_sort | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | PriceTiers | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/deals/trending | Normal API | Deals | Public; global | [AsParameters] DiscoveryFilter filter, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DealCard&gt;&gt; Deals | [src/GroupBuy.API/DiscoveryEndpoints.cs:21](../src/GroupBuy.API/DiscoveryEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:13](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L13) | invalid_sort | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | PriceTiers | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/deals/trending | ReadOnlyVerification only | Deals | Public; global | string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DealCard&gt;&gt; Deals | [src/GroupBuy.API/ReadOnlyVerification.cs:52](../src/GroupBuy.API/ReadOnlyVerification.cs#L52) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:13](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L13) | invalid_sort | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | PriceTiers | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/discovery/demands/ | Normal API | CreateDemand | Customer; customer-auth | CreateDemandRequest request | public async Task&lt;DemandMembership&gt; CreateDemand | [src/GroupBuy.API/DiscoveryEndpoints.cs:39](../src/GroupBuy.API/DiscoveryEndpoints.cs#L39) | [src/GroupBuy.Infrastructure/DiscoveryDemandService.cs:34](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L34) | demand_conflict | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | DiscoveryDemands, Products | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/demands/mine | Normal API | MyDemands | Customer; customer-auth | DemandStatus? status, DemandType? type, Guid? categoryId, string? serviceArea, int? page, int? pageSize | public async Task&lt;PageResponse&lt;MyDemand&gt;&gt; MyDemands | [src/GroupBuy.API/DiscoveryEndpoints.cs:32](../src/GroupBuy.API/DiscoveryEndpoints.cs#L32) | [src/GroupBuy.Infrastructure/DemandReads.cs:42](../src/GroupBuy.Infrastructure/DemandReads.cs#L42) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | Interests | IDiscovery | [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/demands/popular | Normal API | Demands | Public; global | string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DemandCard&gt;&gt; Demands | [src/GroupBuy.API/DiscoveryEndpoints.cs:24](../src/GroupBuy.API/DiscoveryEndpoints.cs#L24) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:46](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L46) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/demands/popular | ReadOnlyVerification only | Demands | Public; global | string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize | private async Task&lt;PageResponse&lt;DemandCard&gt;&gt; Demands | [src/GroupBuy.API/ReadOnlyVerification.cs:53](../src/GroupBuy.API/ReadOnlyVerification.cs#L53) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:46](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L46) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/discovery/demands/similar | Normal API | PreviewDemand | Customer; customer-auth | CreateDemandRequest request | public async Task&lt;DemandPreview&gt; PreviewDemand | [src/GroupBuy.API/DiscoveryEndpoints.cs:31](../src/GroupBuy.API/DiscoveryEndpoints.cs#L31) | [src/GroupBuy.Infrastructure/DemandReads.cs:8](../src/GroupBuy.Infrastructure/DemandReads.cs#L8) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/demands/{id:guid} | Normal API | DemandDetail | Public; global | Guid id | public async Task&lt;DemandDetail&gt; DemandDetail | [src/GroupBuy.API/DiscoveryEndpoints.cs:33](../src/GroupBuy.API/DiscoveryEndpoints.cs#L33) | [src/GroupBuy.Infrastructure/DemandReads.cs:16](../src/GroupBuy.Infrastructure/DemandReads.cs#L16) | demand_not_found | Unpaged | Public eligible projection | Read-only | DiscoveryDemands | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/discovery/demands/{id:guid}/join | Normal API | JoinDemand | Customer; customer-auth | Guid id | public async Task&lt;DemandMembership&gt; JoinDemand | [src/GroupBuy.API/DiscoveryEndpoints.cs:40](../src/GroupBuy.API/DiscoveryEndpoints.cs#L40) | [src/GroupBuy.Infrastructure/DiscoveryDemandService.cs:102](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L102) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/demands/{id:guid}/membership | Normal API | Membership | Customer; customer-auth | Guid id | public async Task&lt;DemandMembership&gt; Membership | [src/GroupBuy.API/DiscoveryEndpoints.cs:42](../src/GroupBuy.API/DiscoveryEndpoints.cs#L42) | [src/GroupBuy.Infrastructure/DiscoveryDemandService.cs:109](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L109) | demand_not_found | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | DiscoveryDemands | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/discovery/demands/{id:guid}/withdraw | Normal API | JoinDemand | Customer; customer-auth | Guid id | public async Task&lt;DemandMembership&gt; JoinDemand | [src/GroupBuy.API/DiscoveryEndpoints.cs:41](../src/GroupBuy.API/DiscoveryEndpoints.cs#L41) | [src/GroupBuy.Infrastructure/DiscoveryDemandService.cs:102](../src/GroupBuy.Infrastructure/DiscoveryDemandService.cs#L102) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/home | Normal API | Home | Public; global | string? postalCode, string? serviceArea, Guid? categoryId | public async Task&lt;DiscoveryHome&gt; Home | [src/GroupBuy.API/DiscoveryEndpoints.cs:13](../src/GroupBuy.API/DiscoveryEndpoints.cs#L13) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:58](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L58) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/home | ReadOnlyVerification only | Home | Public; global | string? postalCode, string? serviceArea, Guid? categoryId | public async Task&lt;DiscoveryHome&gt; Home | [src/GroupBuy.API/ReadOnlyVerification.cs:48](../src/GroupBuy.API/ReadOnlyVerification.cs#L48) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:58](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L58) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/instant-products | Normal API | InstantProducts | Public; global | [AsParameters] DiscoveryFilter filter,int? page,int? pageSize | public async Task&lt;PageResponse&lt;InstantProduct&gt;&gt; InstantProducts | [src/GroupBuy.API/DiscoveryEndpoints.cs:26](../src/GroupBuy.API/DiscoveryEndpoints.cs#L26) | [src/GroupBuy.Infrastructure/DiscoveryCatalog.cs:73](../src/GroupBuy.Infrastructure/DiscoveryCatalog.cs#L73) | verification_feature_unavailable | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/search | Normal API | Search | Public; global | string q, string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize | public async Task&lt;DiscoverySearch&gt; Search | [src/GroupBuy.API/DiscoveryEndpoints.cs:14](../src/GroupBuy.API/DiscoveryEndpoints.cs#L14) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:68](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L68) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/search | ReadOnlyVerification only | Search | Public; global | string q, string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize | public async Task&lt;DiscoverySearch&gt; Search | [src/GroupBuy.API/ReadOnlyVerification.cs:49](../src/GroupBuy.API/ReadOnlyVerification.cs#L49) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:68](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L68) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/search/suggestions | Normal API | Suggestions | Public; global | string q, string? postalCode, string? serviceArea, Guid? categoryId, int? limit | public async Task&lt;DiscoverySuggestions&gt; Suggestions | [src/GroupBuy.API/DiscoveryEndpoints.cs:16](../src/GroupBuy.API/DiscoveryEndpoints.cs#L16) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:97](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L97) | invalid_limit | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/search/suggestions | ReadOnlyVerification only | Suggestions | Public; global | string q, string? postalCode, string? serviceArea, Guid? categoryId, int? limit | public async Task&lt;DiscoverySuggestions&gt; Suggestions | [src/GroupBuy.API/ReadOnlyVerification.cs:50](../src/GroupBuy.API/ReadOnlyVerification.cs#L50) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:97](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L97) | invalid_limit | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/service-area | Normal API | ServiceArea | Public; global | string? postalCode, string? serviceArea | public DiscoveryLocation ServiceArea | [src/GroupBuy.API/DiscoveryEndpoints.cs:12](../src/GroupBuy.API/DiscoveryEndpoints.cs#L12) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:11](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L11) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/discovery/service-area | ReadOnlyVerification only | ServiceArea | Public; global | string? postalCode, string? serviceArea | public DiscoveryLocation ServiceArea | [src/GroupBuy.API/ReadOnlyVerification.cs:47](../src/GroupBuy.API/ReadOnlyVerification.cs#L47) | [src/GroupBuy.Infrastructure/DiscoveryService.cs:11](../src/GroupBuy.Infrastructure/DiscoveryService.cs#L11) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IDiscovery | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/group-buys | Normal API | Campaigns | Public; global | int? page, int? pageSize | public async Task&lt;PageResponse&lt;CampaignResponse&gt;&gt; Campaigns | [src/GroupBuy.API/Endpoints.cs:34](../src/GroupBuy.API/Endpoints.cs#L34) | [src/GroupBuy.Infrastructure/Marketplace.cs:116](../src/GroupBuy.Infrastructure/Marketplace.cs#L116) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | See service/helper entity register | IMarketplace | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/group-buys/deals | Normal API | Deals | Public; global | [AsParameters] GroupDealFilter filter | public async Task&lt;PageResponse&lt;GroupDealSummary&gt;&gt; Deals | [src/GroupBuy.API/GroupDealEndpoints.cs:12](../src/GroupBuy.API/GroupDealEndpoints.cs#L12) | [src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs:99](../src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs#L99) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | PaymentOrders, PriceTiers, Products, Reservations, Sellers, Variants | IGroupDeals | [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/group-buys/{id:guid} | Normal API | Campaign | Public; global | Guid id | public async Task&lt;CampaignResponse&gt; Campaign | [src/GroupBuy.API/Endpoints.cs:35](../src/GroupBuy.API/Endpoints.cs#L35) | [src/GroupBuy.Infrastructure/Marketplace.cs:120](../src/GroupBuy.Infrastructure/Marketplace.cs#L120) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IMarketplace | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/group-buys/{id:guid}/checkout/confirm | Normal API | ConfirmCheckout | Customer; checkout | Guid id, CheckoutConfirmRequest r | public async Task&lt;CheckoutStatusResponse&gt; ConfirmCheckout | [src/GroupBuy.API/CheckoutEndpoints.cs:11](../src/GroupBuy.API/CheckoutEndpoints.cs#L11) | [src/GroupBuy.Infrastructure/Marketplace.Checkout.cs:133](../src/GroupBuy.Infrastructure/Marketplace.Checkout.cs#L133) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Persisted intent key/snapshot; same intent recovers, mismatch conflicts | PaymentOrders | ICheckout | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/group-buys/{id:guid}/checkout/quote | Normal API | Quote | Customer; checkout | Guid id, CheckoutQuoteRequest r | public async Task&lt;CheckoutQuoteResponse&gt; Quote | [src/GroupBuy.API/CheckoutEndpoints.cs:10](../src/GroupBuy.API/CheckoutEndpoints.cs#L10) | [src/GroupBuy.Infrastructure/Marketplace.Checkout.cs:118](../src/GroupBuy.Infrastructure/Marketplace.Checkout.cs#L118) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | ICheckout | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/group-buys/{id:guid}/checkout/recover | Normal API | RecoverQuote | Customer; checkout | Guid id, CheckoutConfirmRequest r | public async Task&lt;CheckoutStatusResponse&gt; RecoverQuote | [src/GroupBuy.API/CheckoutEndpoints.cs:12](../src/GroupBuy.API/CheckoutEndpoints.cs#L12) | [src/GroupBuy.Infrastructure/Marketplace.Checkout.cs:154](../src/GroupBuy.Infrastructure/Marketplace.Checkout.cs#L154) | checkout_not_found | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Persisted intent key/snapshot; same intent recovers, mismatch conflicts | PaymentOrders | ICheckout | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/group-buys/{id:guid}/deal | Normal API | Deal | Public; global | Guid id | public async Task&lt;GroupDealDetail&gt; Deal | [src/GroupBuy.API/GroupDealEndpoints.cs:13](../src/GroupBuy.API/GroupDealEndpoints.cs#L13) | [src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs:137](../src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs#L137) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | DiscoveryDemands, Locations, PaymentOrders, PriceTiers, Products, Reservations, Sellers, UsersProfile, Variants | IGroupDeals | [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/group-buys/{id:guid}/reservations | Normal API | Reserve | Customer; global | async (Guid id, ReservationRequest r | 201 public async Task&lt;ReservationResponse&gt; Reserve | [src/GroupBuy.API/Endpoints.cs:40](../src/GroupBuy.API/Endpoints.cs#L40) | [src/GroupBuy.Infrastructure/Marketplace.cs:172](../src/GroupBuy.Infrastructure/Marketplace.cs#L172) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Persisted intent key/snapshot; same intent recovers, mismatch conflicts | Campaigns, Inventories, Reservations, Variants | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/instant-orders | Normal API | CreateInstantOrder | Customer; customer-auth | CreateInstantOrderRequest request | public async Task&lt;InstantOrderResponse&gt; CreateInstantOrder | [src/GroupBuy.API/InstantOrderEndpoints.cs:21](../src/GroupBuy.API/InstantOrderEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs:32](../src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs#L32) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Persisted intent key/snapshot; same intent recovers, mismatch conflicts | InstantOrders, Locations, UsersProfile, Variants | Marketplace | [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/instant-orders/{id:guid}/checkout | Normal API | InitiateCheckoutAsync | Customer; checkout | No body; id route (Guid), injected services in named handler | 200 PhonePeCheckoutResult / 202 initiating-or-unknown; 400/404/409/503 | [src/GroupBuy.API/InstantOrderEndpoints.cs:103](../src/GroupBuy.API/InstantOrderEndpoints.cs#L103) | [src/GroupBuy.API/InstantOrderEndpoints.cs:110](../src/GroupBuy.API/InstantOrderEndpoints.cs#L110) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | src/GroupBuy.API/InstantOrderEndpoints.cs | [tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeCheckoutApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/ | Normal API | Me | Customer; customer-auth | No body / named-handler parameters | public async Task&lt;CustomerProfile&gt; Me | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:15](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L15) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:169](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L169) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | UserConsents, UserLogins, Users, UsersProfile | CustomerAuthenticationService | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs:1](../tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/addresses | Normal API | Addresses | Customer; customer-auth | No body / named-handler parameters | public async Task&lt;IReadOnlyList&lt;CustomerAddressResponse&gt;&gt; Addresses | [src/GroupBuy.API/CustomerProfileEndpoints.cs:13](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L13) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:67](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L67) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | ICustomerProfile | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/addresses | Normal API | CreateAddress | Customer; customer-auth | async (CustomerAddressRequest r | 201 public async Task&lt;CustomerAddressResponse&gt; CreateAddress | [src/GroupBuy.API/CustomerProfileEndpoints.cs:15](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L15) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:77](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L77) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | CustomerAddresses | ICustomerProfile | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| DELETE | /api/v1/me/addresses/{id:guid} | Normal API | DeleteAddress | Customer; customer-auth | async (Guid id | 204 NoContent | [src/GroupBuy.API/CustomerProfileEndpoints.cs:19](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L19) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:116](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L116) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | CustomerAddresses | ICustomerProfile | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/addresses/{id:guid} | Normal API | Address | Customer; customer-auth | Guid id | public async Task&lt;CustomerAddressResponse&gt; Address | [src/GroupBuy.API/CustomerProfileEndpoints.cs:14](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L14) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:72](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L72) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | ICustomerProfile | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/me/addresses/{id:guid} | Normal API | UpdateAddress | Customer; customer-auth | Guid id, CustomerAddressRequest r | public async Task&lt;CustomerAddressResponse&gt; UpdateAddress | [src/GroupBuy.API/CustomerProfileEndpoints.cs:17](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L17) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:92](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L92) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | ICustomerProfile | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PATCH | /api/v1/me/addresses/{id:guid}/default | Normal API | SetDefaultAddress | Customer; customer-auth | Guid id | public async Task&lt;CustomerAddressResponse&gt; SetDefaultAddress | [src/GroupBuy.API/CustomerProfileEndpoints.cs:18](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L18) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:104](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L104) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | ICustomerProfile | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/checkouts/{id:guid} | Normal API | CheckoutStatus | Customer; global | Guid id | public async Task&lt;CheckoutStatusResponse&gt; CheckoutStatus | [src/GroupBuy.API/CheckoutEndpoints.cs:13](../src/GroupBuy.API/CheckoutEndpoints.cs#L13) | [src/GroupBuy.Infrastructure/Marketplace.Checkout.cs:173](../src/GroupBuy.Infrastructure/Marketplace.Checkout.cs#L173) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | PaymentOrders, PaymentRefunds, PilotJobs, Reservations | ICheckout | [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/checkouts/{id:guid}/recover | Normal API | RecoverCheckout | Customer; checkout | Guid id | public async Task&lt;CheckoutStatusResponse&gt; RecoverCheckout | [src/GroupBuy.API/CheckoutEndpoints.cs:14](../src/GroupBuy.API/CheckoutEndpoints.cs#L14) | [src/GroupBuy.Infrastructure/Marketplace.Checkout.cs:162](../src/GroupBuy.Infrastructure/Marketplace.Checkout.cs#L162) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | ICheckout | [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/consent | Normal API | Consent | Customer; customer-auth | ConsentAcceptance r | public async Task&lt;CustomerProfile&gt; Consent | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:17](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L17) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:195](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L195) | invalid_consent_version | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | UserConsents | CustomerAuthenticationService | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/instant-orders | Normal API | MyInstantOrders | Customer; customer-auth | int? page, int? pageSize, InstantOrderStatus? status | public async Task&lt;PageResponse&lt;InstantOrderResponse&gt;&gt; MyInstantOrders | [src/GroupBuy.API/InstantOrderEndpoints.cs:57](../src/GroupBuy.API/InstantOrderEndpoints.cs#L57) | [src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs:92](../src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs#L92) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | InstantOrders | Marketplace | [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/instant-orders/{id:guid} | Normal API | GetInstantOrder | Customer; customer-auth | Guid id | public async Task&lt;InstantOrderResponse&gt; GetInstantOrder | [src/GroupBuy.API/InstantOrderEndpoints.cs:73](../src/GroupBuy.API/InstantOrderEndpoints.cs#L73) | [src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs:71](../src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs#L71) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | InstantOrders | Marketplace | [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/instant-orders/{id:guid}/cancel | Normal API | CancelInstantOrder | Customer; customer-auth | Guid id | public async Task&lt;InstantOrderResponse&gt; CancelInstantOrder | [src/GroupBuy.API/InstantOrderEndpoints.cs:91](../src/GroupBuy.API/InstantOrderEndpoints.cs#L91) | [src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs:110](../src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs#L110) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Terminal-state guard; duplicate handling per rail; paid instant rejected | InstantOrders | Marketplace | [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/instant-orders/{id:guid}/payment-status | Normal API | InstantPayment | Customer; customer-auth | async (Guid id | public async Task&lt;InstantPaymentStatus&gt; InstantPayment | [src/GroupBuy.API/InstantOrderEndpoints.cs:85](../src/GroupBuy.API/InstantOrderEndpoints.cs#L85) | [src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs:120](../src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs#L120) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | PhonePePaymentLinks | Marketplace | [tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/instant-orders/{id:guid}/pickup-pass | Normal API | IssueInstantPickupPass | Customer; pickup | Guid id | public async Task&lt;FulfillmentPass&gt; IssueInstantPickupPass | [src/GroupBuy.API/InstantOrderEndpoints.cs:45](../src/GroupBuy.API/InstantOrderEndpoints.cs#L45) | [src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs:53](../src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs#L53) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Non-idempotent credential rotation/cooldown; never auto-retry | See service/helper entity register | Marketplace | [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/instant-orders/{id:guid}/refunds | Normal API | InstantRefunds | Customer; customer-auth | Guid id | public async Task&lt;IReadOnlyList&lt;InstantRefundResponse&gt;&gt; InstantRefunds | [src/GroupBuy.API/InstantOrderEndpoints.cs:47](../src/GroupBuy.API/InstantOrderEndpoints.cs#L47) | [src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs:133](../src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs#L133) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | PhonePePaymentLinks, PhonePeRefundLinks | Marketplace | [tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/link/email/request | Normal API | Request | Customer; customer-auth | OtpRequest r | public async Task&lt;ChallengeResponse&gt; Request | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:24](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L24) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:43](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L43) | challenge_rate_limited | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | CustomerChallenges | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/link/email/verify | Normal API | Verify | Customer; customer-auth | OtpVerification r | public async Task&lt;object&gt; Verify | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:25](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L25) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:66](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L66) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | AuditLogs, CustomerChallenges, Users | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/link/google | Normal API | Google | Customer; customer-auth | GoogleCredential r | public async Task&lt;object&gt; Google | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:18](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L18) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:132](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L132) | authentication_unavailable | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | AuditLogs, UsersProfile | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/link/mobile/request | Normal API | Request | Customer; customer-auth | OtpRequest r | public async Task&lt;ChallengeResponse&gt; Request | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:24](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L24) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:43](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L43) | challenge_rate_limited | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | CustomerChallenges | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/link/mobile/verify | Normal API | Verify | Customer; customer-auth | OtpVerification r | public async Task&lt;object&gt; Verify | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:25](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L25) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:66](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L66) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | AuditLogs, CustomerChallenges, Users | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAccountContractTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/notifications/ | Normal API | Notifications | Authenticated; customer-auth | int? page, int? pageSize, bool? unreadOnly | public async Task&lt;PageResponse&lt;NotificationResponse&gt;&gt; Notifications | [src/GroupBuy.API/OperationsEndpoints.cs:37](../src/GroupBuy.API/OperationsEndpoints.cs#L37) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:280](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L280) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | Notifications | IOperations | [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/notifications/read-all | Normal API | ReadAllNotifications | Authenticated; customer-auth | async | public Task&lt;int&gt; ReadAllNotifications | [src/GroupBuy.API/OperationsEndpoints.cs:36](../src/GroupBuy.API/OperationsEndpoints.cs#L36) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:292](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L292) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | Notifications | Marketplace | [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/notifications/unread-count | Normal API | UnreadNotificationCount | Authenticated; customer-auth | async | public Task&lt;int&gt; UnreadNotificationCount | [src/GroupBuy.API/OperationsEndpoints.cs:35](../src/GroupBuy.API/OperationsEndpoints.cs#L35) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:290](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L290) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | Notifications | Marketplace | [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/notifications/{id:guid}/read | Normal API | ReadNotification | Authenticated; customer-auth | async (Guid id | 204 NoContent | [src/GroupBuy.API/OperationsEndpoints.cs:38](../src/GroupBuy.API/OperationsEndpoints.cs#L38) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:286](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L286) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | Notifications | IOperations | [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/orders | Normal API | MyOrders | Customer; global | [AsParameters] MyOrdersFilter filter | public async Task&lt;MyOrdersPage&gt; MyOrders | [src/GroupBuy.API/MyOrdersEndpoints.cs:10](../src/GroupBuy.API/MyOrdersEndpoints.cs#L10) | [src/GroupBuy.Infrastructure/Marketplace.MyOrders.cs:142](../src/GroupBuy.Infrastructure/Marketplace.MyOrders.cs#L142) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | PriceTiers | IMyOrders | [tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/orders/{id:guid} | Normal API | MyOrder | Customer; global | Guid id | public async Task&lt;MyOrderDetail&gt; MyOrder | [src/GroupBuy.API/MyOrdersEndpoints.cs:11](../src/GroupBuy.API/MyOrdersEndpoints.cs#L11) | [src/GroupBuy.Infrastructure/Marketplace.MyOrders.cs:172](../src/GroupBuy.Infrastructure/Marketplace.MyOrders.cs#L172) | order_not_found | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | PaymentRefunds, PriceTiers | IMyOrders | [tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6AuthorizationTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/overview | Normal API | Overview | Customer; customer-auth | No body / named-handler parameters | public async Task&lt;CustomerAccountOverview&gt; Overview | [src/GroupBuy.API/CustomerProfileEndpoints.cs:12](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L12) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:55](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L55) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | DiscoveryDemands, Notifications, PaymentOrders, Sellers | ICustomerProfile | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/pickups | Normal API | Pickups | Customer; global | int? page, int? pageSize, PickupStatus? status | public async Task&lt;PageResponse&lt;PickupDetailResponse&gt;&gt; Pickups | [src/GroupBuy.API/OperationsEndpoints.cs:29](../src/GroupBuy.API/OperationsEndpoints.cs#L29) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:197](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L197) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | IOperations | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/pickups/{id:guid} | Normal API | CustomerPickup | Customer; global | Guid id | public async Task&lt;PickupDetailResponse&gt; CustomerPickup | [src/GroupBuy.API/OperationsEndpoints.cs:30](../src/GroupBuy.API/OperationsEndpoints.cs#L30) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:195](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L195) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | IOperations | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/pickups/{id:guid}/code | Normal API | IssuePickupCode | Customer; pickup | Guid id | public async Task&lt;IssuedPickupCode&gt; IssuePickupCode | [src/GroupBuy.API/OperationsEndpoints.cs:31](../src/GroupBuy.API/OperationsEndpoints.cs#L31) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:232](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L232) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Non-idempotent credential rotation/cooldown; never auto-retry | See service/helper entity register | IOperations | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PATCH | /api/v1/me/profile | Normal API | Profile | Customer; customer-auth | ProfileCompletion r | public async Task&lt;CustomerProfile&gt; Profile | [src/GroupBuy.API/CustomerAuthenticationEndpoints.cs:16](../src/GroupBuy.API/CustomerAuthenticationEndpoints.cs#L16) | [src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs:187](../src/GroupBuy.Infrastructure/CustomerAuthenticationService.cs#L187) | invalid_name | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | UsersProfile | CustomerAuthenticationService | [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/reservations | Normal API | Reservations | Customer; global | int? page, int? pageSize | public async Task&lt;PageResponse&lt;ReservationResponse&gt;&gt; Reservations | [src/GroupBuy.API/Endpoints.cs:41](../src/GroupBuy.API/Endpoints.cs#L41) | [src/GroupBuy.Infrastructure/Marketplace.cs:199](../src/GroupBuy.Infrastructure/Marketplace.cs#L199) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | Campaigns, Reservations | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/reservations/{id:guid} | Normal API | ReservationDetail | Customer; global | Guid id | public async Task&lt;ReservationDetailResponse&gt; ReservationDetail | [src/GroupBuy.API/OperationsEndpoints.cs:28](../src/GroupBuy.API/OperationsEndpoints.cs#L28) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:176](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L176) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | Campaigns, Locations, Reservations | IOperations | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/reservations/{id:guid}/cancel | Normal API | Cancel | Customer; global | Guid id | public async Task&lt;ReservationResponse&gt; Cancel | [src/GroupBuy.API/Endpoints.cs:42](../src/GroupBuy.API/Endpoints.cs#L42) | [src/GroupBuy.Infrastructure/Marketplace.cs:205](../src/GroupBuy.Infrastructure/Marketplace.cs#L205) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Terminal-state guard; duplicate handling per rail; paid instant rejected | Reservations | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6ProjectionTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/support-tickets | Normal API | SupportTickets | Customer; customer-auth | int? page, int? pageSize | public async Task&lt;PageResponse&lt;SupportTicketResponse&gt;&gt; SupportTickets | [src/GroupBuy.API/CustomerProfileEndpoints.cs:21](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:131](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L131) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | ICustomerProfile | [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/me/support-tickets | Normal API | CreateSupportTicket | Customer; customer-auth | async (CreateSupportTicketRequest r | 201 public async Task&lt;SupportTicketResponse&gt; CreateSupportTicket | [src/GroupBuy.API/CustomerProfileEndpoints.cs:23](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L23) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:145](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L145) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | SupportTickets | ICustomerProfile | [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/me/support-tickets/{id:guid} | Normal API | SupportTicket | Customer; customer-auth | Guid id | public async Task&lt;SupportTicketResponse&gt; SupportTicket | [src/GroupBuy.API/CustomerProfileEndpoints.cs:22](../src/GroupBuy.API/CustomerProfileEndpoints.cs#L22) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:140](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L140) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | ICustomerProfile | [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/media/{id:guid} | Normal API | Read | Public; global | async(Guid id | public WorkerSnapshot Read | [src/GroupBuy.API/CatalogImageEndpoints.cs:12](../src/GroupBuy.API/CatalogImageEndpoints.cs#L12) | [src/GroupBuy.Application/WorkerHealth.cs:18](../src/GroupBuy.Application/WorkerHealth.cs#L18) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | CatalogImageService | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeCheckoutInitiationTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeCheckoutInitiationTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/TestHostDiagnostics.cs:1](../tests/GroupBuy.IntegrationTests/TestHostDiagnostics.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1); [tests/GroupBuy.UnitTests/First10ImageTests.cs:1](../tests/GroupBuy.UnitTests/First10ImageTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/admin/demand | Normal API | Demand | Admin; admin | int? page,int? pageSize | public async Task&lt;PageResponse&lt;DemandResponse&gt;&gt; Demand | [src/GroupBuy.API/PhaseOneEndpoints.cs:48](../src/GroupBuy.API/PhaseOneEndpoints.cs#L48) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:44](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L44) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | Interests | IPhaseOne | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/admin/fulfillments | Normal API | Fulfillments | Admin MFA; admin | int? page,int? pageSize,string? area,Guid? seller,Guid? campaign,FulfillmentState? state,string? kind | public async Task&lt;PageResponse&lt;FulfillmentResponse&gt;&gt; Fulfillments | [src/GroupBuy.API/PhaseOneEndpoints.cs:92](../src/GroupBuy.API/PhaseOneEndpoints.cs#L92) | [src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs:94](../src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs#L94) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/fulfillments/verify | Normal API | VerifyOpaquePass | Admin MFA; pickup | SecretRequest r | public async Task&lt;FulfillmentResponse&gt; VerifyOpaquePass | [src/GroupBuy.API/PhaseOneEndpoints.cs:91](../src/GroupBuy.API/PhaseOneEndpoints.cs#L91) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:115](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L115) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | Campaigns, OrderFulfillments, PaymentOrders, Sellers | IPhaseOne | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/admin/fulfillments/{id:guid} | Normal API | Fulfillment | Admin MFA; admin | Guid id | public async Task&lt;FulfillmentResponse&gt; Fulfillment | [src/GroupBuy.API/PhaseOneEndpoints.cs:93](../src/GroupBuy.API/PhaseOneEndpoints.cs#L93) | [src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs:91](../src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs#L91) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/fulfillments/{id:guid}/handover | Normal API | Handover | Admin MFA; pickup | Guid id,SecretRequest r | public Task&lt;FulfillmentResponse&gt; Handover | [src/GroupBuy.API/PhaseOneEndpoints.cs:97](../src/GroupBuy.API/PhaseOneEndpoints.cs#L97) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:122](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L122) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | One-time; replay conflict; read owned state after response loss | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/fulfillments/{id:guid}/redeem | Normal API | Redeem | Admin MFA; pickup | Guid id | public async Task&lt;FulfillmentResponse&gt; Redeem | [src/GroupBuy.API/PhaseOneEndpoints.cs:96](../src/GroupBuy.API/PhaseOneEndpoints.cs#L96) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:147](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L147) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | One-time; replay conflict; read owned state after response loss | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/fulfillments/{id:guid}/refund | Normal API | FulfillmentRefund | Admin; admin | async(Guid id,ReviewRequest r | 204 NoContent | [src/GroupBuy.API/PhaseOneEndpoints.cs:54](../src/GroupBuy.API/PhaseOneEndpoints.cs#L54) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:184](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L184) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | PaymentRefunds, Reservations | IPhaseOne | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/fulfillments/{id:guid}/status | Normal API | MoveFulfillment | Admin MFA; admin | Guid id,FulfillmentAction r | public async Task&lt;FulfillmentResponse&gt; MoveFulfillment | [src/GroupBuy.API/PhaseOneEndpoints.cs:94](../src/GroupBuy.API/PhaseOneEndpoints.cs#L94) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:72](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L72) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | OrderFulfillments, PaymentOrders, PaymentRefunds | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/fulfillments/{id:guid}/verify | Normal API | VerifyPass | Admin MFA; pickup | Guid id,SecretRequest r | public Task&lt;FulfillmentResponse&gt; VerifyPass | [src/GroupBuy.API/PhaseOneEndpoints.cs:95](../src/GroupBuy.API/PhaseOneEndpoints.cs#L95) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:121](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L121) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | No universal retry guarantee; inspect action | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/admin/jobs | Normal API | Jobs | Admin; admin | int? page,int? pageSize,PilotJobState? state | public async Task&lt;PageResponse&lt;PilotJobResponse&gt;&gt; Jobs | [src/GroupBuy.API/PhaseOneEndpoints.cs:46](../src/GroupBuy.API/PhaseOneEndpoints.cs#L46) | [src/GroupBuy.Infrastructure/Marketplace.PilotJobs.cs:54](../src/GroupBuy.Infrastructure/Marketplace.PilotJobs.cs#L54) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | PilotJobs | IPhaseOne | [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/jobs/{id:guid}/retry | Normal API | RetryJob | Admin; admin | async(Guid id,int expectedRetryCount | 204 NoContent | [src/GroupBuy.API/PhaseOneEndpoints.cs:47](../src/GroupBuy.API/PhaseOneEndpoints.cs#L47) | [src/GroupBuy.Infrastructure/Marketplace.PilotJobs.cs:137](../src/GroupBuy.Infrastructure/Marketplace.PilotJobs.cs#L137) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Versioned expectedRetryCount; original operation retained | PaymentWebhooks, PilotJobs | IPhaseOne | [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/admin/metrics | Normal API | Metrics | Admin; admin | No body / named-handler parameters | public async Task&lt;PilotMetrics&gt; Metrics | [src/GroupBuy.API/PhaseOneEndpoints.cs:49](../src/GroupBuy.API/PhaseOneEndpoints.cs#L49) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:206](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L206) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Read-only | AuditLogs, Campaigns, Interests, PaymentOrders, PaymentRefunds, Variants | IPhaseOne | [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/admin/orders | Normal API | Orders | Admin; admin | int? page,int? pageSize | public async Task&lt;PageResponse&lt;PaymentOrderResponse&gt;&gt; Orders | [src/GroupBuy.API/PhaseOneEndpoints.cs:50](../src/GroupBuy.API/PhaseOneEndpoints.cs#L50) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:172](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L172) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | PaymentOrders | IPhaseOne | [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/orders/{id:guid}/retry | Normal API | RetryPayment | Admin; admin | async(Guid id,int expectedRetryCount | 204 NoContent | [src/GroupBuy.API/PhaseOneEndpoints.cs:51](../src/GroupBuy.API/PhaseOneEndpoints.cs#L51) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:78](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L78) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Versioned expectedRetryCount; original operation retained | PaymentOrders, PilotJobs | IPhaseOne | [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/admin/refunds | Normal API | Refunds | Admin; admin | int? page,int? pageSize | public async Task&lt;PageResponse&lt;PaymentRefundResponse&gt;&gt; Refunds | [src/GroupBuy.API/PhaseOneEndpoints.cs:52](../src/GroupBuy.API/PhaseOneEndpoints.cs#L52) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:191](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L191) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Admin MFA/current role plus Admin(actor) | Read-only | PaymentRefunds | IPhaseOne | [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/admin/refunds/{id:guid}/retry | Normal API | RetryRefund | Admin; admin | async(Guid id,int expectedRetryCount | 204 NoContent | [src/GroupBuy.API/PhaseOneEndpoints.cs:53](../src/GroupBuy.API/PhaseOneEndpoints.cs#L53) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:195](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L195) | Common ProblemDetails plus transitive guards | Unpaged | Admin MFA/current role plus Admin(actor) | Versioned expectedRetryCount; original operation retained | PaymentOrders, PaymentRefunds, PilotJobs | IPhaseOne | [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/campaigns | Normal API | Campaigns | Public; global | int? page,int? pageSize | public async Task&lt;PageResponse&lt;CampaignResponse&gt;&gt; Campaigns | [src/GroupBuy.API/PhaseOneEndpoints.cs:15](../src/GroupBuy.API/PhaseOneEndpoints.cs#L15) | [src/GroupBuy.Infrastructure/Marketplace.cs:116](../src/GroupBuy.Infrastructure/Marketplace.cs#L116) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/campaigns/{id:guid} | Normal API | Campaign | Public; global | Guid id | public async Task&lt;CampaignResponse&gt; Campaign | [src/GroupBuy.API/PhaseOneEndpoints.cs:16](../src/GroupBuy.API/PhaseOneEndpoints.cs#L16) | [src/GroupBuy.Infrastructure/Marketplace.cs:120](../src/GroupBuy.Infrastructure/Marketplace.cs#L120) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/customer/fulfillments | Normal API | Fulfillments | Customer; global | int? page,int? pageSize | public async Task&lt;PageResponse&lt;FulfillmentResponse&gt;&gt; Fulfillments | [src/GroupBuy.API/PhaseOneEndpoints.cs:35](../src/GroupBuy.API/PhaseOneEndpoints.cs#L35) | [src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs:94](../src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs#L94) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/customer/fulfillments/{id:guid} | Normal API | Fulfillment | Customer; global | Guid id | public async Task&lt;FulfillmentResponse&gt; Fulfillment | [src/GroupBuy.API/PhaseOneEndpoints.cs:36](../src/GroupBuy.API/PhaseOneEndpoints.cs#L36) | [src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs:91](../src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs#L91) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/fulfillments/{id:guid}/confirm-choice | Normal API | ConfirmChoice | Customer; global | Guid id | public async Task&lt;FulfillmentResponse&gt; ConfirmChoice | [src/GroupBuy.API/PhaseOneEndpoints.cs:37](../src/GroupBuy.API/PhaseOneEndpoints.cs#L37) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:68](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L68) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/fulfillments/{id:guid}/pass | Normal API | IssuePass | Customer; pickup | Guid id | public async Task&lt;FulfillmentPass&gt; IssuePass | [src/GroupBuy.API/PhaseOneEndpoints.cs:38](../src/GroupBuy.API/PhaseOneEndpoints.cs#L38) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:96](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L96) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Non-idempotent credential rotation/cooldown; never auto-retry | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/customer/interests | Normal API | Interests | Customer; global | int? page,int? pageSize | public async Task&lt;PageResponse&lt;InterestResponse&gt;&gt; Interests | [src/GroupBuy.API/PhaseOneEndpoints.cs:19](../src/GroupBuy.API/PhaseOneEndpoints.cs#L19) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:39](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L39) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | Interests | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/interests | Normal API | Interest | Customer; global | InterestRequest r | public async Task&lt;InterestResponse&gt; Interest | [src/GroupBuy.API/PhaseOneEndpoints.cs:20](../src/GroupBuy.API/PhaseOneEndpoints.cs#L20) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:22](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L22) | demand_closed | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | Interests, Products | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module3DemandTests.cs:1](../tests/GroupBuy.IntegrationTests/Module3DemandTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/interests/withdraw | Normal API | Interest | Customer; global | InterestRequest r | public async Task&lt;InterestResponse&gt; Interest | [src/GroupBuy.API/PhaseOneEndpoints.cs:21](../src/GroupBuy.API/PhaseOneEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:22](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L22) | demand_closed | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | Interests, Products | IPhaseOne | [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/customer/orders | Normal API | Orders | Customer; global | int? page,int? pageSize | public async Task&lt;PageResponse&lt;PaymentOrderResponse&gt;&gt; Orders | [src/GroupBuy.API/PhaseOneEndpoints.cs:23](../src/GroupBuy.API/PhaseOneEndpoints.cs#L23) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:172](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L172) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Current subject and owned-row predicate; private foreign ID 404 | Read-only | PaymentOrders | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupRefundTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupRefundTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeLegacyIsolationTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeLegacyIsolationTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentRecoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeRefundLimitTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeRefundLimitTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeRefundWorkerTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeRefundWorkerTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/orders | Normal API | Join | Customer; checkout | PaymentOrderRequest r | public Task&lt;PaymentOrderResponse&gt; Join | [src/GroupBuy.API/PhaseOneEndpoints.cs:22](../src/GroupBuy.API/PhaseOneEndpoints.cs#L22) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:89](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L89) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/AdminSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs:1](../tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs#L1); [tests/GroupBuy.IntegrationTests/ExceptionRedactionTests.cs:1](../tests/GroupBuy.IntegrationTests/ExceptionRedactionTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalMetricsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PaymentGatewayTests.cs:1](../tests/GroupBuy.IntegrationTests/PaymentGatewayTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupRefundTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupRefundTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeLegacyIsolationTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeLegacyIsolationTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentRecoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePePaymentStatusApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeRefundLimitTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeRefundLimitTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeRefundWorkerTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeRefundWorkerTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/customer/orders/{id:guid} | Normal API | Order | Customer; global | Guid id | public async Task&lt;PaymentOrderResponse&gt; Order | [src/GroupBuy.API/PhaseOneEndpoints.cs:24](../src/GroupBuy.API/PhaseOneEndpoints.cs#L24) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:171](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L171) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/orders/{id:guid}/cancel | Normal API | Cancel | Customer; global | async(Guid id | 204 NoContent | [src/GroupBuy.API/PhaseOneEndpoints.cs:34](../src/GroupBuy.API/PhaseOneEndpoints.cs#L34) | [src/GroupBuy.Infrastructure/Marketplace.cs:205](../src/GroupBuy.Infrastructure/Marketplace.cs#L205) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Terminal-state guard; duplicate handling per rail; paid instant rejected | Reservations | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/orders/{id:guid}/checkout | Normal API | InitiatePhonePeGroupCheckout | Customer; checkout | No body; id route (Guid), injected services in named handler | 200 PhonePeCheckoutResult / 202 initiating-or-unknown; 400/404/409/503 | [src/GroupBuy.API/PhaseOneEndpoints.cs:31](../src/GroupBuy.API/PhaseOneEndpoints.cs#L31) | [src/GroupBuy.API/PhaseOneEndpoints.cs:57](../src/GroupBuy.API/PhaseOneEndpoints.cs#L57) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | src/GroupBuy.API/PhaseOneEndpoints.cs | [tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeGroupCheckoutApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/orders/{id:guid}/confirm | Normal API | ConfirmPayment | Customer; global | Guid id,CheckoutConfirmation r | public async Task&lt;PaymentOrderResponse&gt; ConfirmPayment | [src/GroupBuy.API/PhaseOneEndpoints.cs:32](../src/GroupBuy.API/PhaseOneEndpoints.cs#L32) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:176](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L176) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/customer/orders/{id:guid}/payment-status | Normal API | Order | Customer; customer-auth | async (Guid id | public async Task&lt;PaymentOrderResponse&gt; Order | [src/GroupBuy.API/PhaseOneEndpoints.cs:25](../src/GroupBuy.API/PhaseOneEndpoints.cs#L25) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:171](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L171) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/customer/orders/{id:guid}/sandbox | Normal API | SandboxPay | Customer; global | Guid id,bool success | public async Task&lt;PaymentOrderResponse&gt; SandboxPay | [src/GroupBuy.API/PhaseOneEndpoints.cs:33](../src/GroupBuy.API/PhaseOneEndpoints.cs#L33) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:187](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L187) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | No universal retry guarantee; inspect action | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/options | Normal API | Options | Public; global | No body / named-handler parameters | public PilotOptions Options | [src/GroupBuy.API/PhaseOneEndpoints.cs:14](../src/GroupBuy.API/PhaseOneEndpoints.cs#L14) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:20](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L20) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IPhaseOne | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/payments/webhook | Normal API | Webhook | Public; global | async | public async Task Webhook | [src/GroupBuy.API/PhaseOneEndpoints.cs:17](../src/GroupBuy.API/PhaseOneEndpoints.cs#L17) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:196](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L196) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | No universal retry guarantee; inspect action | PaymentWebhooks | IPhaseOne | [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/seller/campaigns/{id:guid}/finalize | Normal API | Finalize | Seller; global | Guid id | public async Task&lt;TierCampaignResponse&gt; Finalize | [src/GroupBuy.API/PhaseOneEndpoints.cs:42](../src/GroupBuy.API/PhaseOneEndpoints.cs#L42) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:13](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L13) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Locations, OrderFulfillments, PaymentOrders, Pickups, PriceTiers, Reservations, UsersProfile | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs:1](../tests/GroupBuy.IntegrationTests/Module5CheckoutTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6StateTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6StateTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs:1](../tests/GroupBuy.IntegrationTests/PilotReliabilityTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/seller/campaigns/{id:guid}/rescue | Normal API | Rescue | Seller; global | Guid id,RescueRequest r | public async Task&lt;TierCampaignResponse&gt; Rescue | [src/GroupBuy.API/PhaseOneEndpoints.cs:43](../src/GroupBuy.API/PhaseOneEndpoints.cs#L43) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:46](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L46) | invalid_rescue | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Interests, PaymentOrders, Variants | IPhaseOne | [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/mvp/seller/campaigns/{id:guid}/tiers | Normal API | ConfigureTiers | Seller; global | Guid id,TierConfigurationRequest r | public async Task&lt;TierCampaignResponse&gt; ConfigureTiers | [src/GroupBuy.API/PhaseOneEndpoints.cs:41](../src/GroupBuy.API/PhaseOneEndpoints.cs#L41) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:56](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L56) | invalid_tiers | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | PriceTiers | IPhaseOne | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/seller/demand | Normal API | Demand | Seller; global | int? page,int? pageSize | public async Task&lt;PageResponse&lt;DemandResponse&gt;&gt; Demand | [src/GroupBuy.API/PhaseOneEndpoints.cs:40](../src/GroupBuy.API/PhaseOneEndpoints.cs#L40) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs:44](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.cs#L44) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Interests | IPhaseOne | [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/seller/fulfillments | Normal API | Fulfillments | Seller; global | int? page,int? pageSize,string? area,Guid? seller,Guid? campaign,FulfillmentState? state,string? kind | public async Task&lt;PageResponse&lt;FulfillmentResponse&gt;&gt; Fulfillments | [src/GroupBuy.API/PhaseOneEndpoints.cs:92](../src/GroupBuy.API/PhaseOneEndpoints.cs#L92) | [src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs:94](../src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs#L94) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/seller/fulfillments/verify | Normal API | VerifyOpaquePass | Seller; pickup | SecretRequest r | public async Task&lt;FulfillmentResponse&gt; VerifyOpaquePass | [src/GroupBuy.API/PhaseOneEndpoints.cs:91](../src/GroupBuy.API/PhaseOneEndpoints.cs#L91) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:115](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L115) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Campaigns, OrderFulfillments, PaymentOrders, Sellers | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/mvp/seller/fulfillments/{id:guid} | Normal API | Fulfillment | Seller; global | Guid id | public async Task&lt;FulfillmentResponse&gt; Fulfillment | [src/GroupBuy.API/PhaseOneEndpoints.cs:93](../src/GroupBuy.API/PhaseOneEndpoints.cs#L93) | [src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs:91](../src/GroupBuy.Infrastructure/Marketplace.FulfillmentQueries.cs#L91) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/seller/fulfillments/{id:guid}/handover | Normal API | Handover | Seller; pickup | Guid id,SecretRequest r | public Task&lt;FulfillmentResponse&gt; Handover | [src/GroupBuy.API/PhaseOneEndpoints.cs:97](../src/GroupBuy.API/PhaseOneEndpoints.cs#L97) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:122](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L122) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | One-time; replay conflict; read owned state after response loss | See service/helper entity register | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/seller/fulfillments/{id:guid}/redeem | Normal API | Redeem | Seller; pickup | Guid id | public async Task&lt;FulfillmentResponse&gt; Redeem | [src/GroupBuy.API/PhaseOneEndpoints.cs:96](../src/GroupBuy.API/PhaseOneEndpoints.cs#L96) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:147](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L147) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | One-time; replay conflict; read owned state after response loss | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/seller/fulfillments/{id:guid}/status | Normal API | MoveFulfillment | Seller; global | Guid id,FulfillmentAction r | public async Task&lt;FulfillmentResponse&gt; MoveFulfillment | [src/GroupBuy.API/PhaseOneEndpoints.cs:94](../src/GroupBuy.API/PhaseOneEndpoints.cs#L94) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:72](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L72) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | OrderFulfillments, PaymentOrders, PaymentRefunds | IPhaseOne | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs:1](../tests/GroupBuy.IntegrationTests/Module6MyOrdersTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/mvp/seller/fulfillments/{id:guid}/verify | Normal API | VerifyPass | Seller; pickup | Guid id,SecretRequest r | public Task&lt;FulfillmentResponse&gt; VerifyPass | [src/GroupBuy.API/PhaseOneEndpoints.cs:95](../src/GroupBuy.API/PhaseOneEndpoints.cs#L95) | [src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs:121](../src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs#L121) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | See service/helper entity register | IPhaseOne | [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/products | Normal API | Products | Public; global | int? page, int? pageSize | internal IQueryable&lt;Product&gt; Products | [src/GroupBuy.API/Endpoints.cs:28](../src/GroupBuy.API/Endpoints.cs#L28) | [src/GroupBuy.Infrastructure/DiscoveryQueries.cs:50](../src/GroupBuy.Infrastructure/DiscoveryQueries.cs#L50) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | Categories, Locations, Sellers, UsersProfile, Variants | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/products/{id:guid} | Normal API | Product | Public; global | Guid id | internal static async Task&lt;DiscoveryDemand?&gt; Product | [src/GroupBuy.API/Endpoints.cs:29](../src/GroupBuy.API/Endpoints.cs#L29) | [src/GroupBuy.Infrastructure/DemandPersistence.cs:16](../src/GroupBuy.Infrastructure/DemandPersistence.cs#L16) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | Add, DiscoveryDemands | IMarketplace | [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1); [tests/GroupBuy.UnitTests/DemandInputTests.cs:1](../tests/GroupBuy.UnitTests/DemandInputTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/campaigns | Normal API | SellerCampaigns | Seller; global | int? page, int? pageSize, CampaignStatus? status | public async Task&lt;PageResponse&lt;OperationCampaignResponse&gt;&gt; SellerCampaigns | [src/GroupBuy.API/OperationsEndpoints.cs:16](../src/GroupBuy.API/OperationsEndpoints.cs#L16) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:72](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L72) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Campaigns | IOperations | [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/campaigns/{id:guid}/confirm | Normal API | Decide | Seller; global | Guid id, DecisionRequest r | public async Task&lt;OperationCampaignResponse&gt; Decide | [src/GroupBuy.API/OperationsEndpoints.cs:21](../src/GroupBuy.API/OperationsEndpoints.cs#L21) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:117](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L117) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Persisted intent key/snapshot; same intent recovers, mismatch conflicts | Inventories, Locations, Pickups, Reservations | IOperations | [tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs:1](../tests/GroupBuy.IntegrationTests/MarketplaceJourneyTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/campaigns/{id:guid}/performance | Normal API | CampaignPerformance | Seller; global | Guid id | public async Task&lt;CampaignPerformanceResponse&gt; CampaignPerformance | [src/GroupBuy.API/OperationsEndpoints.cs:17](../src/GroupBuy.API/OperationsEndpoints.cs#L17) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:107](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L107) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Campaigns, Reservations | IOperations | [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/campaigns/{id:guid}/reject | Normal API | Decide | Seller; global | Guid id, DecisionRequest r | public async Task&lt;OperationCampaignResponse&gt; Decide | [src/GroupBuy.API/OperationsEndpoints.cs:22](../src/GroupBuy.API/OperationsEndpoints.cs#L22) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:117](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L117) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Persisted intent key/snapshot; same intent recovers, mismatch conflicts | Inventories, Locations, Pickups, Reservations | IOperations | [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/campaigns/{id:guid}/reservations | Normal API | SellerReservations | Seller; global | Guid id, int? page, int? pageSize, ReservationStatus? status | public async Task&lt;PageResponse&lt;SellerReservationResponse&gt;&gt; SellerReservations | [src/GroupBuy.API/OperationsEndpoints.cs:18](../src/GroupBuy.API/OperationsEndpoints.cs#L18) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:92](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L92) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Campaigns, Reservations | IOperations | [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/commerce | Normal API | Overview | Seller; customer-auth | No body / named-handler parameters | public async Task&lt;CustomerAccountOverview&gt; Overview | [src/GroupBuy.API/SellerCommerceEndpoints.cs:15](../src/GroupBuy.API/SellerCommerceEndpoints.cs#L15) | [src/GroupBuy.Infrastructure/CustomerProfileService.cs:55](../src/GroupBuy.Infrastructure/CustomerProfileService.cs#L55) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | DiscoveryDemands, Notifications, PaymentOrders, Sellers | ISellerCommerce | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/dashboard | Normal API | Dashboard | Authenticated; global | No body / named-handler parameters | public async Task&lt;DashboardResponse&gt; Dashboard | [src/GroupBuy.API/Endpoints.cs:27](../src/GroupBuy.API/Endpoints.cs#L27) | [src/GroupBuy.Infrastructure/Marketplace.cs:83](../src/GroupBuy.Infrastructure/Marketplace.cs#L83) | Common ProblemDetails plus transitive guards | Unpaged | Current subject and owned-row predicate; private foreign ID 404 | Read-only | Campaigns, Products, Reservations | IMarketplace | [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/dashboard/summary | Normal API | SellerSummary | Seller; global | No body / named-handler parameters | public async Task&lt;SellerSummaryResponse&gt; SellerSummary | [src/GroupBuy.API/OperationsEndpoints.cs:15](../src/GroupBuy.API/OperationsEndpoints.cs#L15) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:79](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L79) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Campaigns, Products, Reservations | IOperations | [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/demand-opportunities | Normal API | Opportunities | Seller; global | int? page, int? pageSize, string serviceArea | public async Task&lt;PageResponse&lt;DemandOpportunity&gt;&gt; Opportunities | [src/GroupBuy.API/GroupDealEndpoints.cs:16](../src/GroupBuy.API/GroupDealEndpoints.cs#L16) | [src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs:86](../src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs#L86) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | DiscoveryDemands, Interests, UsersProfile | IGroupDeals | [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/group-buys | Normal API | SaveCampaign | Seller; global | async (CampaignRequest r | 201 public async Task&lt;CampaignResponse&gt; SaveCampaign | [src/GroupBuy.API/Endpoints.cs:36](../src/GroupBuy.API/Endpoints.cs#L36) | [src/GroupBuy.Infrastructure/Marketplace.cs:130](../src/GroupBuy.Infrastructure/Marketplace.cs#L130) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Campaigns | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/group-buys/{id:guid} | Normal API | SaveCampaign | Seller; global | Guid id, CampaignRequest r | public async Task&lt;CampaignResponse&gt; SaveCampaign | [src/GroupBuy.API/Endpoints.cs:37](../src/GroupBuy.API/Endpoints.cs#L37) | [src/GroupBuy.Infrastructure/Marketplace.cs:130](../src/GroupBuy.Infrastructure/Marketplace.cs#L130) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Campaigns | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/group-buys/{id:guid}/demand-offer | Normal API | LinkDemandOffer | Seller; global | Guid id, LinkDemandOfferRequest r | public async Task&lt;CampaignResponse&gt; LinkDemandOffer | [src/GroupBuy.API/GroupDealEndpoints.cs:17](../src/GroupBuy.API/GroupDealEndpoints.cs#L17) | [src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs:65](../src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs#L65) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Products, UsersProfile, Variants | IGroupDeals | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/group-buys/{id:guid}/offer | Normal API | Offer | Seller; global | Guid id | public async Task&lt;GroupDealOffer&gt; Offer | [src/GroupBuy.API/GroupDealEndpoints.cs:14](../src/GroupBuy.API/GroupDealEndpoints.cs#L14) | [src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs:16](../src/GroupBuy.Infrastructure/Marketplace.GroupDeals.cs#L16) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Campaigns, PriceTiers, Products, Sellers, Variants | IGroupDeals | [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/group-buys/{id:guid}/submit | Normal API | Submit | Seller; global | Guid id | public async Task&lt;CampaignResponse&gt; Submit | [src/GroupBuy.API/Endpoints.cs:38](../src/GroupBuy.API/Endpoints.cs#L38) | [src/GroupBuy.Infrastructure/Marketplace.cs:145](../src/GroupBuy.Infrastructure/Marketplace.cs#L145) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | See service/helper entity register | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/group-buys/{id:guid}/transition | Normal API | Transition | Seller; global | Guid id, TransitionRequest r | public async Task&lt;CampaignResponse&gt; Transition | [src/GroupBuy.API/Endpoints.cs:39](../src/GroupBuy.API/Endpoints.cs#L39) | [src/GroupBuy.Infrastructure/Marketplace.cs:157](../src/GroupBuy.Infrastructure/Marketplace.cs#L157) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Pickups | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/instant-orders | Normal API | SellerInstantOrders | Seller; pickup | int? page, int? pageSize | public async Task&lt;PageResponse&lt;InstantOrderResponse&gt;&gt; SellerInstantOrders | [src/GroupBuy.API/InstantOrderEndpoints.cs:50](../src/GroupBuy.API/InstantOrderEndpoints.cs#L50) | [src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs:11](../src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs#L11) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | InstantOrders | Marketplace | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/instant-orders/{id:guid}/ready | Normal API | ReadyInstantPickup | Seller; pickup | Guid id | public async Task&lt;InstantOrderResponse&gt; ReadyInstantPickup | [src/GroupBuy.API/InstantOrderEndpoints.cs:52](../src/GroupBuy.API/InstantOrderEndpoints.cs#L52) | [src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs:37](../src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs#L37) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Repeated ready retains original timestamp | See service/helper entity register | Marketplace | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/instant-orders/{id:guid}/redeem | Normal API | RedeemInstantPickup | Seller; pickup | Guid id, SecretRequest r | public async Task&lt;InstantOrderResponse&gt; RedeemInstantPickup | [src/GroupBuy.API/InstantOrderEndpoints.cs:54](../src/GroupBuy.API/InstantOrderEndpoints.cs#L54) | [src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs:78](../src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs#L78) | invalid_pass | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | One-time; replay conflict; read owned state after response loss | Inventories | Marketplace | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs:1](../tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/inventory | Normal API | SellerInventory | Seller; global | int? page, int? pageSize | public async Task&lt;PageResponse&lt;InventoryResponse&gt;&gt; SellerInventory | [src/GroupBuy.API/OperationsEndpoints.cs:19](../src/GroupBuy.API/OperationsEndpoints.cs#L19) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:62](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L62) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Inventories, Products, Variants | IOperations | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/inventory/{id:guid} | Normal API | UpdateInventory | Seller; global | Guid id, InventoryRequest r | public async Task&lt;InventoryResponse&gt; UpdateInventory | [src/GroupBuy.API/OperationsEndpoints.cs:20](../src/GroupBuy.API/OperationsEndpoints.cs#L20) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:35](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L35) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Version plus seller lock; stale version conflicts | Campaigns, Inventories, Products, Variants | IOperations | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/pickups | Normal API | Pickups | Seller; global | int? page, int? pageSize, PickupStatus? status | public async Task&lt;PageResponse&lt;PickupDetailResponse&gt;&gt; Pickups | [src/GroupBuy.API/OperationsEndpoints.cs:23](../src/GroupBuy.API/OperationsEndpoints.cs#L23) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:197](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L197) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | See service/helper entity register | IOperations | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/pickups/{id:guid} | Normal API | SellerPickup | Seller; global | Guid id | public async Task&lt;PickupDetailResponse&gt; SellerPickup | [src/GroupBuy.API/OperationsEndpoints.cs:24](../src/GroupBuy.API/OperationsEndpoints.cs#L24) | [src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs:66](../src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs#L66) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Sellers | IOperations | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/pickups/{id:guid}/collect | Normal API | CollectPickup | Seller; pickup | Guid id, PickupCodeRequest r | public async Task&lt;PickupDetailResponse&gt; CollectPickup | [src/GroupBuy.API/OperationsEndpoints.cs:26](../src/GroupBuy.API/OperationsEndpoints.cs#L26) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:244](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L244) | invalid_pickup_code | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | One-time; replay conflict; read owned state after response loss | Inventories, Reservations | IOperations | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/pickups/{id:guid}/ready | Normal API | ReadyPickup | Seller; global | Guid id | public async Task&lt;PickupDetailResponse&gt; ReadyPickup | [src/GroupBuy.API/OperationsEndpoints.cs:25](../src/GroupBuy.API/OperationsEndpoints.cs#L25) | [src/GroupBuy.Infrastructure/Marketplace.Operations.cs:219](../src/GroupBuy.Infrastructure/Marketplace.Operations.cs#L219) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | Repeated ready retains original timestamp | See service/helper entity register | IOperations | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhaseOneTests.cs:1](../tests/GroupBuy.IntegrationTests/PhaseOneTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/products | Normal API | SellerProducts | Seller; global | int? page, int? pageSize, GroupBuy.Domain.ResourceStatus? status | public async Task&lt;PageResponse&lt;SellerProductResponse&gt;&gt; SellerProducts | [src/GroupBuy.API/Endpoints.cs:31](../src/GroupBuy.API/Endpoints.cs#L31) | [src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs:24](../src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs#L24) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | OwnedSeller/seller predicate and eligibility; foreign 404 | Read-only | Products | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/products | Normal API | SaveProduct | Seller; global | async (ProductRequest r | 201 public async Task&lt;ProductResponse&gt; SaveProduct | [src/GroupBuy.API/Endpoints.cs:30](../src/GroupBuy.API/Endpoints.cs#L30) | [src/GroupBuy.Infrastructure/Marketplace.cs:94](../src/GroupBuy.Infrastructure/Marketplace.cs#L94) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Campaigns, Categories, Inventories, Products, Variants | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerAuthenticationTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/products/{id:guid} | Normal API | SaveProduct | Seller; global | Guid id, ProductRequest r | public async Task&lt;ProductResponse&gt; SaveProduct | [src/GroupBuy.API/Endpoints.cs:33](../src/GroupBuy.API/Endpoints.cs#L33) | [src/GroupBuy.Infrastructure/Marketplace.cs:94](../src/GroupBuy.Infrastructure/Marketplace.cs#L94) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Campaigns, Categories, Inventories, Products, Variants | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| DELETE | /api/v1/seller/products/{id:guid}/images/{slot:int} | Normal API | Change | Seller; customer-auth | async(Guid id,int slot | 204 NoContent | [src/GroupBuy.API/CatalogImageEndpoints.cs:17](../src/GroupBuy.API/CatalogImageEndpoints.cs#L17) | [src/GroupBuy.Infrastructure/CatalogImageService.cs:11](../src/GroupBuy.Infrastructure/CatalogImageService.cs#L11) | forbidden, invalid_image_kind, invalid_image_metadata, media_unconfigured, not_found | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | AuditLogs, CatalogImages, Categories, Products, Sellers, UsersProfile | CatalogImageService | [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/products/{id:guid}/images/{slot:int} | Normal API | Upload | Seller; customer-auth | Raw image/png body; route owner/slot, optional altText query; advertised 2 MiB conflicts with global 64 KiB | private static async Task&lt;IResult&gt; Upload | [src/GroupBuy.API/CatalogImageEndpoints.cs:16](../src/GroupBuy.API/CatalogImageEndpoints.cs#L16) | [src/GroupBuy.API/CatalogImageEndpoints.cs:27](../src/GroupBuy.API/CatalogImageEndpoints.cs#L27) | image_too_large, unsupported_image_format | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | See service/helper entity register | CatalogImageService | [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs:1](../tests/GroupBuy.IntegrationTests/First10MediaApiTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/products/{id:guid}/status | Normal API | SetProductStatus | Seller; global | Guid id, ProductStatusRequest r | public async Task&lt;SellerProductResponse&gt; SetProductStatus | [src/GroupBuy.API/Endpoints.cs:32](../src/GroupBuy.API/Endpoints.cs#L32) | [src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs:34](../src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs#L34) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Campaigns, Categories, Pickups, Products, Reservations, Variants | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/seller/profile | Normal API | SellerProfile | Authenticated; global | No body / named-handler parameters | public async Task&lt;SellerPrivateProfileResponse&gt; SellerProfile | [src/GroupBuy.API/Endpoints.cs:24](../src/GroupBuy.API/Endpoints.cs#L24) | [src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs:9](../src/GroupBuy.Infrastructure/Marketplace.SellerManagement.cs#L9) | Common ProblemDetails plus transitive guards | Unpaged | Authenticated onboarding binds current subject; foreign/admin ownership denied | Read-only | Locations, Sellers | IMarketplace | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/seller/profile | Normal API | SaveSeller | Authenticated; global | async (SellerRequest r | 201 public async Task&lt;SellerResponse&gt; SaveSeller | [src/GroupBuy.API/Endpoints.cs:25](../src/GroupBuy.API/Endpoints.cs#L25) | [src/GroupBuy.Infrastructure/Marketplace.cs:65](../src/GroupBuy.Infrastructure/Marketplace.cs#L65) | Common ProblemDetails plus transitive guards | Unpaged | Authenticated onboarding binds current subject; foreign/admin ownership denied | No universal retry guarantee; inspect action | Locations, Sellers | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/profile | Normal API | SaveSeller | Authenticated; global | SellerRequest r | public async Task&lt;SellerResponse&gt; SaveSeller | [src/GroupBuy.API/Endpoints.cs:26](../src/GroupBuy.API/Endpoints.cs#L26) | [src/GroupBuy.Infrastructure/Marketplace.cs:65](../src/GroupBuy.Infrastructure/Marketplace.cs#L65) | Common ProblemDetails plus transitive guards | Unpaged | Authenticated onboarding binds current subject; foreign/admin ownership denied | No universal retry guarantee; inspect action | Locations, Sellers | IMarketplace | [tests/GroupBuy.IntegrationTests/AdministrationTests.cs:1](../tests/GroupBuy.IntegrationTests/AdministrationTests.cs#L1); [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1); [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs:1](../tests/GroupBuy.IntegrationTests/Module4GroupDealTests.cs#L1); [tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs:1](../tests/GroupBuy.IntegrationTests/Module7FulfillmentTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationsTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationsTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| DELETE | /api/v1/seller/profile/banner | Normal API | Change | Seller; customer-auth | async | 204 NoContent | [src/GroupBuy.API/CatalogImageEndpoints.cs:20](../src/GroupBuy.API/CatalogImageEndpoints.cs#L20) | [src/GroupBuy.Infrastructure/CatalogImageService.cs:11](../src/GroupBuy.Infrastructure/CatalogImageService.cs#L11) | forbidden, invalid_image_kind, invalid_image_metadata, media_unconfigured, not_found | Unpaged | Authenticated onboarding binds current subject; foreign/admin ownership denied | No universal retry guarantee; inspect action | AuditLogs, CatalogImages, Categories, Products, Sellers, UsersProfile | CatalogImageService | [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/profile/banner | Normal API | Upload | Seller; customer-auth | Raw image/png body; route owner/slot, optional altText query; advertised 2 MiB conflicts with global 64 KiB | private static async Task&lt;IResult&gt; Upload | [src/GroupBuy.API/CatalogImageEndpoints.cs:19](../src/GroupBuy.API/CatalogImageEndpoints.cs#L19) | [src/GroupBuy.API/CatalogImageEndpoints.cs:27](../src/GroupBuy.API/CatalogImageEndpoints.cs#L27) | image_too_large, unsupported_image_format | Unpaged | Authenticated onboarding binds current subject; foreign/admin ownership denied | No universal retry guarantee; inspect action | See service/helper entity register | CatalogImageService | [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| DELETE | /api/v1/seller/profile/logo | Normal API | Change | Seller; customer-auth | async | 204 NoContent | [src/GroupBuy.API/CatalogImageEndpoints.cs:20](../src/GroupBuy.API/CatalogImageEndpoints.cs#L20) | [src/GroupBuy.Infrastructure/CatalogImageService.cs:11](../src/GroupBuy.Infrastructure/CatalogImageService.cs#L11) | forbidden, invalid_image_kind, invalid_image_metadata, media_unconfigured, not_found | Unpaged | Authenticated onboarding binds current subject; foreign/admin ownership denied | No universal retry guarantee; inspect action | AuditLogs, CatalogImages, Categories, Products, Sellers, UsersProfile | CatalogImageService | [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/profile/logo | Normal API | Upload | Seller; customer-auth | Raw image/png body; route owner/slot, optional altText query; advertised 2 MiB conflicts with global 64 KiB | private static async Task&lt;IResult&gt; Upload | [src/GroupBuy.API/CatalogImageEndpoints.cs:19](../src/GroupBuy.API/CatalogImageEndpoints.cs#L19) | [src/GroupBuy.API/CatalogImageEndpoints.cs:27](../src/GroupBuy.API/CatalogImageEndpoints.cs#L27) | image_too_large, unsupported_image_format | Unpaged | Authenticated onboarding binds current subject; foreign/admin ownership denied | No universal retry guarantee; inspect action | See service/helper entity register | CatalogImageService | [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| PUT | /api/v1/seller/variants/{id:guid}/instant-price | Normal API | SetInstantPrice | Seller; customer-auth | Guid id, InstantPriceRequest request | public async Task&lt;InstantOfferResponse&gt; SetInstantPrice | [src/GroupBuy.API/InstantPricingEndpoints.cs:13](../src/GroupBuy.API/InstantPricingEndpoints.cs#L13) | [src/GroupBuy.Infrastructure/Marketplace.InstantPricing.cs:11](../src/GroupBuy.Infrastructure/Marketplace.InstantPricing.cs#L11) | Common ProblemDetails plus transitive guards | Unpaged | OwnedSeller/seller predicate and eligibility; foreign 404 | No universal retry guarantee; inspect action | Variants | Marketplace | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/sellers | Normal API | Sellers | Public; global | async ([AsParameters] DiscoveryFilter filter, int? page, int? pageSize | 200 PageResponse&lt;LocalSeller&gt; with discovery filters; otherwise PageResponse&lt;SellerResponse&gt; | [src/GroupBuy.API/Endpoints.cs:18](../src/GroupBuy.API/Endpoints.cs#L18) | [src/GroupBuy.Infrastructure/DiscoveryCatalog.cs:36](../src/GroupBuy.Infrastructure/DiscoveryCatalog.cs#L36) | Common ProblemDetails plus transitive guards | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | Locations | IMarketplace, IDiscovery | [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/sellers/{id:guid} | Normal API | Seller | Public; global | Guid id | public async Task&lt;SellerResponse&gt; Seller | [src/GroupBuy.API/Endpoints.cs:22](../src/GroupBuy.API/Endpoints.cs#L22) | [src/GroupBuy.Infrastructure/Marketplace.cs:64](../src/GroupBuy.Infrastructure/Marketplace.cs#L64) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | IMarketplace | [tests/GroupBuy.IntegrationTests/SellerManagementTests.cs:1](../tests/GroupBuy.IntegrationTests/SellerManagementTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/storefronts/{sellerId:guid} | Normal API | Storefront | Public; global | Guid sellerId, string? postalCode, string? serviceArea, Guid? categoryId, string? search, decimal? minPrice, decimal? maxPrice, string? sort, bool? inStockOnly, int? page, int? pageSize | public async Task&lt;SellerStorefront&gt; Storefront | [src/GroupBuy.API/SellerCommerceEndpoints.cs:10](../src/GroupBuy.API/SellerCommerceEndpoints.cs#L10) | [src/GroupBuy.Infrastructure/SellerCommerceService.cs:27](../src/GroupBuy.Infrastructure/SellerCommerceService.cs#L27) | invalid_page | page/pageSize if present; default/bounds above | Public eligible projection | Read-only | Categories, Variants | ISellerCommerce | [tests/GroupBuy.IntegrationTests/CiRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CiRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /api/v1/variants/{id:guid}/instant-offer | Normal API | InstantOffer | Public; global | Guid id | public async Task&lt;InstantOfferResponse&gt; InstantOffer | [src/GroupBuy.API/InstantPricingEndpoints.cs:16](../src/GroupBuy.API/InstantPricingEndpoints.cs#L16) | [src/GroupBuy.Infrastructure/Marketplace.InstantPricing.cs:28](../src/GroupBuy.Infrastructure/Marketplace.InstantPricing.cs#L28) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | Locations, Sellers, UsersProfile, Variants | Marketplace | [tests/CustomerJourneyHarness/Phase4BrowserHarness.cs:1](../tests/CustomerJourneyHarness/Phase4BrowserHarness.cs#L1); [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:1](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L1); [tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/First10DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs#L1); [tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs:1](../tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| POST | /api/v1/webhooks/phonepe | Normal API | ReceiveWebhookAsync | Public bearer layer; authenticated PhonePe webhook header; global | PhonePeWebhookPayload JSON; provider Authorization header | private static async Task&lt;IResult&gt; ReceiveWebhookAsync | [src/GroupBuy.API/PhonePeWebhookEndpoints.cs:15](../src/GroupBuy.API/PhonePeWebhookEndpoints.cs#L15) | [src/GroupBuy.API/PhonePeWebhookEndpoints.cs:24](../src/GroupBuy.API/PhonePeWebhookEndpoints.cs#L24) | Common ProblemDetails plus transitive guards | Unpaged | Provider-authenticated event; local provider reference/amount/currency matched during reconciliation | No universal retry guarantee; inspect action | See service/helper entity register | src/GroupBuy.API/PhonePeWebhookEndpoints.cs | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /health/development | Development-only | inline | Public; global | async(MarketplaceDb db | Inline Results expression; exact mapping source | [src/GroupBuy.API/Program.cs:174](../src/GroupBuy.API/Program.cs#L174) | [src/GroupBuy.API/Program.cs:174](../src/GroupBuy.API/Program.cs#L174) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | inline | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /health/live | Normal API | inline | Public; global | No body / named-handler parameters | Inline Results expression; exact mapping source | [src/GroupBuy.API/OperationalHealthEndpoints.cs:10](../src/GroupBuy.API/OperationalHealthEndpoints.cs#L10) | [src/GroupBuy.API/OperationalHealthEndpoints.cs:10](../src/GroupBuy.API/OperationalHealthEndpoints.cs#L10) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | inline | [tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs:1](../tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs#L1); [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /health/live | ReadOnlyVerification only | inline | Public; global | No body / named-handler parameters | Inline Results expression; exact mapping source | [src/GroupBuy.API/ReadOnlyVerification.cs:42](../src/GroupBuy.API/ReadOnlyVerification.cs#L42) | [src/GroupBuy.API/ReadOnlyVerification.cs:42](../src/GroupBuy.API/ReadOnlyVerification.cs#L42) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | inline | [tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs:1](../tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs#L1); [tests/GroupBuy.IntegrationTests/DiscoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/DiscoveryTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1); [tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs:1](../tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /health/ready | Normal API | inline | Public; global | async (MarketplaceDb db, WorkerHealthState health, TimeProvider clock | Inline Results expression; exact mapping source | [src/GroupBuy.API/OperationalHealthEndpoints.cs:11](../src/GroupBuy.API/OperationalHealthEndpoints.cs#L11) | [src/GroupBuy.API/OperationalHealthEndpoints.cs:11](../src/GroupBuy.API/OperationalHealthEndpoints.cs#L11) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Repeated ready retains original timestamp | See service/helper entity register | inline | [tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs:1](../tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /health/ready | ReadOnlyVerification only | inline | Public; global | No body / named-handler parameters | Inline Results expression; exact mapping source | [src/GroupBuy.API/ReadOnlyVerification.cs:43](../src/GroupBuy.API/ReadOnlyVerification.cs#L43) | [src/GroupBuy.API/ReadOnlyVerification.cs:43](../src/GroupBuy.API/ReadOnlyVerification.cs#L43) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Repeated ready retains original timestamp | See service/helper entity register | inline | [tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs:1](../tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs#L1); [tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs:1](../tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs#L1); [tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs:1](../tests/GroupBuy.IntegrationTests/RenderFreeIngressTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /health/verification | ReadOnlyVerification only | inline | Public; global | async | Inline Results expression; exact mapping source | [src/GroupBuy.API/ReadOnlyVerification.cs:44](../src/GroupBuy.API/ReadOnlyVerification.cs#L44) | [src/GroupBuy.API/ReadOnlyVerification.cs:44](../src/GroupBuy.API/ReadOnlyVerification.cs#L44) | Common ProblemDetails plus transitive guards | Unpaged | Public eligible projection | Read-only | See service/helper entity register | inline | No direct static reference found; coverage unproven | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |
| GET | /openapi/{documentName}.json | Normal API | MapOpenApi | Public Development; Admin MFA otherwise; global | documentName default v1 | OpenAPI JSON | [src/GroupBuy.API/Program.cs:155](../src/GroupBuy.API/Program.cs#L155) | [src/GroupBuy.API/Program.cs:155](../src/GroupBuy.API/Program.cs#L155) | 401/403/404 | Unpaged | Environment-gated schema | Read-only | Contract metadata | ASP.NET OpenAPI | [tests/GroupBuy.IntegrationTests/BackendTests.cs:1](../tests/GroupBuy.IntegrationTests/BackendTests.cs#L1) | IMPLEMENTED BUT NOT FULLY VERIFIED; feature flags may disable |

## PROPOSED APIs — not implemented

| ID | Conceptual methods/routes | Actor | Rules/response semantics | Data dependency | Package |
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

## Reuse/overlap/compatibility

Retain auth/profile/address/support/notification/discovery/catalogue/storefront/group/instant/pass endpoints. /mvp/customer/orders Join and modern checkout confirm share JoinCore; legacy non-financial reservations must not be relabeled captured orders. /seller/dashboard and /seller/dashboard/summary overlap but have different scope; fix source/state counts rather than invent a third summary. /me/orders and /me/instant-orders remain separate.

No existing cart, demand quote comparison, settlement/bank, private KYC, share attribution, erasure/review or admin support/dispute endpoint was found. Proposed additions retain old field units/enums and add optional source/capability/line fields; version truly breaking changes. Do not expose KYC through public /media.

## Source-authoritative DTO declaration register

Actual record headers/bodies below provide field names/types, not runtime credentials. Validators and execution guards remain in linked files.

### InstantPriceRequest

[src/GroupBuy.API/InstantPricingEndpoints.cs:7](../src/GroupBuy.API/InstantPricingEndpoints.cs#L7)

~~~csharp
public sealed record InstantPriceRequest(decimal? UnitPrice);
~~~

### AdminSummaryResponse

[src/GroupBuy.Application/AdministrationContracts.cs:5](../src/GroupBuy.Application/AdministrationContracts.cs#L5)

~~~csharp
public record AdminSummaryResponse(int TotalSellers, int PendingSellers, int ApprovedSellers, int PendingCampaigns, int ActiveCampaigns, int AwaitingConfirmationCampaigns, int ExpiredCampaigns, int TotalReservations, int AwaitingCollectionPickups);
~~~

### AdminSellerResponse

[src/GroupBuy.Application/AdministrationContracts.cs:6](../src/GroupBuy.Application/AdministrationContracts.cs#L6)

~~~csharp
public record AdminSellerResponse(Guid Id, Guid OwnerUserId, string BusinessName, SellerType SellerType, VerificationStatus VerificationStatus, ResourceStatus Status, string ContactEmail, string ContactPhone, string? FssaiRegistrationNumber, DateTimeOffset? ReviewedAt, IReadOnlyList<PrivateSellerLocationResponse> PickupLocations);
~~~

### AdminCampaignResponse

[src/GroupBuy.Application/AdministrationContracts.cs:7](../src/GroupBuy.Application/AdministrationContracts.cs#L7)

~~~csharp
public record AdminCampaignResponse(OperationCampaignResponse Operation, string SellerBusinessName, VerificationStatus SellerVerificationStatus, Guid ProductId, string ProductName, string VariantName, string SKU, UnitOfMeasure UnitOfMeasure, decimal UnitQuantity, int WorkerFailureCount, DateTimeOffset? WorkerRetryAtUtc, string? WorkerErrorCode);
~~~

### AdminCategoryResponse

[src/GroupBuy.Application/AdministrationContracts.cs:8](../src/GroupBuy.Application/AdministrationContracts.cs#L8)

~~~csharp
public record AdminCategoryResponse(Guid Id, Guid? ParentCategoryId, string Name, string Slug, bool IsActive, int SortOrder);
~~~

### AdminReservationResponse

[src/GroupBuy.Application/AdministrationContracts.cs:9](../src/GroupBuy.Application/AdministrationContracts.cs#L9)

~~~csharp
public record AdminReservationResponse(Guid Id, Guid CampaignId, Guid SellerId, decimal Quantity, decimal UnitPriceSnapshot, decimal TotalPriceSnapshot, ReservationStatus Status, DateTimeOffset CreatedAt);
~~~

### AdminPickupResponse

[src/GroupBuy.Application/AdministrationContracts.cs:10](../src/GroupBuy.Application/AdministrationContracts.cs#L10)

~~~csharp
public record AdminPickupResponse(Guid Id, Guid ReservationId, Guid CampaignId, Guid SellerId, PickupStatus Status, decimal Quantity, DateTimeOffset DeadlineUtc, DateTimeOffset? CollectedAtUtc);
~~~

### AdminAuditResponse

[src/GroupBuy.Application/AdministrationContracts.cs:11](../src/GroupBuy.Application/AdministrationContracts.cs#L11)

~~~csharp
public record AdminAuditResponse(Guid Id, DateTimeOffset TimestampUtc, Guid? ActorUserId, string? ActorDisplayName, string Action, string EntityType, Guid EntityId, string CorrelationId, IReadOnlyDictionary<string, string> SafeMetadata);
~~~

### MfaChallengeRequest

[src/GroupBuy.Application/AdminSecurityContracts.cs:3](../src/GroupBuy.Application/AdminSecurityContracts.cs#L3)

~~~csharp
public record MfaChallengeRequest(string Challenge);
~~~

### MfaVerifyRequest

[src/GroupBuy.Application/AdminSecurityContracts.cs:4](../src/GroupBuy.Application/AdminSecurityContracts.cs#L4)

~~~csharp
public record MfaVerifyRequest(string Challenge, string Code, bool UseRecoveryCode = false);
~~~

### MfaEnrollmentResponse

[src/GroupBuy.Application/AdminSecurityContracts.cs:5](../src/GroupBuy.Application/AdminSecurityContracts.cs#L5)

~~~csharp
public record MfaEnrollmentResponse(string SharedKey, string Issuer, string AccountName);
~~~

### MfaTokenResponse

[src/GroupBuy.Application/AdminSecurityContracts.cs:6](../src/GroupBuy.Application/AdminSecurityContracts.cs#L6)

~~~csharp
public record MfaTokenResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, IReadOnlyList<string> RecoveryCodes);
~~~

### ImageReference

[src/GroupBuy.Application/CatalogDiscoveryContracts.cs:5](../src/GroupBuy.Application/CatalogDiscoveryContracts.cs#L5)

~~~csharp
public record ImageReference(Guid Id, string Url, string ContentType, int Width, int Height, int ByteLength, int SortOrder, string AltText);
~~~

### InstantProduct

[src/GroupBuy.Application/CatalogDiscoveryContracts.cs:6](../src/GroupBuy.Application/CatalogDiscoveryContracts.cs#L6)

~~~csharp
public record InstantProduct(Guid ProductId, Guid VariantId, Guid CategoryId, string Name, string Description,
    string VariantName, UnitOfMeasure Unit, decimal UnitQuantity, Guid SellerId, string SellerName, Guid SellerLocationId,
    decimal UnitPrice, string Currency, decimal AvailableQuantity, bool InStock, bool PickupAvailable,
    bool LocationEligible, bool InstantPurchaseEligible, bool CheckoutEnabled, string? ImageUrl = null);
~~~

### LocalSeller

[src/GroupBuy.Application/CatalogDiscoveryContracts.cs:10](../src/GroupBuy.Application/CatalogDiscoveryContracts.cs#L10)

~~~csharp
public record LocalSeller(Guid Id, string BusinessName, string Description, VerificationStatus VerificationStatus,
    SellerTradeType TradeType, string StorefrontPath, IReadOnlyList<PickupResponse> PickupLocations,
    IReadOnlyList<Guid> CategoryIds, string? LogoUrl = null, string? BannerUrl = null, SellerType SellerType = default);
~~~

### CheckoutQuoteRequest

[src/GroupBuy.Application/CheckoutContracts.cs:5](../src/GroupBuy.Application/CheckoutContracts.cs#L5)

~~~csharp
public record CheckoutQuoteRequest(decimal Quantity, OrderFulfillmentMode FulfillmentMode, DeliveryAddress? Address = null, Guid? ProductVariantId = null);
~~~

### CheckoutConfirmRequest

[src/GroupBuy.Application/CheckoutContracts.cs:6](../src/GroupBuy.Application/CheckoutContracts.cs#L6)

~~~csharp
public record CheckoutConfirmRequest(string QuoteId);
~~~

### CheckoutPackage

[src/GroupBuy.Application/CheckoutContracts.cs:7](../src/GroupBuy.Application/CheckoutContracts.cs#L7)

~~~csharp
public record CheckoutPackage(Guid ProductId, Guid ProductVariantId, string ProductName, string VariantName,
    GroupDealType Type, UnitOfMeasure Unit, decimal UnitQuantity);
~~~

### CheckoutQuoteResponse

[src/GroupBuy.Application/CheckoutContracts.cs:9](../src/GroupBuy.Application/CheckoutContracts.cs#L9)

~~~csharp
public record CheckoutQuoteResponse(string QuoteId, Guid DealId, CheckoutPackage Package, decimal Quantity,
    GroupDealProgress Progress, decimal CurrentUnitPrice, decimal MaximumUnitPrice, long ProjectedSubtotalMinor,
    long SubtotalMinor, OrderFulfillmentMode FulfillmentType, long DeliveryFeeMinor, long TotalMinor,
    long MaximumAuthorizedAmountMinor, string Currency, decimal AvailableQuantity, DateTimeOffset ExpiresAtUtc,
    DateTimeOffset ServerTimeUtc, string Provider, string? CheckoutKeyId, bool Sandbox);
~~~

### CheckoutRefund

[src/GroupBuy.Application/CheckoutContracts.cs:14](../src/GroupBuy.Application/CheckoutContracts.cs#L14)

~~~csharp
public record CheckoutRefund(Guid Id, long AmountMinor, RefundState State, string Reason,
    string? ProviderReference, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
~~~

### CheckoutStatusResponse

[src/GroupBuy.Application/CheckoutContracts.cs:16](../src/GroupBuy.Application/CheckoutContracts.cs#L16)

~~~csharp
public record CheckoutStatusResponse(PaymentOrderResponse Order, string Status, string Code, bool ParticipationConfirmed,
    bool RecoveryAvailable, bool RequiresOperator, DateTimeOffset? NextRecoveryAtUtc,
    IReadOnlyList<CheckoutRefund> Refunds, DateTimeOffset ServerTimeUtc, string Currency, string? CheckoutKeyId);
~~~

### RegisterRequest

[src/GroupBuy.Application/Contracts.cs:6](../src/GroupBuy.Application/Contracts.cs#L6)

~~~csharp
public record RegisterRequest(string Email, string Password, string DisplayName);
~~~

### LoginRequest

[src/GroupBuy.Application/Contracts.cs:7](../src/GroupBuy.Application/Contracts.cs#L7)

~~~csharp
public record LoginRequest(string Email, string Password);
~~~

### TokenResponse

[src/GroupBuy.Application/Contracts.cs:8](../src/GroupBuy.Application/Contracts.cs#L8)

~~~csharp
public record TokenResponse(string? AccessToken, DateTimeOffset ExpiresAtUtc, string? MfaChallenge = null, bool EnrollmentRequired = false);
~~~

### UserResponse

[src/GroupBuy.Application/Contracts.cs:9](../src/GroupBuy.Application/Contracts.cs#L9)

~~~csharp
public record UserResponse(Guid Id, string? Email, string DisplayName, IReadOnlyList<string> Roles);
~~~

### LocationRequest

[src/GroupBuy.Application/Contracts.cs:10](../src/GroupBuy.Application/Contracts.cs#L10)

~~~csharp
public record LocationRequest(string AddressLine1, string? AddressLine2, string Area, string City, string State, string PostalCode, decimal? Latitude, decimal? Longitude);
~~~

### SellerRequest

[src/GroupBuy.Application/Contracts.cs:11](../src/GroupBuy.Application/Contracts.cs#L11)

~~~csharp
public record SellerRequest(string BusinessName, SellerType SellerType, string Description, string ContactEmail, string ContactPhone, string? FssaiRegistrationNumber, LocationRequest Location, SellerTradeType? TradeType = null);
~~~

### ProductRequest

[src/GroupBuy.Application/Contracts.cs:12](../src/GroupBuy.Application/Contracts.cs#L12)

~~~csharp
public record ProductRequest(Guid CategoryId, string Name, string Slug, string Description, ProductType ProductType, string SKU, string VariantName, UnitOfMeasure UnitOfMeasure, decimal UnitQuantity, string AttributesJson);
~~~

### CampaignRequest

[src/GroupBuy.Application/Contracts.cs:13](../src/GroupBuy.Application/Contracts.cs#L13)

~~~csharp
public record CampaignRequest(Guid ProductVariantId, Guid SellerLocationId, string Title, string Description, decimal ReferenceUnitPrice, decimal GroupUnitPrice, decimal TargetQuantity, decimal MinimumReservationQuantity, decimal MaximumReservationQuantity, DateTimeOffset StartsAtUtc, DateTimeOffset ExpiresAtUtc);
~~~

### ReservationRequest

[src/GroupBuy.Application/Contracts.cs:14](../src/GroupBuy.Application/Contracts.cs#L14)

~~~csharp
public record ReservationRequest(decimal Quantity, string IdempotencyKey);
~~~

### TransitionRequest

[src/GroupBuy.Application/Contracts.cs:15](../src/GroupBuy.Application/Contracts.cs#L15)

~~~csharp
public record TransitionRequest(CampaignStatus Status);
~~~

### ReviewRequest

[src/GroupBuy.Application/Contracts.cs:16](../src/GroupBuy.Application/Contracts.cs#L16)

~~~csharp
public record ReviewRequest(string? Reason);
~~~

### PageRequest

[src/GroupBuy.Application/Contracts.cs:17](../src/GroupBuy.Application/Contracts.cs#L17)

~~~csharp
public record PageRequest(int Page = 1, int PageSize = 20)
{
    public int Offset => (Page - 1) * PageSize;
}
~~~

### PageResponse

[src/GroupBuy.Application/Contracts.cs:21](../src/GroupBuy.Application/Contracts.cs#L21)

~~~csharp
public record PageResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
~~~

### CategoryResponse

[src/GroupBuy.Application/Contracts.cs:22](../src/GroupBuy.Application/Contracts.cs#L22)

~~~csharp
public record CategoryResponse(Guid Id, Guid? ParentCategoryId, string Name, string Slug, string Description, int SortOrder = 0, bool IsActive = true, string? ImageUrl = null);
~~~

### PickupResponse

[src/GroupBuy.Application/Contracts.cs:23](../src/GroupBuy.Application/Contracts.cs#L23)

~~~csharp
public record PickupResponse(Guid Id, string AddressLine1, string? AddressLine2, string Area, string City, string State, string PostalCode);
~~~

### SellerResponse

[src/GroupBuy.Application/Contracts.cs:24](../src/GroupBuy.Application/Contracts.cs#L24)

~~~csharp
public record SellerResponse(Guid Id, string BusinessName, SellerType SellerType, string Description, VerificationStatus VerificationStatus, IReadOnlyList<PickupResponse> PickupLocations, SellerTradeType TradeType = SellerTradeType.Retailer);
~~~

### SellerReviewResponse

[src/GroupBuy.Application/Contracts.cs:25](../src/GroupBuy.Application/Contracts.cs#L25)

~~~csharp
public record SellerReviewResponse(Guid Id, Guid OwnerUserId, string BusinessName, string ContactEmail, string ContactPhone, string? FssaiRegistrationNumber, VerificationStatus VerificationStatus, IReadOnlyList<PickupResponse> Locations, SellerTradeType TradeType = SellerTradeType.Retailer);
~~~

### VariantResponse

[src/GroupBuy.Application/Contracts.cs:26](../src/GroupBuy.Application/Contracts.cs#L26)

~~~csharp
public record VariantResponse(Guid Id, string SKU, string VariantName, UnitOfMeasure UnitOfMeasure, decimal UnitQuantity, string AttributesJson);
~~~

### ProductResponse

[src/GroupBuy.Application/Contracts.cs:27](../src/GroupBuy.Application/Contracts.cs#L27)

~~~csharp
public record ProductResponse(Guid Id, Guid SellerId, Guid CategoryId, string Name, string Slug, string Description, ProductType ProductType, IReadOnlyList<VariantResponse> Variants,
    string? ImageUrl = null, IReadOnlyList<ImageReference>? Images = null);
~~~

### CampaignResponse

[src/GroupBuy.Application/Contracts.cs:29](../src/GroupBuy.Application/Contracts.cs#L29)

~~~csharp
public record CampaignResponse(Guid Id, Guid SellerId, Guid ProductVariantId, Guid SellerLocationId, string Title, string Description, decimal ReferenceUnitPrice, decimal GroupUnitPrice, decimal TargetQuantity, decimal ReservedQuantity, decimal Progress, decimal MinimumReservationQuantity, decimal MaximumReservationQuantity, DateTimeOffset StartsAtUtc, DateTimeOffset ExpiresAtUtc, CampaignStatus Status, bool UsesTierPricing = false);
~~~

### ReservationResponse

[src/GroupBuy.Application/Contracts.cs:30](../src/GroupBuy.Application/Contracts.cs#L30)

~~~csharp
public record ReservationResponse(Guid Id, Guid CampaignId, decimal Quantity, decimal UnitPriceSnapshot, decimal TotalPriceSnapshot, ReservationStatus Status, DateTimeOffset CreatedAt, decimal CampaignProgress, bool UsesTierPricing = false);
~~~

### DashboardResponse

[src/GroupBuy.Application/Contracts.cs:31](../src/GroupBuy.Application/Contracts.cs#L31)

~~~csharp
public record DashboardResponse(Guid SellerId, VerificationStatus VerificationStatus, int Products, int Campaigns, int ActiveReservations);
~~~

### OtpRequest

[src/GroupBuy.Application/CustomerAuthentication.cs:8](../src/GroupBuy.Application/CustomerAuthentication.cs#L8)

~~~csharp
public record OtpRequest(string Destination);
~~~

### OtpVerification

[src/GroupBuy.Application/CustomerAuthentication.cs:9](../src/GroupBuy.Application/CustomerAuthentication.cs#L9)

~~~csharp
public record OtpVerification(Guid ChallengeId, string Code);
~~~

### GoogleCredential

[src/GroupBuy.Application/CustomerAuthentication.cs:10](../src/GroupBuy.Application/CustomerAuthentication.cs#L10)

~~~csharp
public record GoogleCredential(string Credential);
~~~

### ProfileCompletion

[src/GroupBuy.Application/CustomerAuthentication.cs:11](../src/GroupBuy.Application/CustomerAuthentication.cs#L11)

~~~csharp
public record ProfileCompletion(string DisplayName);
~~~

### ConsentAcceptance

[src/GroupBuy.Application/CustomerAuthentication.cs:12](../src/GroupBuy.Application/CustomerAuthentication.cs#L12)

~~~csharp
public record ConsentAcceptance(string TermsVersion, string PrivacyVersion);
~~~

### ConnectedAuthenticationMethods

[src/GroupBuy.Application/CustomerAuthentication.cs:13](../src/GroupBuy.Application/CustomerAuthentication.cs#L13)

~~~csharp
public record ConnectedAuthenticationMethods(bool Google, bool Email, bool Mobile);
~~~

### CustomerConsentStatus

[src/GroupBuy.Application/CustomerAuthentication.cs:14](../src/GroupBuy.Application/CustomerAuthentication.cs#L14)

~~~csharp
public record CustomerConsentStatus(string? TermsAcceptedVersion, string? PrivacyAcceptedVersion, bool ConsentRequired);
~~~

### CustomerProfile

[src/GroupBuy.Application/CustomerAuthentication.cs:15](../src/GroupBuy.Application/CustomerAuthentication.cs#L15)

~~~csharp
public record CustomerProfile(Guid Id, string DisplayName, bool ProfileCompleted, bool EmailVerified, bool PhoneVerified, bool ConsentRequired, string? TermsVersion, string? PrivacyVersion,
    string? Email = null, string? Mobile = null, ConnectedAuthenticationMethods? ConnectedMethods = null, CustomerConsentStatus? Consent = null);
~~~

### CustomerLogin

[src/GroupBuy.Application/CustomerAuthentication.cs:17](../src/GroupBuy.Application/CustomerAuthentication.cs#L17)

~~~csharp
public record CustomerLogin(TokenResponse Session, bool Authenticated, CustomerProfile User);
~~~

### ChallengeResponse

[src/GroupBuy.Application/CustomerAuthentication.cs:18](../src/GroupBuy.Application/CustomerAuthentication.cs#L18)

~~~csharp
public record ChallengeResponse(Guid ChallengeId, DateTimeOffset ExpiresAtUtc);
~~~

### GoogleIdentity

[src/GroupBuy.Application/CustomerAuthentication.cs:19](../src/GroupBuy.Application/CustomerAuthentication.cs#L19)

~~~csharp
public record GoogleIdentity(string Subject, string? Email, string? Name);
~~~

### CustomerAccountOverview

[src/GroupBuy.Application/CustomerProfileContracts.cs:5](../src/GroupBuy.Application/CustomerProfileContracts.cs#L5)

~~~csharp
public record CustomerAccountOverview(
    string DisplayName,
    bool ProfileCompleted,
    bool EmailVerified,
    bool PhoneVerified,
    int SavedAddressCount,
    Guid? DefaultAddressId,
    int UnreadNotificationCount,
    int OrderCount,
    int DemandCount,
    CustomerSellerState Seller);
~~~

### CustomerSellerState

[src/GroupBuy.Application/CustomerProfileContracts.cs:17](../src/GroupBuy.Application/CustomerProfileContracts.cs#L17)

~~~csharp
public record CustomerSellerState(
    bool Exists,
    Guid? SellerId,
    VerificationStatus? VerificationStatus,
    ResourceStatus? Status);
~~~

### CustomerAddressRequest

[src/GroupBuy.Application/CustomerProfileContracts.cs:23](../src/GroupBuy.Application/CustomerProfileContracts.cs#L23)

~~~csharp
public record CustomerAddressRequest(
    CustomerAddressLabel Label,
    string? CustomLabel,
    DeliveryAddress Address,
    bool IsDefault = false);
~~~

### CustomerAddressResponse

[src/GroupBuy.Application/CustomerProfileContracts.cs:29](../src/GroupBuy.Application/CustomerProfileContracts.cs#L29)

~~~csharp
public record CustomerAddressResponse(
    Guid Id,
    CustomerAddressLabel Label,
    string? CustomLabel,
    bool IsDefault,
    DeliveryAddress Address,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);
~~~

### CreateSupportTicketRequest

[src/GroupBuy.Application/CustomerProfileContracts.cs:38](../src/GroupBuy.Application/CustomerProfileContracts.cs#L38)

~~~csharp
public record CreateSupportTicketRequest(
    string Category,
    string Subject,
    string Message);
~~~

### SupportTicketResponse

[src/GroupBuy.Application/CustomerProfileContracts.cs:43](../src/GroupBuy.Application/CustomerProfileContracts.cs#L43)

~~~csharp
public record SupportTicketResponse(
    Guid Id,
    string Category,
    string Subject,
    string Message,
    SupportTicketStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? ResolvedAtUtc);
~~~

### DemandListFilter

[src/GroupBuy.Application/DemandContracts.cs:7](../src/GroupBuy.Application/DemandContracts.cs#L7)

~~~csharp
public record DemandListFilter(DemandStatus? Status = null, DemandType? Type = null, Guid? CategoryId = null, string? ServiceArea = null);
~~~

### DemandCategory

[src/GroupBuy.Application/DemandContracts.cs:8](../src/GroupBuy.Application/DemandContracts.cs#L8)

~~~csharp
public record DemandCategory(Guid Id, string Name);
~~~

### DemandProduct

[src/GroupBuy.Application/DemandContracts.cs:9](../src/GroupBuy.Application/DemandContracts.cs#L9)

~~~csharp
public record DemandProduct(Guid Id, string Name);
~~~

### DemandProgress

[src/GroupBuy.Application/DemandContracts.cs:10](../src/GroupBuy.Application/DemandContracts.cs#L10)

~~~csharp
public record DemandProgress(int CurrentInterest, int? TargetInterest = null, decimal? ProgressPercentage = null);
~~~

### DemandParticipation

[src/GroupBuy.Application/DemandContracts.cs:11](../src/GroupBuy.Application/DemandContracts.cs#L11)

~~~csharp
public record DemandParticipation(bool Joined, decimal? Quantity, string? Unit, string? Requirement, string? Details,
    DateTimeOffset? JoinedAtUtc, DateTimeOffset? UpdatedAtUtc, bool CanWithdraw);
~~~

### DemandDetail

[src/GroupBuy.Application/DemandContracts.cs:13](../src/GroupBuy.Application/DemandContracts.cs#L13)

~~~csharp
public record DemandDetail(Guid DemandId, DemandType DemandType, string Title, DemandCategory? Category, DemandProduct? Product,
    string ServiceArea, string? Locality, DemandStatus Status, DemandProgress Progress, DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc, DemandParticipation? Membership, int ActiveOfferCount = 0)
{
    public bool IsFree => true;
    public bool GuaranteesFulfillment => false;
    public string SellerOpportunityState => ActiveOfferCount > 0 ? "OffersAvailable" : "NotStarted";
    public string? GroupDealsRoute => ActiveOfferCount > 0 ? $"/api/v1/group-buys/deals?demandId={DemandId:D}&serviceArea={ServiceArea}" : null;
    public string Message => Status == DemandStatus.BuildingInterest ? ActiveOfferCount > 0 ? "Seller offers are available. Review an offer before joining a paid group." : "Building local interest. Seller outreach has not started." : "This demand is no longer accepting interest.";
}
~~~

### MyDemand

[src/GroupBuy.Application/DemandContracts.cs:23](../src/GroupBuy.Application/DemandContracts.cs#L23)

~~~csharp
public record MyDemand(DemandDetail Demand, bool Created, DemandParticipation Participation);
~~~

### DemandPreview

[src/GroupBuy.Application/DemandContracts.cs:24](../src/GroupBuy.Application/DemandContracts.cs#L24)

~~~csharp
public record DemandPreview(CreateDemandRequest Normalized, bool SimilarDemandFound, DemandDetail? Demand, bool CanSubmit = true, string? BlockingCode = null);
~~~

### ModerateDemandRequest

[src/GroupBuy.Application/DemandContracts.cs:25](../src/GroupBuy.Application/DemandContracts.cs#L25)

~~~csharp
public record ModerateDemandRequest(DemandStatus Status, string Reason);
~~~

### DemandAudit

[src/GroupBuy.Application/DemandContracts.cs:26](../src/GroupBuy.Application/DemandContracts.cs#L26)

~~~csharp
public record DemandAudit(string Action, DateTimeOffset TimestampUtc);
~~~

### AdminDemandDetail

[src/GroupBuy.Application/DemandContracts.cs:27](../src/GroupBuy.Application/DemandContracts.cs#L27)

~~~csharp
public record AdminDemandDetail(DemandDetail Demand, string? ClosureReason, DateTimeOffset? ClosedAtUtc, IReadOnlyList<DemandAudit> RecentAudit);
~~~

### DiscoveryFilter

[src/GroupBuy.Application/DiscoveryContracts.cs:7](../src/GroupBuy.Application/DiscoveryContracts.cs#L7)

~~~csharp
public record DiscoveryFilter(string? PostalCode = null, string? ServiceArea = null, Guid? CategoryId = null,
    string? Search = null, decimal? MinPrice = null, decimal? MaxPrice = null, string? Sort = null, Guid? SellerId = null, bool InStockOnly = false);
~~~

### DiscoveryLocation

[src/GroupBuy.Application/DiscoveryContracts.cs:9](../src/GroupBuy.Application/DiscoveryContracts.cs#L9)

~~~csharp
public record DiscoveryLocation(string State, bool Supported, string? PostalCode, string? ServiceArea, string? DisplayName);
~~~

### DiscoveryCategory

[src/GroupBuy.Application/DiscoveryContracts.cs:10](../src/GroupBuy.Application/DiscoveryContracts.cs#L10)

~~~csharp
public record DiscoveryCategory
{
    public Guid Id { get; init; }
    public Guid? ParentCategoryId { get; init; }
    public string Name { get; init; } = "";
    public string Slug { get; init; } = "";
    public string Description { get; init; } = "";
    public bool IsDiscoverable { get; init; }
    public int SortOrder { get; init; }
    public bool IsActive { get; init; } = true;
    public string? ImageUrl { get; init; }
    public string Type => "category";
}
~~~

### DiscoveryProduct

[src/GroupBuy.Application/DiscoveryContracts.cs:23](../src/GroupBuy.Application/DiscoveryContracts.cs#L23)

~~~csharp
public record DiscoveryProduct(Guid Id, Guid CategoryId, string Name, string Slug, bool HasEligibleDeal, bool HasInstantOffer = false, string? ImageUrl = null)
{ public string Type => "product"; public bool Purchasable => HasEligibleDeal || HasInstantOffer; }
~~~

### DealCard

[src/GroupBuy.Application/DiscoveryContracts.cs:25](../src/GroupBuy.Application/DiscoveryContracts.cs#L25)

~~~csharp
public record DealCard(Guid Id, Guid ProductId, Guid CategoryId, string Title, string ProductName, string SellerName,
    decimal EffectiveUnitPrice, decimal? ReferenceUnitPrice, decimal? DiscountPercent, decimal PaidQuantity,
    decimal MinimumQuantity, decimal TargetQuantity, decimal? NextTierQuantity, decimal? NextTierUnitPrice,
    decimal ProgressPercent, CampaignStatus Status, DateTimeOffset PublishedAtUtc, DateTimeOffset EndsAtUtc,
    string ServiceArea, string Locality, bool PickupAvailable, bool DeliveryAvailable,
    Guid SellerId, Guid VariantId, string VariantName = "", UnitOfMeasure Unit = default, decimal UnitQuantity = 0,
    decimal ReservedQuantity = 0, decimal CommittedQuantity = 0, decimal AvailableQuantity = 0, DateTimeOffset? StartsAtUtc = null,
    string? ImageUrl = null, IReadOnlyList<GroupDealTier>? Tiers = null)
{ public string Type => "deal"; }
~~~

### DemandCard

[src/GroupBuy.Application/DiscoveryContracts.cs:34](../src/GroupBuy.Application/DiscoveryContracts.cs#L34)

~~~csharp
public record DemandCard(Guid? DemandId, Guid? ProductId, Guid? CategoryId, string Title, string Source,
    string ServiceArea, string Locality, int InterestedCustomers, DateTimeOffset UpdatedAtUtc)
{ public string Type => "demand"; public bool IsFree => true; public bool GuaranteesFulfillment => false; }
~~~

### DemandHandoff

[src/GroupBuy.Application/DiscoveryContracts.cs:37](../src/GroupBuy.Application/DiscoveryContracts.cs#L37)

~~~csharp
public record DemandHandoff(string Query, string CreateMethod, string CreateRoute, bool RequiresAuthentication, bool CreatesAutomatically = false);
~~~

### DiscoveryHome

[src/GroupBuy.Application/DiscoveryContracts.cs:38](../src/GroupBuy.Application/DiscoveryContracts.cs#L38)

~~~csharp
public record DiscoveryHome(DiscoveryLocation Location, IReadOnlyList<DiscoveryCategory> Categories, IReadOnlyList<DealCard> NearYou,
    IReadOnlyList<DealCard> TrendingDeals, IReadOnlyList<DemandCard> PopularDemands, IReadOnlyList<DealCard> NewDeals);
~~~

### DiscoverySearch

[src/GroupBuy.Application/DiscoveryContracts.cs:40](../src/GroupBuy.Application/DiscoveryContracts.cs#L40)

~~~csharp
public record DiscoverySearch(DiscoveryLocation Location, string Query, PageResponse<DealCard> Deals,
    PageResponse<DemandCard> Demands, PageResponse<DiscoveryProduct> Products, PageResponse<DiscoveryCategory> Categories,
    bool NoResults, DemandHandoff? CreateDemand, PageResponse<InstantProduct>? InstantProducts = null, PageResponse<LocalSeller>? Sellers = null);
~~~

### DiscoverySuggestion

[src/GroupBuy.Application/DiscoveryContracts.cs:43](../src/GroupBuy.Application/DiscoveryContracts.cs#L43)

~~~csharp
public record DiscoverySuggestion(string Type, Guid Id, string Text);
~~~

### DiscoverySuggestions

[src/GroupBuy.Application/DiscoveryContracts.cs:44](../src/GroupBuy.Application/DiscoveryContracts.cs#L44)

~~~csharp
public record DiscoverySuggestions(DiscoveryLocation Location, string Query, IReadOnlyList<DiscoverySuggestion> Items);
~~~

### CategoryDiscovery

[src/GroupBuy.Application/DiscoveryContracts.cs:45](../src/GroupBuy.Application/DiscoveryContracts.cs#L45)

~~~csharp
public record CategoryDiscovery(DiscoveryLocation Location, DiscoveryCategory Category, IReadOnlyList<DiscoveryCategory> Subcategories,
    PageResponse<DealCard> Deals, PageResponse<DemandCard> Demands, PageResponse<InstantProduct>? InstantProducts = null);
~~~

### CreateDemandRequest

[src/GroupBuy.Application/DiscoveryContracts.cs:47](../src/GroupBuy.Application/DiscoveryContracts.cs#L47)

~~~csharp
public record CreateDemandRequest(string Title, string ServiceArea, Guid? CategoryId = null,
    DemandType? DemandType = null, Guid? ProductId = null, decimal? Quantity = null, string? Unit = null,
    string? Requirement = null, string? Details = null);
~~~

### DemandMembership

[src/GroupBuy.Application/DiscoveryContracts.cs:50](../src/GroupBuy.Application/DiscoveryContracts.cs#L50)

~~~csharp
public record DemandMembership(Guid DemandId, bool Joined, DemandDetail? Demand = null);
~~~

### LinkDemandOfferRequest

[src/GroupBuy.Application/GroupDealContracts.cs:4](../src/GroupBuy.Application/GroupDealContracts.cs#L4)

~~~csharp
public record LinkDemandOfferRequest(Guid DemandId, string Terms);
~~~

### DemandOpportunity

[src/GroupBuy.Application/GroupDealContracts.cs:5](../src/GroupBuy.Application/GroupDealContracts.cs#L5)

~~~csharp
public record DemandOpportunity(Guid Id, string Title, DemandType Type, Guid? CategoryId, string ServiceArea, int InterestedCount);
~~~

### GroupDealSeller

[src/GroupBuy.Application/GroupDealContracts.cs:6](../src/GroupBuy.Application/GroupDealContracts.cs#L6)

~~~csharp
public record GroupDealSeller(string DisplayName, bool Verified);
~~~

### GroupDealParticipation

[src/GroupBuy.Application/GroupDealContracts.cs:7](../src/GroupBuy.Application/GroupDealContracts.cs#L7)

~~~csharp
public record GroupDealParticipation(bool Interested, int ActiveOrderCount, int PaidOrderCount);
~~~

### GroupDealCancellation

[src/GroupBuy.Application/GroupDealContracts.cs:8](../src/GroupBuy.Application/GroupDealContracts.cs#L8)

~~~csharp
public record GroupDealCancellation(DateTimeOffset CancellationDeadlineUtc, bool CancellationBeforeFinalization,
    string FailureBehavior, string BetterTierBehavior);
~~~

### GroupDealDetail

[src/GroupBuy.Application/GroupDealContracts.cs:10](../src/GroupBuy.Application/GroupDealContracts.cs#L10)

~~~csharp
public record GroupDealDetail(Guid Id, GroupDealType Type, string Title, string Description, Guid ProductId,
    Guid CategoryId, string ProductName, string VariantName, UnitOfMeasure Unit, decimal UnitQuantity, GroupDealSeller Seller,
    Guid? OriginatingDemandId, string? DemandTitle, int InterestedCount, int? ReconfirmedCount,
    int CommittedMemberCount, int PaidMemberCount, GroupDealProgress Progress, IReadOnlyList<GroupDealTier> Tiers,
    CampaignStatus Status, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, DateTimeOffset ServerTimeUtc,
    string ServiceArea, decimal Capacity, decimal AvailableQuantity, decimal? FinalUnitPrice, string Terms,
    IReadOnlyList<OrderFulfillmentMode> FulfillmentOptions, PickupResponse? PickupLocation, GroupDealCancellation Cancellation,
    bool CanJoin, string? JoinUnavailableReason, GroupDealParticipation? Participation,
    Guid SellerId, Guid VariantId, string ProductDescription = "", decimal ReferenceUnitPrice = 0,
    decimal MinimumQuantity = 0, decimal MaximumQuantity = 0, IReadOnlyList<ImageReference>? Images = null);
~~~

### GroupDealSummary

[src/GroupBuy.Application/GroupDealContracts.cs:20](../src/GroupBuy.Application/GroupDealContracts.cs#L20)

~~~csharp
public record GroupDealSummary(Guid Id, GroupDealType Type, string Title, Guid CategoryId, GroupDealSeller Seller,
    CampaignStatus Status, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, string ServiceArea,
    GroupDealProgress Progress, int CommittedMemberCount, int PaidMemberCount, Guid? OriginatingDemandId);
~~~

### GroupDealOffer

[src/GroupBuy.Application/GroupDealContracts.cs:23](../src/GroupBuy.Application/GroupDealContracts.cs#L23)

~~~csharp
public record GroupDealOffer(CampaignResponse Campaign, GroupDealType Type, Guid? OriginatingDemandId,
    string Terms, IReadOnlyList<PriceTierRequest> Tiers);
~~~

### GroupDealFilter

[src/GroupBuy.Application/GroupDealContracts.cs:25](../src/GroupBuy.Application/GroupDealContracts.cs#L25)

~~~csharp
public record GroupDealFilter(int Page = 1, int PageSize = 20, Guid? CategoryId = null,
    GroupDealType? Type = null, CampaignStatus? Status = null, string? ServiceArea = null,
    string? Search = null, string Sort = "newest", Guid? DemandId = null);
~~~

### CreateInstantOrderRequest

[src/GroupBuy.Application/InstantOrderContracts.cs:5](../src/GroupBuy.Application/InstantOrderContracts.cs#L5)

~~~csharp
public sealed record CreateInstantOrderRequest(
    Guid ProductVariantId,
    Guid SellerLocationId,
    decimal Quantity,
    string IdempotencyKey
);
~~~

### InstantOrderResponse

[src/GroupBuy.Application/InstantOrderContracts.cs:12](../src/GroupBuy.Application/InstantOrderContracts.cs#L12)

~~~csharp
public sealed record InstantOrderResponse(
    Guid Id,
    Guid CustomerId,
    Guid SellerId,
    Guid ProductVariantId,
    Guid SellerLocationId,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalAmount,
    string Currency,
    InstantOrderStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? PaidAtUtc
)
{
    public InstantOrderDisplay? Display { get; init; }
    public DateTimeOffset? ReadyAtUtc { get; init; }
    public DateTimeOffset? CompletedAtUtc { get; init; }
    public DateTimeOffset? CancelledAtUtc { get; init; }
    public bool CanCancel { get; init; }
    public bool CanRequestPickupPass { get; init; }
    public DateTimeOffset? PassRequestAvailableAtUtc { get; init; }
    public string FulfillmentMethod => "SellerPickup";
}
~~~

### InstantOrderDisplay

[src/GroupBuy.Application/InstantOrderContracts.cs:38](../src/GroupBuy.Application/InstantOrderContracts.cs#L38)

~~~csharp
public record InstantOrderDisplay(string ProductName, string VariantName, UnitOfMeasure Unit,
    decimal UnitQuantity, string SellerName, PickupResponse PickupLocation);
~~~

### InstantPaymentStatus

[src/GroupBuy.Application/InstantOrderContracts.cs:40](../src/GroupBuy.Application/InstantOrderContracts.cs#L40)

~~~csharp
public record InstantPaymentStatus(Guid Id, InstantOrderStatus Status, DateTimeOffset? PaidAtUtc,
    decimal TotalAmount, string Currency, DateTimeOffset ExpiresAtUtc, string? Provider,
    string? TransactionReference, PhonePeCheckoutState? CheckoutState, bool CanRetry);
~~~

### InstantRefundResponse

[src/GroupBuy.Application/InstantOrderContracts.cs:43](../src/GroupBuy.Application/InstantOrderContracts.cs#L43)

~~~csharp
public record InstantRefundResponse(Guid Id, long AmountMinor, PhonePeRefundLinkStatus Status,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? CompletedAtUtc);
~~~

### MyOrdersFilter

[src/GroupBuy.Application/MyOrdersContracts.cs:4](../src/GroupBuy.Application/MyOrdersContracts.cs#L4)

~~~csharp
public record MyOrdersFilter(int Page=1,int PageSize=20,string Status="all",string? Search=null);
~~~

### MyOrderGroup

[src/GroupBuy.Application/MyOrdersContracts.cs:5](../src/GroupBuy.Application/MyOrdersContracts.cs#L5)

~~~csharp
public record MyOrderGroup(CampaignStatus Status, decimal TargetQuantity, GroupDealProgress Progress,
    decimal CurrentUnitPrice, decimal? FinalUnitPrice, GroupDealTier? FinalTier, DateTimeOffset EndsAtUtc, DateTimeOffset? FinalizedAtUtc);
~~~

### MyOrderMoney

[src/GroupBuy.Application/MyOrdersContracts.cs:7](../src/GroupBuy.Application/MyOrdersContracts.cs#L7)

~~~csharp
public record MyOrderMoney(string Currency, decimal UnitPriceSnapshot, long QuotedSubtotalMinor,
    long? MaximumInitialAmountMinor,long? PaidAmountMinor,long? AuthorizedAmountMinor,long? FinalAmountMinor,
    long DeliveryFeeMinor,long? RefundedMinor,string RefundStatus);
~~~

### MyOrderFulfillment

[src/GroupBuy.Application/MyOrdersContracts.cs:10](../src/GroupBuy.Application/MyOrdersContracts.cs#L10)

~~~csharp
public record MyOrderFulfillment(Guid? Id, Guid? PickupId, string Kind, FulfillmentState? State, PickupStatus? PickupStatus,
    bool Ready, bool CanRequestPass, DateTimeOffset? PassRequestAvailableAtUtc,DateTimeOffset? DeadlineUtc,DateTimeOffset? CompletedAtUtc,string? Status = null);
~~~

### MyOrderCard

[src/GroupBuy.Application/MyOrdersContracts.cs:12](../src/GroupBuy.Application/MyOrdersContracts.cs#L12)

~~~csharp
public record MyOrderCard(Guid Id,string Reference,string Source,Guid DealId,string Title,CheckoutPackage Package,
    string SellerLabel,decimal Quantity,DateTimeOffset CreatedAtUtc,DateTimeOffset? JoinedAtUtc,ParticipationStatus Status,
    ReservationStatus? ReservationStatus,PaymentState? PaymentState,string PaymentStatus,bool ParticipationConfirmed,
    MyOrderGroup Group,MyOrderMoney Commercial,MyOrderFulfillment Fulfillment,bool CanCancel,string NextAction,DateTimeOffset ServerTimeUtc);
~~~

### MyOrderCounts

[src/GroupBuy.Application/MyOrdersContracts.cs:16](../src/GroupBuy.Application/MyOrdersContracts.cs#L16)

~~~csharp
public record MyOrderCounts(int All,IReadOnlyDictionary<ParticipationStatus,int> Statuses);
~~~

### MyOrdersPage

[src/GroupBuy.Application/MyOrdersContracts.cs:17](../src/GroupBuy.Application/MyOrdersContracts.cs#L17)

~~~csharp
public record MyOrdersPage(IReadOnlyList<MyOrderCard> Items,int Page,int PageSize,int Total,bool HasMore,
    MyOrderCounts Summary,DateTimeOffset ServerTimeUtc);
~~~

### MyOrderRefund

[src/GroupBuy.Application/MyOrdersContracts.cs:19](../src/GroupBuy.Application/MyOrdersContracts.cs#L19)

~~~csharp
public record MyOrderRefund(Guid Id,long AmountMinor,RefundState State,string ReasonCode,DateTimeOffset CreatedAtUtc,DateTimeOffset RecordUpdatedAtUtc);
~~~

### MyOrderActivity

[src/GroupBuy.Application/MyOrdersContracts.cs:20](../src/GroupBuy.Application/MyOrdersContracts.cs#L20)

~~~csharp
public record MyOrderActivity(string Code,DateTimeOffset AtUtc,long? AmountMinor=null);
~~~

### MyOrderCancellation

[src/GroupBuy.Application/MyOrdersContracts.cs:21](../src/GroupBuy.Application/MyOrdersContracts.cs#L21)

~~~csharp
public record MyOrderCancellation(bool CanCancel,DateTimeOffset? CancelledAtUtc,string? ReasonCode);
~~~

### MyOrderDetail

[src/GroupBuy.Application/MyOrdersContracts.cs:22](../src/GroupBuy.Application/MyOrdersContracts.cs#L22)

~~~csharp
public record MyOrderDetail(MyOrderCard Order,MyOrderCancellation Cancellation,IReadOnlyList<MyOrderRefund> Refunds,
    IReadOnlyList<MyOrderActivity> Timeline);
~~~

### InventoryRequest

[src/GroupBuy.Application/OperationsContracts.cs:6](../src/GroupBuy.Application/OperationsContracts.cs#L6)

~~~csharp
public record InventoryRequest(decimal AvailableQuantity, long ExpectedVersion);
~~~

### InventoryResponse

[src/GroupBuy.Application/OperationsContracts.cs:7](../src/GroupBuy.Application/OperationsContracts.cs#L7)

~~~csharp
public record InventoryResponse(Guid VariantId, Guid ProductId, string Name, UnitOfMeasure Unit, decimal UnitQuantity, decimal AvailableQuantity, decimal CommittedQuantity, decimal ReservedQuantity, decimal FulfilledQuantity, long Version)
{
    public decimal UncommittedQuantity => AvailableQuantity - CommittedQuantity;
}
~~~

### DecisionRequest

[src/GroupBuy.Application/OperationsContracts.cs:11](../src/GroupBuy.Application/OperationsContracts.cs#L11)

~~~csharp
public record DecisionRequest(string IdempotencyKey, string? Reason);
~~~

### PickupCodeRequest

[src/GroupBuy.Application/OperationsContracts.cs:12](../src/GroupBuy.Application/OperationsContracts.cs#L12)

~~~csharp
public record PickupCodeRequest(string Code);
~~~

### IssuedPickupCode

[src/GroupBuy.Application/OperationsContracts.cs:13](../src/GroupBuy.Application/OperationsContracts.cs#L13)

~~~csharp
public record IssuedPickupCode(string Code, DateTimeOffset ExpiresAtUtc);
~~~

### OperationCampaignResponse

[src/GroupBuy.Application/OperationsContracts.cs:14](../src/GroupBuy.Application/OperationsContracts.cs#L14)

~~~csharp
public record OperationCampaignResponse(CampaignResponse Campaign, decimal CommittedQuantity, decimal FulfilledQuantity, DateTimeOffset? ConfirmationDeadlineUtc, DateTimeOffset? PickupDeadlineUtc, DateTimeOffset? DecisionAtUtc, string? DecisionReason);
~~~

### SellerSummaryResponse

[src/GroupBuy.Application/OperationsContracts.cs:15](../src/GroupBuy.Application/OperationsContracts.cs#L15)

~~~csharp
public record SellerSummaryResponse(int Products, int ActiveCampaigns, int PendingCampaigns, int CompletedCampaigns, int ActiveReservations, int PendingPickups, int CollectedPickups, decimal ReservationValueInr, decimal FulfilledValueInr);
~~~

### SellerReservationResponse

[src/GroupBuy.Application/OperationsContracts.cs:16](../src/GroupBuy.Application/OperationsContracts.cs#L16)

~~~csharp
public record SellerReservationResponse(Guid Id, Guid CampaignId, decimal Quantity, decimal UnitPriceSnapshot, decimal TotalPriceSnapshot, ReservationStatus Status, Guid? PickupId, PickupStatus? PickupStatus);
~~~

### CampaignPerformanceResponse

[src/GroupBuy.Application/OperationsContracts.cs:17](../src/GroupBuy.Application/OperationsContracts.cs#L17)

~~~csharp
public record CampaignPerformanceResponse(OperationCampaignResponse Campaign, int TotalReservations, int ActiveReservations, int CancelledReservations, int CollectedPickups, decimal FulfilledValueInr);
~~~

### ReservationDetailResponse

[src/GroupBuy.Application/OperationsContracts.cs:18](../src/GroupBuy.Application/OperationsContracts.cs#L18)

~~~csharp
public record ReservationDetailResponse(ReservationResponse Reservation, CampaignStatus CampaignStatus, PickupResponse Location, DateTimeOffset? ConfirmationDeadlineUtc, DateTimeOffset? PickupDeadlineUtc, Guid? PickupId, string NextAction, string PaymentStatus = "NotTracked");
~~~

### PickupDetailResponse

[src/GroupBuy.Application/OperationsContracts.cs:19](../src/GroupBuy.Application/OperationsContracts.cs#L19)

~~~csharp
public record PickupDetailResponse(Guid Id, Guid ReservationId, Guid CampaignId, PickupStatus Status, decimal Quantity, decimal TotalPriceSnapshot, string Instructions, DateTimeOffset DeadlineUtc, PickupPaymentPolicy PaymentPolicy, string NextAction, bool UsesTierPricing = false, Guid? FulfillmentId = null);
~~~

### NotificationResponse

[src/GroupBuy.Application/OperationsContracts.cs:20](../src/GroupBuy.Application/OperationsContracts.cs#L20)

~~~csharp
public record NotificationResponse(Guid Id, NotificationType Type, Guid EntityId, DateTimeOffset CreatedAtUtc, DateTimeOffset? ReadAtUtc)
{
    public string? ResourceType => Type is NotificationType.InstantPaymentCaptured or NotificationType.InstantPaymentFailed
        or NotificationType.InstantPickupReady or NotificationType.InstantPickupCompleted or NotificationType.InstantOrderCancelled
        or NotificationType.InstantRefundCompleted ? "InstantOrder" : null;
    public string? Description => Type switch
    {
        NotificationType.InstantPaymentCaptured => "Payment confirmed. The seller will prepare your order.",
        NotificationType.InstantPaymentFailed => "Payment failed. Check your order before attempting another payment.",
        NotificationType.InstantPickupReady => "Your order is ready. Open your order to request a secure pickup pass.",
        NotificationType.InstantPickupCompleted => "Your order has been collected.",
        NotificationType.InstantOrderCancelled => "Your unpaid order was cancelled.",
        NotificationType.InstantRefundCompleted => "Your refund has been confirmed by the payment provider.",
        _ => null
    };
}
~~~

### OperationsHealthResponse

[src/GroupBuy.Application/OperationsContracts.cs:36](../src/GroupBuy.Application/OperationsContracts.cs#L36)

~~~csharp
public record OperationsHealthResponse(DateTimeOffset CheckedAtUtc, int RetryingCampaigns, int OverdueCampaigns, int MaximumFailureCount, int LegacyCampaignsRequiringReview, WorkerSnapshot? Worker = null, int ExhaustedCampaigns = 0, int WorkerMaxAttempts = 10);
~~~

### ServiceAreaOption

[src/GroupBuy.Application/PhaseOneContracts.cs:4](../src/GroupBuy.Application/PhaseOneContracts.cs#L4)

~~~csharp
public record ServiceAreaOption(string Id,string Name,string[] PostalCodes);
~~~

### PilotOptions

[src/GroupBuy.Application/PhaseOneContracts.cs:5](../src/GroupBuy.Application/PhaseOneContracts.cs#L5)

~~~csharp
public record PilotOptions(bool Enabled,bool PaymentsEnabled,bool Sandbox,string Provider,string? CheckoutKeyId,IReadOnlyList<ServiceAreaOption> ServiceAreas,long? DeliveryFeeMinor);
~~~

### InterestRequest

[src/GroupBuy.Application/PhaseOneContracts.cs:6](../src/GroupBuy.Application/PhaseOneContracts.cs#L6)

~~~csharp
public record InterestRequest(Guid ProductId,string ServiceArea,decimal DesiredQuantity);
~~~

### InterestResponse

[src/GroupBuy.Application/PhaseOneContracts.cs:7](../src/GroupBuy.Application/PhaseOneContracts.cs#L7)

~~~csharp
public record InterestResponse(Guid Id,Guid ProductId,string ProductName,string ServiceArea,decimal DesiredQuantity,bool Active);
~~~

### DemandResponse

[src/GroupBuy.Application/PhaseOneContracts.cs:8](../src/GroupBuy.Application/PhaseOneContracts.cs#L8)

~~~csharp
public record DemandResponse(Guid ProductId,string ProductName,string ServiceArea,int Customers,decimal Quantity,int RecentCustomers);
~~~

### PriceTierRequest

[src/GroupBuy.Application/PhaseOneContracts.cs:9](../src/GroupBuy.Application/PhaseOneContracts.cs#L9)

~~~csharp
public record PriceTierRequest(decimal Quantity,decimal UnitPrice);
~~~

### TierConfigurationRequest

[src/GroupBuy.Application/PhaseOneContracts.cs:10](../src/GroupBuy.Application/PhaseOneContracts.cs#L10)

~~~csharp
public record TierConfigurationRequest(string ServiceArea,IReadOnlyList<PriceTierRequest> Tiers,decimal? NearTargetQuantity);
~~~

### TierCampaignResponse

[src/GroupBuy.Application/PhaseOneContracts.cs:11](../src/GroupBuy.Application/PhaseOneContracts.cs#L11)

~~~csharp
public record TierCampaignResponse(CampaignResponse Campaign,string ServiceArea,IReadOnlyList<PriceTierRequest> Tiers,decimal MinimumQuantity,decimal CurrentProjectedUnitPrice,decimal? NextQuantity,decimal? FinalUnitPrice,decimal? FinalQuantity,int ExtensionCount,bool NearTargetAccepted);
~~~

### DeliveryAddress

[src/GroupBuy.Application/PhaseOneContracts.cs:12](../src/GroupBuy.Application/PhaseOneContracts.cs#L12)

~~~csharp
public record DeliveryAddress(string Recipient,string Phone,string Address,string? Landmark,string ServiceArea,string PostalCode);
~~~

### PaymentOrderRequest

[src/GroupBuy.Application/PhaseOneContracts.cs:13](../src/GroupBuy.Application/PhaseOneContracts.cs#L13)

~~~csharp
public record PaymentOrderRequest(Guid CampaignId,decimal Quantity,string IdempotencyKey,OrderFulfillmentMode FulfillmentMode,DeliveryAddress? Address);
~~~

### PaymentOrderResponse

[src/GroupBuy.Application/PhaseOneContracts.cs:14](../src/GroupBuy.Application/PhaseOneContracts.cs#L14)

~~~csharp
public record PaymentOrderResponse(Guid Id,Guid CampaignId,Guid? ReservationId,decimal Quantity,long MaximumAmountMinor,long DeliveryFeeMinor,long? FinalAmountMinor,long RefundedMinor,PaymentState State,string Provider,string? ProviderOrderId,DateTimeOffset ExpiresAtUtc,OrderFulfillmentMode FulfillmentMode,Guid? FulfillmentId,bool Sandbox,int Attempts=0,DateTimeOffset? RetryAtUtc=null,string? ErrorCode=null);
~~~

### CheckoutConfirmation

[src/GroupBuy.Application/PhaseOneContracts.cs:15](../src/GroupBuy.Application/PhaseOneContracts.cs#L15)

~~~csharp
public record CheckoutConfirmation(string PaymentId,string Signature);
~~~

### RescueRequest

[src/GroupBuy.Application/PhaseOneContracts.cs:16](../src/GroupBuy.Application/PhaseOneContracts.cs#L16)

~~~csharp
public record RescueRequest(string Action,DateTimeOffset? NewDeadlineUtc,string Reason);
~~~

### FulfillmentAction

[src/GroupBuy.Application/PhaseOneContracts.cs:17](../src/GroupBuy.Application/PhaseOneContracts.cs#L17)

~~~csharp
public record FulfillmentAction(FulfillmentState State,string? Reason);
~~~

### SecretRequest

[src/GroupBuy.Application/PhaseOneContracts.cs:18](../src/GroupBuy.Application/PhaseOneContracts.cs#L18)

~~~csharp
public record SecretRequest(string Secret);
~~~

### FulfillmentPass

[src/GroupBuy.Application/PhaseOneContracts.cs:19](../src/GroupBuy.Application/PhaseOneContracts.cs#L19)

~~~csharp
public record FulfillmentPass(string OpaqueToken,string BackupCode,DateTimeOffset ExpiresAtUtc,int Version);
~~~

### FulfillmentResponse

[src/GroupBuy.Application/PhaseOneContracts.cs:20](../src/GroupBuy.Application/PhaseOneContracts.cs#L20)

~~~csharp
public record FulfillmentResponse(Guid Id,Guid PaymentOrderId,Guid CampaignId,string ProductName,decimal Quantity,string SellerName,OrderFulfillmentMode Mode,FulfillmentState State,bool ChoiceConfirmed,long DeliveryFeeMinor,long? FinalAmountMinor,DateTimeOffset DeadlineUtc,bool Redeemed,DeliveryAddress? DeliveryAddress,string? ExceptionReason,
    string Kind = "seller_pickup",string Status = "unavailable",bool CanRequestPass = false,DateTimeOffset? PassAvailableAtUtc = null,
    string? Instructions = null,DateTimeOffset? CollectedFromSellerAtUtc = null,
    DateTimeOffset? CompletedAtUtc = null,DateTimeOffset? UpdatedAtUtc = null);
~~~

### PaymentRefundResponse

[src/GroupBuy.Application/PhaseOneContracts.cs:24](../src/GroupBuy.Application/PhaseOneContracts.cs#L24)

~~~csharp
public record PaymentRefundResponse(Guid Id,Guid PaymentOrderId,string Reason,long AmountMinor,RefundState State,int Attempts,string? ErrorCode);
~~~

### PilotMetrics

[src/GroupBuy.Application/PhaseOneContracts.cs:25](../src/GroupBuy.Application/PhaseOneContracts.cs#L25)

~~~csharp
public record PilotMetrics(int CampaignsCreated,int MinimumReached,int Successful,int Failed,int Completed,decimal CompletionRate,int InterestedCustomers,int PaidCustomers,decimal InterestConversion,IReadOnlyDictionary<string,int> AchievedTiers,int PendingRefunds,int ExhaustedRefunds);
~~~

### ProviderOrder

[src/GroupBuy.Application/PhaseOneContracts.cs:26](../src/GroupBuy.Application/PhaseOneContracts.cs#L26)

~~~csharp
public record ProviderOrder(string Id,string Status,long AmountMinor,string Currency);
~~~

### ProviderPayment

[src/GroupBuy.Application/PhaseOneContracts.cs:27](../src/GroupBuy.Application/PhaseOneContracts.cs#L27)

~~~csharp
public record ProviderPayment(string Id,string OrderId,string Status,long AmountMinor,string Currency);
~~~

### ProviderRefund

[src/GroupBuy.Application/PhaseOneContracts.cs:28](../src/GroupBuy.Application/PhaseOneContracts.cs#L28)

~~~csharp
public record ProviderRefund(string Id,string Status,long AmountMinor);
~~~

### VerifiedPaymentEvent

[src/GroupBuy.Application/PhaseOneContracts.cs:29](../src/GroupBuy.Application/PhaseOneContracts.cs#L29)

~~~csharp
public record VerifiedPaymentEvent(string EventId,string OrderId,string PaymentId,string Status,long AmountMinor,string Currency);
~~~

### PilotJobResponse

[src/GroupBuy.Application/PhaseOneContracts.cs:30](../src/GroupBuy.Application/PhaseOneContracts.cs#L30)

~~~csharp
public record PilotJobResponse(Guid Id,string Stage,Guid ItemId,PilotJobState State,int Attempts,int CycleAttempts,int RetryCount,DateTimeOffset? LastAttemptAtUtc,DateTimeOffset? NextAttemptAtUtc,string? ErrorCode);
~~~

### Actor

[src/GroupBuy.Application/Ports.cs:4](../src/GroupBuy.Application/Ports.cs#L4)

~~~csharp
public record Actor(Guid UserId, bool IsAdmin, string CorrelationId);
~~~

### StorefrontLocation

[src/GroupBuy.Application/SellerCommerceContracts.cs:5](../src/GroupBuy.Application/SellerCommerceContracts.cs#L5)

~~~csharp
public record StorefrontLocation(Guid Id, string AddressLine1, string? AddressLine2, string Area, string City, string State, string PostalCode, bool PickupEnabled);
~~~

### StorefrontProduct

[src/GroupBuy.Application/SellerCommerceContracts.cs:6](../src/GroupBuy.Application/SellerCommerceContracts.cs#L6)

~~~csharp
public record StorefrontProduct(Guid Id, string Name, string Description, IReadOnlyList<VariantResponse> Variants, string? ImageUrl = null);
~~~

### SellerStorefront

[src/GroupBuy.Application/SellerCommerceContracts.cs:7](../src/GroupBuy.Application/SellerCommerceContracts.cs#L7)

~~~csharp
public record SellerStorefront(Guid SellerId, string BusinessName, string Description, IReadOnlyList<StorefrontLocation> Locations, PageResponse<StorefrontProduct> Products,
    VerificationStatus VerificationStatus = VerificationStatus.Approved, string? LogoUrl = null, string? BannerUrl = null,
    PageResponse<InstantProduct>? InstantProducts = null, PageResponse<DealCard>? Deals = null, IReadOnlyList<DiscoveryCategory>? Categories = null);
~~~

### SellerCommerceOverview

[src/GroupBuy.Application/SellerCommerceContracts.cs:10](../src/GroupBuy.Application/SellerCommerceContracts.cs#L10)

~~~csharp
public record SellerCommerceOverview(Guid SellerId, VerificationStatus VerificationStatus, ResourceStatus Status, string Marketplace, bool WholesaleTransactionsEnabled, string? StorefrontPath, decimal RetailInstantCommissionPercent, decimal RetailGroupCommissionPercent, decimal WholesaleInstantCommissionPercent, decimal WholesaleGroupCommissionPercent);
~~~

### PrivateSellerLocationResponse

[src/GroupBuy.Application/SellerManagementContracts.cs:6](../src/GroupBuy.Application/SellerManagementContracts.cs#L6)

~~~csharp
public record PrivateSellerLocationResponse(Guid Id, string AddressLine1, string? AddressLine2, string Area, string City, string State, string PostalCode, decimal? Latitude, decimal? Longitude, bool IsActive, bool IsPickupEnabled);
~~~

### SellerPrivateProfileResponse

[src/GroupBuy.Application/SellerManagementContracts.cs:7](../src/GroupBuy.Application/SellerManagementContracts.cs#L7)

~~~csharp
public record SellerPrivateProfileResponse(Guid Id, string BusinessName, SellerType SellerType, string Description, VerificationStatus VerificationStatus, ResourceStatus Status, string ContactEmail, string ContactPhone, string? FssaiRegistrationNumber, DateTimeOffset? ReviewedAt, IReadOnlyList<PrivateSellerLocationResponse> PickupLocations);
~~~

### SellerProductResponse

[src/GroupBuy.Application/SellerManagementContracts.cs:8](../src/GroupBuy.Application/SellerManagementContracts.cs#L8)

~~~csharp
public record SellerProductResponse(Guid Id, Guid SellerId, Guid CategoryId, string Name, string Slug, string Description, ProductType ProductType, IReadOnlyList<VariantResponse> Variants, ResourceStatus Status);
~~~

### ProductStatusRequest

[src/GroupBuy.Application/SellerManagementContracts.cs:9](../src/GroupBuy.Application/SellerManagementContracts.cs#L9)

~~~csharp
public record ProductStatusRequest(ResourceStatus? Status);
~~~

### WorkerSnapshot

[src/GroupBuy.Application/WorkerHealth.cs:6](../src/GroupBuy.Application/WorkerHealth.cs#L6)

~~~csharp
public record WorkerSnapshot(DateTimeOffset? LastStartedAtUtc, DateTimeOffset? LastCompletedAtUtc, bool Running, string? LastBatchErrorType, DateTimeOffset? LastProgressAtUtc = null);
~~~

