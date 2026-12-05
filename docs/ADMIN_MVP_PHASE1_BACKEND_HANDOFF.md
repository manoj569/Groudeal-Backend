# Admin Backend MVP Phase 1 handoff

5 December 2026 IST. Implementation checkpoint: focused validation pending. This report does not authorize production launch. Existing Seller/Customer documentation and historical evidence are preserved.

## Architecture and access

The new `/api/v1/admin-mvp` surface composes the existing Admin role, MFA, Identity token revocation, Seller MVP settings/features/entitlements, catalogue, campaigns, PaymentOrder, InstantOrder, reservations, counter receipts, inventory movements, pickups, PhonePe mapping/reconciliation/refunds, audit and support tickets. It introduces no parallel order, payment, inventory or settlement authority.

Every Admin MVP endpoint requires the existing Admin authorization policy, including the verified `amr=mfa` claim, current role/token validation, active account and enrolled two-factor authentication. There is one existing founder/operator Admin role, rather than a new permission hierarchy. Ordinary seller/customer tokens cannot access it. Sensitive writes use the existing persisted idempotency receipt and resource locks/version checks. New product/category/account decision fields, their versions, and support internal visibility must be present explicitly in JSON; omission returns400 rather than applying an unsafe default. Responses set `Cache-Control: no-store` and `Referrer-Policy: no-referrer`; admin rate limits remain active.

Owner support-response reads use `/api/v1/me/support-history/{source}/{id}/responses`, active authenticated ownership, source validation and the existing customer-auth limiter. The caller cannot supply an admin-access flag. Internal messages are filtered in SQL before pagination and decryption.

## API inventory

All paths in this table are relative to `/api/v1/admin-mvp`.

| Method | Path | Contract / purpose |
|---|---|---|
| GET | `/capabilities` | Effective access/model restrictions; payouts/new delivery/auto renewal disabled |
| GET | `/dashboard` | Date-cohort counts, current order/group state, qualified financial categories and completion percentages |
| GET | `/sellers` | `PageResponse<AdminMvpSellerView>` with search, business/locality/verification/activation filters |
| GET | `/sellers/{id}` | Existing private admin seller, actual shop/opening/pickup state, bounded activation/order pages |
| GET | `/sellers/{id}/verification` | Existing audited private verification package |
| POST | `/sellers/{id}/review` | Existing `SellerShopReviewRequest`: approve/reject/suspend/reinstate via reviewed state machine |
| POST | `/sellers/{id}/request-verification` | `AdminReasonRequest`; closes new acquisition and increments shop version |
| GET / POST | `/sellers/{id}/activations` | Existing paginated history / authorized Trial or Promotion grant |
| GET | `/customers`, `/customers/{id}` | Minimal customer identity/status/counts; detail adds existing order/payment monitoring |
| POST | `/customers/{id}/status` | `AdminAccountRequest`, current token version, suspension/reinstatement and token revocation |
| GET | `/products`, `/products/{id}` | Existing public metadata/images/stock plus durable moderation state/version; no private purchase costs |
| POST | `/products/{id}/moderation` | `AdminProductModerationRequest`; admin-only acquisition block or restore |
| POST | `/categories/{id}/visibility` | `AdminCategoryVisibilityRequest`; versioned existing-category visibility |
| GET | `/groups`, `/groups/{id}` | Actual campaign commitments, online/walk-in counts, tentative entries, original deadlines and bounded order/fulfillment pages |
| GET | `/orders`, `/orders/{source}/{id}` | Existing source-qualified unified projection; detail includes original pickup, bounded audits/refunds |
| GET | `/inventory`, `/inventory/{variantId}/movements` | Canonical physical/free/pending/confirmed balances and original immutable movements; read-only |
| GET | `/payments`, `/payments/{id}` | Source/evidence/state, captured/refunded/requested money, expiry/unknown-initiation monitoring and safe mapping attempts |
| GET | `/refunds` | Existing canonical group and direct/activation refunds, excluding linked duplicate provider mappings |
| GET | `/settlements` | Qualified collections, seller-direct/synthetic exclusions, withheld and fulfilled estimates; execution disabled |
| GET | `/pickups`, `/instant-pickups` | Independently paginated existing group/direct fulfillment states and original location; no pickup secrets |
| GET | `/support/{source}`, `/support/{source}/{id}` | Existing Customer tickets or Seller issues and private admin history |
| GET / POST | `/support/{source}/{id}/responses` | Paginated responses / `AdminSupportResponseRequest` with state guard and optional internal note |
| GET / PUT | `/configuration` | Existing versioned Seller activation settings with optional bounded future-purchase/deadline limits |
| PUT | `/features/{key}` | Existing `SellerFeatureRequest`; Phase1 rejects advanced/new-delivery enablement |
| GET | `/reports/sellers`, `/reports/products` | Paginated date-filtered recorded/synthetic performance, orders/completions and quantities |

