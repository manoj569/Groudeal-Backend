# Screens 21–30 backend implementation

Baseline: `feature/physical-market`, `975996f22bf126c383b26767118a88c0b891012e`; locally available `origin/main`: `fece6b1d5bc4510492886d4106c984a1fac772eb`. These are local Git observations, not a fresh remote query. The backend started clean. Frontend Phase 1 changes remain untouched.

Frontend checkout was verified on `feature/mobile-first-responsive` at `2112e59`, with 14 modified tracked files and eight untracked Phase 1 files. UTF-8 normalized tracked-diff comparison and per-file SHA-256 checks of untracked files confirm preservation; no frontend source was written.

## Authoritative inputs and discrepancies

Read all three frontend `GROUDEAL_SCREENS_21_30_*` documents, screens 11–20 implementation/validation, first-ten frontend validation, and existing backend architecture, security, first-ten API handoff/validation and Module 7 documentation. The actual endpoints and EF model take precedence over historical prose.

The Phase 1 gap report correctly identifies missing instant catalog display fields, pickup credentials and refund reads. It does not mention the existing owned instant `/payment-status` endpoint, `/me/overview` unread count, or the absence of *any* instant seller readiness/redemption implementation. They have now been audited explicitly. `docs/architecture.md` describes the early physical-only/offline baseline; current code also supports PhonePe, tier campaigns, founder delivery and service redemption. A unified order feed is not required by the current two-source tab UI. No such feed was introduced.

## Architecture audit

One ASP.NET Core process, Application contracts, Domain entities, Infrastructure workflows, one EF/PostgreSQL database. Existing partial `Marketplace` workflows retain transaction ownership. API derives actors from validated JWTs; current role/account/token-version checks and Admin MFA remain in place.

| Area | Existing implementation and decision |
|---|---|
| Group history/detail | `Marketplace.MyOrders`, owned payment/reservation projections, database pagination/filter/counts, repeatable-read details, persisted timeline and refunds. Retained. |
| Group payment | Checkout quote/confirm/recovery and owned checkout status; PhonePe webhook inbox, leased reconciliation, mapping/amount/merchant validation. Retained. Browser redirects never capture payment. |
| Instant payment | `Marketplace.PhonePe.InstantPayments` and existing hosted initiation/payment-link state machine. Capture only after verified reconciliation; late/unfulfillable captures enter RefundPending. Added transactional customer notifications; financial decisions unchanged. |
| Instant reservation | `Marketplace.InstantOrders`, unique customer/idempotency key, customer advisory lock, seller lock, physical variant and pickup location validation, ten-minute stock hold. Retained. |
| Shared stock | `InventoryAvailability` subtracts campaign commitments and live instant holds/Paid/ReadyForPickup orders. Pickup deducts inventory and changes ReadyForPickup to Completed in the same seller-locked transaction, preserving free stock. |
| Group finalization | Existing tier/target/captured participation finalization, final amount and refund calculation, fulfillment creation. Retained. Paid participation does not imply campaign success. |
| Group fulfillment | Existing OrderFulfillment/PickupRecord, seller/campaign locks, service-specific presentation and redemption, Admin-only delivery operations. Retained. Instant orders have no campaign/reservation FK and therefore extend their own existing order aggregate rather than fabricate group records. |
| Refunds | Existing PhonePeRefundLink, payment mapping, guarded full instant refund reconciliation and durable jobs. Added owned read projection and confirmed-refund notification. No refund initiation, amount policy or commission change. |
| Cancellation | Existing group financial/legacy cancellation and unpaid instant hold release. Added explicit paid guard/reload and one transactional instant cancellation notification. Same-state cancellation retries remain idempotent. |
| Notifications/audits | Existing durable `internal_notifications` with unique deduplication key, audit logs in business transaction. Added instant event types and read-only typed metadata; no broker or external delivery. |
| Profile/addresses | CustomerProfileService + CustomerAuthenticationService; owned address ciphertext, serialized default changes, overview, supported identity updates and session security. Retained. Existing overview OrderCount is group payment-order count, not a combined history total. |
| Support | Existing owned list/detail/create, bounded category/subject/message, status and pagination. No order FK, conversation/replies, SLA or contact invented. |
| Workers | Existing expiry/finalization, PhonePe recovery/refund/inbox workers unchanged. Tests disable application workers unless a test explicitly exercises them. |
| CORS/configuration | Existing origin allowlist unchanged. Production service areas remain unconfigured/fail closed. No delivery coverage, live payment configuration or production permissions changed. |

## Screen classification

Classes: **1** existing/sufficient, **2** additive extension, **3** missing capability implemented, **4** external configuration/provider verification, **5** separate MVP enhancement/policy.