Exact typed fields are in `src/GroupBuy.Application/AdminMvpContracts.cs`, `SellerMvpContracts.cs` and `AdministrationContracts.cs`. JSON is camelCase; enums use existing string names. Fields ending `Minor` are integer INR paise; reused group/unit prices without that suffix remain INR per variant unit. No guessed customer, locality, service-area, price or financial data is returned.

`AdminMvpFilter` binds optional page/pageSize (defaults1/20), search, sellerId, customerId, productId, categoryId, groupId, status, locality, businessType, verification, activation, orderSource, fromUtc/untilUtc. Each endpoint uses its documented applicable filters. Sellers support Active/Expired/Pending/Never activation filters; groups support Forming or existing campaign-state names; payment status Unknown selects ambiguous checkout initiation. Dates must use UTC boundaries and are paired half-open ranges `[fromUtc,untilUtc)`, limited to93 days. Dashboard/performance default to the current Indian day in UTC. Marketplace snapshot counts are global; financial/order/group date cohorts use current state of records created in the selected period, not a historical cash ledger. Large lists use SQL pagination; product variants/previews and nested details are bounded, with full orders/movements/history available through their paginated endpoints.

## State and configuration rules

Seller approval/rejection/suspension uses the existing encrypted submitted verification references, explicit review reference, reason, expected shop version and audit. Additional evidence requests reuse VerificationPending. Reinstatement requires eligible reviewed evidence and leaves the shop closed until its owner explicitly opens it. No transaction-bearing seller is deleted. Applicable compliance requirements remain category/legal-policy dependent; references are not product-quality certification. No new public document-storage or bank-data endpoint is created.

Customer list/detail omits passwords, full addresses, phone/email and pickup secrets. Customer status changes cannot target Admin/self or a seller account through the customer restriction route. Existing account suspension policy rejects sessions; records remain available to authorized admin investigation and legitimate recovery after reinstatement. Old tokens stay revoked after reinstatement; the customer signs in again. No impersonation or permission-grant endpoint is added.

Product moderation is a separate admin-owned block on the existing Product. Seller status/publication edits cannot clear it. It gates public catalogue and new acquisition; original accepted/paid records and prices remain intact. Category visibility uses a monotonic admin version. Instant pickup monitoring returns a null collection deadline when the existing order has no stored collection deadline; the payment-hold expiry is not misrepresented as collection time. No endpoint directly edits inventory balances or committed group quantities; use the original authorized seller stock operation with evidence, or investigate without adjustment. There is no force-confirm or arbitrary pickup-complete operation.

Settings default to10000 paise,1440 activation minutes and1440 trial minutes. Optional future-operation limits retain existing bounds by default:1000000 purchase units,44640 group minutes and168 fulfillment hours after group close. Null optional fields preserve their current settings. All updates require MFA, a reason, expectedVersion and idempotencyKey, and audit old/new values. New settings do not shorten existing activation snapshots or rewrite campaign deadlines. Paid activation still requires original provider verification; free Trial/Promotion grants create zero-value entitlements without fake payments. Auto renewal remains disabled.

Marketplace availability reuses PublicSelling; support, listing, quantities and purchasing use existing centralized features/policies. Fixed commission/platform/pickup fees remain zero. Advanced commercial and delivery initiation cannot be enabled through the new Admin surface; the existing Seller admin feature route also rejects such enablement when Customer Phase1 is enabled. Existing historical refunds, reconciliation and authorized fulfillment operations are preserved. No delivery partner functionality is introduced.

## Financial interpretation

Platform-verified collection/revenue requires captured payment and immutable qualified PRODUCTION PhonePe mapping. UAT/Sandbox are synthetic and reported separately. Historical recorded payments without immutable environment qualification remain explicitly unqualified. The presence of a mapping or checkout URL alone does not verify money. Seller-recorded cash and direct UPI remain disclosed seller attestations and are excluded from platform collections and settlement estimates. Linked group counter receipts are represented once by their existing PaymentOrder; ordinary offline receipts remain their own source.

Product GMV, verified activation collections, earned activation revenue and commission are separate fields. Late activation captures awaiting refund are collections, not earned activation revenue. Recorded product value is the captured non-synthetic product amount less delivery and recorded refund obligations; pending/tentative money is excluded. It is a current-state monitoring measure, not audited accounting. Free entitlements do not create revenue. Completed refunds are separate from requested obligations. Refund paymentId resolves through the admin payment-detail endpoint; purpose distinguishes product purchases from activation, and activation refunds have null orderId. Group refund rows are canonical; their linked PhonePe refund rows are not counted again. Seller-recorded manual returns do not become provider-verified refunds.

No settlement/payout ledger exists in the inspected architecture. Settlement responses explicitly state ledger unavailable/execution disabled. Fulfilled entitlement estimates exclude activation/direct/synthetic/unqualified money, retain unfulfilled amounts as withheld, and conservatively reserve recorded refund obligations. Estimates are not instructions to pay or provider-confirmed completed settlements. Marketplace settlement onboarding, lawful deductions, tax/payment fees and reconciliation require external confirmation.

Existing resolution endpoints remain authoritative: `/api/v1/mvp/admin/refunds/{id}/retry`, `/api/v1/mvp/admin/fulfillments/{id}/refund`, original group/instant cancellation/refund/reconciliation services and existing job recovery. Follow their eligibility/retry guards and MFA policy. Do not create refunds by editing monitoring rows. General admin lists/details never return raw pickup QR/backup codes, hashes, guest bearers, checkout URLs, MFA keys or private seller cost.

## Examples and errors

Pause a product:

```json
{"idempotencyKey":"admin-product-review-001","expectedVersion":0,"blocked":true,"reason":"Applicable product evidence requires review"}
```

Update future policy:

```json
{"idempotencyKey":"admin-policy-001","expectedVersion":0,"dailyFeeMinor":10000,"durationMinutes":1440,"trialMinutes":1440,"reason":"Approved pilot policy","maximumPurchaseQuantity":1000000,"maximumGroupMinutes":44640,"maximumFulfillmentHours":168}
```

Respond publicly to an existing customer ticket:

```json
{"idempotencyKey":"admin-support-001","expectedStatus":"Open","status":"InProgress","body":"We are investigating this pickup issue.","internal":false,"reason":"Support investigation started"}
```

Internal notes use internal=true and are omitted from owner reads. Reply creation returns responseId and refreshed detail. Exact replay recovers the original response; a reused key with changed payload conflicts. Status changes use the existing Open/InProgress/Resolved/Closed customer states or Open/Reviewed/Closed seller states, with terminal-state guards.

Customer restriction uses `{idempotencyKey,expectedVersion,status,reason}`; read version from AdminMvpCustomerView. Category visibility uses `{idempotencyKey,expectedVersion,active,reason}`; read version from the existing admin categories response. Seller reviews and grants reuse the examples in the preserved Seller handoff.

Errors use existing ProblemDetails (`status`, `title`, `detail`, `instance`, `traceId`, `code`, optional validation errors). Expect400 invalid input/range,401 unauthenticated/revoked,403 unauthorized or missing MFA,404 missing/foreign owned support,409 stale version/state/idempotency conflict,429 rate protection,503 disabled/unconfigured operations. No real payment is enabled by these APIs.

## Database, validation and integration dependencies

An additive AdminMvpFoundation migration extends existing Product moderation, Category visibility version and Seller settings, and adds encrypted append-only responses linked to existing support records. Destructive Down is refused. Production migrations/grants are not run. Runtime grants are proved only with disposable test roles; production privileges require separately reviewed operational approval.

Focused tests and final file/evidence inventory are pending in ADMIN_MVP_PHASE1_BACKEND_VALIDATION.md. Admin Frontend must use the actual contracts, refetch versions after writes, preserve idempotency keys on retries, label financial evidence correctly, follow original resolution actions and keep unsupported payout/delivery/advanced controls unavailable.

Full combined regression remains deferred until Admin Frontend completes. Carry forward Seller2 unit failures,9 worker startup errors, incomplete520-case Chromium acceptance, standalone screen-reader and remaining Seller criteria. Customer frontend's real6kg synthetic-payment/pickup journey passed; Instant Buy, additional group/bulk/mixed scenarios, stale/duplicate/failed checkout, refunds, authenticated cross-customer isolation, complete screenshots and remaining48-item matrix entries remain unqualified. No deferred browser test is claimed as passed by backend tests.

Known public shop-card image/distance and other optional Customer presentation gaps do not require a new Admin authority; Admin product metadata and original group fulfillment deadlines are exposed directly. No sibling frontend source is changed. PhonePe live/UAT onboarding, marketplace settlement arrangements, applicable compliance, cancellation/refund/tax/invoice policies, terms/privacy, production configuration/security, Admin Frontend, combined regression and founder approval remain external release gates.