| Screen | Classes and outcome |
|---|---|
| 21 Payment result | 1 group checkout; 2 instant owned payment status/provider mapping and conservative retry flag; 4 authorized hosted PhonePe UAT initiation/return verification. |
| 22 Confirmation | 1 group package/seller/commercial/campaign fields and fulfillment detail; 2 instant product/variant/unit/seller/location display. Images can use existing public catalog/deal lookups; historical image snapshots are not promised. |
| 23 My Orders | 1 separate histories retained; 2 instant status filter and batched display hydration. Independent pages do not imply global ordering. 5 global cross-source cursor/filters if later approved. |
| 24 Detail/tracking | 1 recorded group timeline; 2 instant ready/completed/cancelled timestamps and display. No manufactured preparing history, GPS or ETA. |
| 25 Pickup | 1 existing group/service passes; 3 secure instant pass, seller queue, readiness and atomic redemption. |
| 26 Cancellation/refunds | 1 existing group rules and unpaid instant cancellation; 2 owned instant refund records; 5 paid instant cancellation policy/deadlines/reason menu require approval. |
| 27 Notifications | 1 feed/unread/per-item read; 2 unread count, read-all, instant authoritative events and typed metadata. 5 optional external delivery and richer legacy message content. |
| 28 Account | 1 profile/overview/addresses/sign-out/identity flows. 5 synchronized wishlist, account deletion and new password workflows. |
| 29 Support | 1 existing owned ticket workflows; 5 explicit order association/replies require a separate approved contract. Free-form ticket text may contain an order reference but is not a validated order association. |
| 30 How it works | 1 static explanation currently correctly separates payment/group success and limits pickup/cancellation to backend eligibility. 5 no backend endpoint needed. |

## Instant pickup security

The existing InstantOrder gains only nullable readiness/security fields and zero-default counters. No new order, payment, pickup or delivery table. Existing CompletedAtUtc/CancelledAtUtc/PaidAtUtc remain authoritative. No historical readiness values are backfilled.

Customer issuance and seller writes use existing seller-first PostgreSQL locks, reload tracked orders after lock acquisition, and revalidate ownership, active accounts/approved retailer, captured payment, legal status and absence of any instant refund mapping. Only Paid can become ReadyForPickup. Repeated ready returns the original timestamp. Only ReadyForPickup can issue or redeem a pass. Completion has no direct status-mutation bypass.

Pass uses the existing `FulfillmentPass`/`SecretRequest` contracts: random 32-byte QR token (64 hex characters), random six-digit ASCII backup code, ten-minute expiry and one-minute regeneration cooldown. Reuses the group domain-separated HMAC helper with a distinct instant purpose and order ID/version binding; high-entropy token uses existing SHA-256 digest. Only hashes persist. Group purpose/input encoding are unchanged. Constant-time comparison, five failed bounded verification attempts and fifteen-minute persistent lockout; issuance never clears failures/lockout. Regeneration invalidates both older credentials. JWT signing-key rotation invalidates outstanding backup codes; customers can request new passes after cooldown. A pass expiry is separate from the original *unpaid* hold expiry.

Wrong seller/customer gets 404; role mismatch 403; unauthenticated 401; ineligible/replayed completion 409; invalid/expired pass 400; issue cooldown/lockout 429. Successful redemption clears credentials, records completion, consumes stock once, increments inventory version, and writes audit/notification atomically. Concurrent callers produce one success and conflicts for the rest. Replay is rejected rather than treated as a second successful collection. A lost response is resolved by reading the owned order; never keep retrying a used pass.

HTTP no-store remains global and is explicit on owned instant/pass and notification groups. Pickup secrets never appear in order DTOs, notifications or audits. Request bodies must remain excluded from proxy/analytics logging. Existing `pickup` limiter is 30 operations/minute per actor plus global IP limit; persistent attempt protection works across instances, but HTTP limiter counters remain process-local.

## Database and changed files

`20261130155328_AddInstantPickupPass` adds eight columns only to instant_orders. Existing PK/FK/status and customer/idempotency constraints remain. Hash columns are varchar(64). No speculative index: requests use the existing primary key; no token-wide lookup is needed. Down refuses destructive downgrade before any schema change, matching existing data-preservation requirements. SQL and deployment requirements are separate deliverables.

Production source changes: API InstantOrderEndpoints/OperationsEndpoints; Application InstantOrderContracts/OperationsContracts; Domain InstantOrders/Operations; Infrastructure Database.InstantOrders, Marketplace.InstantOrders, new Marketplace.InstantFulfillment, Marketplace.Operations, Marketplace.PhaseOne.Fulfillment (shared hashing overload), Marketplace.PhonePe.InstantPayments, Marketplace.PhonePe.Refunds; migration/designer/model snapshot. Tests: new Screens21To30Tests, added notification/read assertions in PhonePeInstantPaymentTests/PhonePeInstantRefundTests, and failed-setup ownership cleanup in BackendTests. Four Phase 2 reports plus generated migration SQL complete the handoff. Exact final changed inventory is recorded in validation evidence.

The completed full regression invocation ran 517 cases: 515 passed and two cancelled during existing registration/setup calls. It was not a clean full-suite pass. Subsequent test-only cleanup ensures a failed Setup disposes clients and its host before ownership can be transferred to the caller; a deterministic ApplicationStopped regression verifies the failure path. Shipping API logic did not change after the full invocation. See validation for final focused results and the remaining clean-full-suite requirement.

See API handoff, validation and deployment requirements for contracts, executed results and remaining acceptance gates. Implementation completion alone does not certify production readiness.
