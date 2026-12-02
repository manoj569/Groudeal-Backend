# Groudeal customer backend final regression — Phase 4

Validation updated 2026-12-02 (Asia/Calcutta). **NO-GO FOR GITHUB PUSH AND CI VERIFICATION. A clean complete 521-case backend invocation is still required.**

| Gate | Result |
|---|---|
| Backend restore / Release build | Passed; zero build warnings/errors |
| Backend complete units | 260/260 passed in the current full runner |
| Backend focused PostgreSQL | 11/11 passed; real worker shutdown/restart/health, hold release, old-order migration and prior setup failures |
| Backend complete PostgreSQL | Aborted: 357 passed, 1 failed; 358 executed, 163 incomplete of 521. TRX reports zero skips; this is not a complete or passing suite |
| EF pending model changes | Final model-only check passed; no pending changes; used a non-service loopback placeholder, without a database connection |
| Frontend typecheck / lint | Passed; repeated after the final acceptance helper edits |
| Frontend complete units | 397/397, 23 files, zero failures/skips |
| Frontend production/PWA build | Passed, 102 precache entries |
| Applicable customer desktop browser suite | 210/210 in one invocation, zero failures/skips/retries, 12.4 minutes |
| Mobile marketplace smoke | 4/4, zero failures/skips/retries |
| Real PostgreSQL browser journeys | 7/7 in one invocation, zero failures/skips/retries, 92.47 seconds |
| Real journey database/restore orchestrator | 1/1 passed separately from the canonical 521 cases |
| npm / NuGet advisories | Zero npm vulnerabilities; all six .NET projects clear |
| Secret and generated-artifact scan | No actual exposed secrets or tracked generated artifacts |
| Working-tree / staged whitespace | Final working-tree and cached diff checks passed in both repositories; all four exit codes are zero |

## Corrections and retained behavior

Existing Phase 2/3 application work was continued. Backend setup failures now dispose owned hosts, with value-free opt-in lifecycle/resource observations. Ordinary test hosts disable unsolicited background processors against shared scenario databases; real lifecycle/restart/poison-campaign/production-health tests explicitly enable them. Explicit processors retain their assertions. Three new PostgreSQL facts cover hold release, old-order upgrade preservation and controlled-worker defaults. No business deadline, ownership, financial, concurrency or security assertion was weakened.

The wishlist regression retains save/render/screenshot/remove/empty-state assertions, checks the actual pressed state and storage acknowledgement, follows the real SPA link and separately reloads. Stale fixtures/selectors were aligned with the current UI, including realistic 15-minute auth expiry rather than an overflowing 2099 browser timer. No account synchronization or wishlist redesign was introduced. The only Phase 4 shipping frontend edit changes the message for cancelled/refunded participation without fulfillment to say it is closed. Its original dirty source was hash-verified and backed up; layout/actions/financial behavior remain intact.

The dependency correction changes twelve development version paths and no runtime package versions. Exact overrides select cross-spawn 7.1.0, Glob 14.0.6 and minimatch 11.0.10 for affected modern consumers. Workbox's declared Glob 11 range has no patched backport; the explicit major override passed actual units, build/PWA and all customer browser tests. Initial npm findings were one critical and ten moderate; final audit is clear. Node's supported system CA option resolved registry certificate validation without disabling TLS or changing npm configuration.

## Real PostgreSQL acceptance

The qualifying fresh run is `browser-416e97f5654d4abcb278efcfa71fa92d`. All seven Chromium cases and the separate database/backup orchestrator pass. Actual database/user/address/port and current migrations were verified. The ordinary authentication IP quota remains 10/minute; TestServer's documented transport callback models distinct loopback devices behind a capability-protected test bridge. Per-user, checkout and pickup limits remain enabled.

1. Eligible paid group cancellation shows INR 80 pending, then exactly one completed refund through the existing processor. Duplicate cancellation does not add another refund; campaign hold is released and physical stock is unchanged.
2. Supported SandboxPay failure produces the real failed payment state. Refresh and reauthentication recover the same order.
3. Unpaid Buy Now cancellation visibly releases its quantity-1 hold. Backend physical/free/version snapshots before and after are equal; Back/Forward does not release twice. The separate backend regression verifies duplicate cancellation, one audit and no payment link.
4. Buy Now starts at home/location/discovery, preserves login return, buys quantity 2 at the server amount INR 200, initiates one actual checkout and uses a synthetic provider HTML document. The authorized helper reconciles verified events through the existing inbox/lease/payment transaction. Browser reads confirmation/history/details, requests QR plus six-digit backup after seller readiness, then reads completion after seller redemption. Replay is rejected and another customer is denied access.
5. Group payment initially remains participation. Actual filler quote/confirmation/payment APIs reach capacity; seller finalizes the INR 60 tier, existing processors complete tier refunds, and the primary browser confirms its fulfillment choice. Seller readiness, browser pass, both actual handovers and replay rejection produce a genuinely Completed campaign and completed customer order.
6. Account, notifications, support, How It Works, address reload/reauthentication, logout, Back/Forward, invalid private reference and no private API cache all pass, without automatic commerce writes.
7. A separate unpaid order expires against the authoritative test clock. Reload/history traversal cannot recreate checkout or payment.

The final database proves stock 14 -> 8 exactly (instant 2 + group 4), one completed instant order for INR 200, one instant payment link and one payment-capture/pickup audit each. Three captured group payments total INR 400; three completed refunds total INR 160, leaving INR 240 for four units at INR 60. The actual journey database was dumped and restored into a separate disposable database; the completed order, migration history and all eight columns survived. This does not establish production recovery.

Only a fake external provider document is intercepted. No transaction API response is mocked; shipping HTTP rejects external payment-provider traffic and no live OTP is configured. Seller/provider helper routes exist only in the test source copy, never the shipping API. Service workers are blocked for these transaction tests; installed hosted-PWA behavior is not claimed.

## Security, migration and rollback

Actual staged, changed and tracked source was reviewed for credentials, connection strings, JWT/payment/API secrets and private keys without printing values. The scan reviewed 36 backend and 49 frontend changed files and 366/311 tracked paths. Its existing matches are marker-only synthetic private-key fixtures in `scripts/tests/verify-sprint51-staging-diagnostics.Tests.ps1` (lines 57, 122) and the Neon refusal guard in `src/GroupBuy.API/ReadOnlyVerification.cs` (line 17). They are not exposed credentials. Other reviewed literals are random generated development passwords, environment references, placeholders and synthetic test identities. No actual exposed credential was identified. `.local`, generated credentials, PostgreSQL data, local media, logs, bin and obj are ignored; none are tracked.

`20261130155328_AddInstantPickupPass` adds only ReadyAtUtc, PickupTokenHash, PickupCodeHash, PickupCodeVersion, PickupIssuedAtUtc, PickupExpiresAtUtc, PickupFailedAttempts and PickupLockedUntilUtc. Generated SQL matches `docs/screens21-30-instant-pickup.sql` after newline normalization. A passing regression migrates the previous AddCatalogImages schema with a real synthetic old order, preserves owner/idempotency/quantity/amount/times/status, then checks all eight columns (six nullable defaults and two zero counters). Plaintext credentials are not persisted. Existing table-level grants cover additive columns; column-level environments require explicit eight-column review.

The canonical suite contains actual OpenAPI/privacy, runtime role no-DDL/no-audit-delete and native backup/restore tests. Current full-suite confirmation remains blocked. OpenAPI passed in the interrupted invocation; this does not constitute complete security-suite success. Down throws to prevent losing security history. Any separately approved application rollback must retain the additive schema and explicitly handle already-paid/ready instant orders; retaining columns alone does not prove older-application compatibility. No downgrade or production grant change was attempted.

## Attempts retained as evidence

The earlier backend 520-case invocation aborted: 378 executed, 376 passed, two setup failures, 142 not run. It is not a passing full suite. Registration/setup cancellations occurred with low free RAM and recorded sleep/resume events; neither is declared the sole proven cause. Ordinary-worker isolation is a concrete fixture correction, not proof of the timeout cause. The focused run passed 11/11 after corrections. The current canonical count is 521.

Frontend complete attempts retained: 166 passed/44 failed, then 191 passed/19 failed, followed by a 34/34 focused pilot and the qualifying 210/210 invocation. Earlier failures were preserved; no automatic retries or skips were added. Failed real runs progressed from fixture IP quota and first-visit location setup through stale status/refund/navigation/heading assertions. Attempts 8 and 9 each passed five cases, failed the sixth and did not run the seventh. The final attempt passed all seven plus aggregate/restore checks. Previous partial attempts do not replace the qualifying complete invocation.

## Evidence and preservation

Backend evidence root: `D:/Manoj/Group-Buy/Group-Buying Backend/.local/customer-1-30-final-validation/`.
Frontend evidence root: `D:/Manoj/Group-Buy/Group-Buying Frontend/.local/customer-1-30-final-validation/`.

- `initial-baseline.json`, `preservation-check.json`: backend initial 25 dirty paths and frontend initial 30; heads unchanged, no missing/unexpected changes; all 36 previous Phase 3 PNGs unchanged, including the 20 primary captures.
- Backend `backend-7dcf0e9b9b5d4137a83cb2d3ab63de0e/`: current restore/build/unit/full-integration/model/cleanup evidence.
- Backend `browser-416e97f5654d4abcb278efcfa71fa92d/`: passing native orchestrator TRX, real browser log, business assertions, restored-database proof, identity/source/acceptance manifests and lifecycle diagnostics.
- Frontend `frontend-qualified/`: complete 397-unit/210-desktop/4-mobile/build result archives and qualifying input hashes.
- Frontend `real-qualified/`: complete seven-case JSON, executed spec, qualifying input hashes and all 16 new genuine PNGs.
- Backend `current-visual-evidence.json`: each new image hash, bitmap dimensions and original viewport dimensions.
- Backend `current-change-inventory.json`: exact path/hash inventory; inventories below are reviewable paths, not a staging instruction.

New captures cover failed payment, pending/completed group refunds, cancelled group, released unpaid instant hold, full Buy Now confirmation and completed group pickup, plus authoritative unpaid expiry. Each has 393x852 and 1440x900 viewports, with full-page bitmap height allowed to differ. Reference/QR/backup-code masks protect identifiers and one-time credentials. Normal scrolling places the mobile fixed bar at the footer; a capture-only rule hides only the normally offscreen, unfocused skip-link artifact. No financial state or visible application content was fabricated. All required states were visually reviewed.

Only newly created loopback PostgreSQL clusters/databases were used. Protected Sprint 5.1 resources, populated development data/media, Neon and production configuration were untouched. Native harness cleanup proves its PostgreSQL PID absent; completed owned data/source copies are removed only after path/reparse/process checks, retaining logs/manifests/executed harness snapshots. Final full-run cleanup proves no owned PostgreSQL PID, zero new TLS PostgreSQL PID files and zero new API processes. The final task-owned data directory is removed; logs are retained in `final-cluster-data-cleanup.json`. All ten native browser data/source copies are removed with snapshots retained. No commits, pushes, merges, production migrations, deployments or live transactions occurred.

## Screens 1–30 readiness

All rows are implemented. Local UI verification and hosted UAT are separate; the combined backend gate is blocked pending a clean full invocation. Registration/OTP/Google use synthetic boundary coverage, not live delivery.

| Screen | Name | Implementation | Local evidence | Hosted |
|---|---|---|---|---|
| 01 | Location | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 02 | Home | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 03 | Group Deals | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 04 | Group Deal Details | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 05 | Buy Now | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 06 | All Categories | Implemented | 210-case fixture regression | Verification pending |
| 07 | Category Details | Implemented | 210-case fixture regression | Verification pending |
| 08 | Search | Implemented | 210-case fixture regression | Verification pending |
| 09 | Local Sellers | Implemented | 210-case fixture regression | Verification pending |
| 10 | Storefront | Implemented | 210-case fixture regression | Verification pending |
| 11 | Request a Deal | Implemented | 210-case fixture regression | Verification pending |
| 12 | Community Demands | Implemented | 210-case fixture regression | Verification pending |
| 13 | Demand Details | Implemented | 210-case fixture regression | Verification pending |
| 14 | Wishlist | Implemented | 210-case fixture regression | Verification pending |
| 15 | Purchase Review | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 16 | Login | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 17 | Registration | Implemented | 210-case fixture regression | Verification pending |
| 18 | My Addresses | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 19 | Checkout | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 20 | Payment Selection | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 21 | Payment Result | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 22 | Order Confirmation | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 23 | My Orders | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 24 | Order Details | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 25 | Pickup Pass | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 26 | Cancellation and Refund | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 27 | Notifications | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 28 | Account and Settings | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 29 | Help and Support | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |
| 30 | How Groudeal Works | Implemented | 210-case fixture regression; real PostgreSQL journey | Verification pending |

## Hosted requirements and founder handoff

These are external release requirements, distinct from local feature push/CI: approved PhonePe sandbox credentials; stable HTTPS frontend origin, API origin, CORS, return and webhook configuration; hosted status/reconciliation/refund UAT; approved OTP destination isolation/delivery; legal-document routes and consent-version verification; production restorable-backup proof; separately approved additive migration and runtime-grant review. Render/Vercel settings were not changed. Production delivery coverage remains intentionally unconfigured and fails closed.

Intentionally deferred: paid instant cancellation, account-synchronized wishlist, GPS delivery tracking and additional seller/admin UI scope. Service fulfillment retains service semantics; no production service areas or localities were invented.

After all local gates are green, the founder may review every staged/untracked path and approve separate commits. Suggested messages: backend `feat: complete customer order fulfillment and regression coverage`; frontend `feat: complete customer journeys and release regression coverage`. Commands below are for founder review only; none were executed:

```powershell
# Backend: feature/physical-market
Set-Location 'D:\Manoj\Group-Buy\Group-Buying Backend'
git status --short
git diff --check
git diff --cached --check
# Stage only the reviewed inventory, then inspect git diff --cached.
git commit -m "feat: complete customer order fulfillment and regression coverage"
git push --set-upstream origin feature/physical-market
# Frontend: feature/mobile-first-responsive
Set-Location 'D:\Manoj\Group-Buy\Group-Buying Frontend'
git status --short
git diff --check
git diff --cached --check
# Stage only the reviewed inventory, then inspect git diff --cached.
git commit -m "feat: complete customer journeys and release regression coverage"
git push --set-upstream origin feature/mobile-first-responsive
```

GitHub Actions must independently pass restore/build, 260 backend units, all current 521 PostgreSQL integrations in one invocation, EF/OpenAPI/security checks, frontend npm ci/typecheck/lint/397 units/build, the complete applicable 210 desktop cases and mobile checks. Run the seven-case native acceptance harness as a separate required gate with disposable PostgreSQL, fake provider only and fresh browser devices. Focused passes and historical green CI do not replace current full results.

Before any separately authorized Render deployment: review exact migration SQL, approved backup/restore, migrator/runtime separation and grants, additive compatibility and rollback handling. Before Vercel: approve stable frontend/API origins, CORS and HTTPS return handling; verify no secrets in public build values and avoid preview origins for payment UAT. Hosted sandbox UAT must exercise capture, failure, late/duplicate callback, status reconciliation, refunds, auth return and one-time handover. No instruction here authorizes deployment or live activation.

## Exact changed-file inventory

### Backend: 36 files on `feature/physical-market`

```text
.gitignore
docs/GROUDEAL_CUSTOMER_BACKEND_FINAL_REGRESSION.md
docs/GROUDEAL_SCREENS_21_30_API_HANDOFF.md
docs/GROUDEAL_SCREENS_21_30_BACKEND_IMPLEMENTATION.md
docs/GROUDEAL_SCREENS_21_30_BACKEND_VALIDATION.md
docs/GROUDEAL_SCREENS_21_30_DEPLOYMENT_REQUIREMENTS.md
docs/screens21-30-instant-pickup.sql
scripts/verify-customer-journeys.ps1
src/GroupBuy.API/InstantOrderEndpoints.cs
src/GroupBuy.API/OperationsEndpoints.cs
src/GroupBuy.Application/InstantOrderContracts.cs
src/GroupBuy.Application/OperationsContracts.cs
src/GroupBuy.Domain/InstantOrders.cs
src/GroupBuy.Domain/Operations.cs
src/GroupBuy.Infrastructure/Database.InstantOrders.cs
src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs
src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs
src/GroupBuy.Infrastructure/Marketplace.Operations.cs
src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs
src/GroupBuy.Infrastructure/Marketplace.PhonePe.InstantPayments.cs
src/GroupBuy.Infrastructure/Marketplace.PhonePe.Refunds.cs
src/GroupBuy.Infrastructure/Migrations/20261130155328_AddInstantPickupPass.Designer.cs
src/GroupBuy.Infrastructure/Migrations/20261130155328_AddInstantPickupPass.cs
src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs
tests/CustomerJourneyHarness/Phase4BrowserHarness.cs
tests/CustomerJourneyHarness/README.md
tests/GroupBuy.IntegrationTests/BackendTests.cs
tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs
tests/GroupBuy.IntegrationTests/OperationalSecurityTests.cs
tests/GroupBuy.IntegrationTests/OperationsTests.cs
tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs
tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs
tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs
tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs
tests/GroupBuy.IntegrationTests/TestHostDiagnostics.cs
tests/GroupBuy.IntegrationTests/WorkerRestartRecoveryTests.cs
```

### Frontend: 49 files on `feature/mobile-first-responsive`

```text
.gitignore
docs/GROUDEAL_CUSTOMER_1_30_FINAL_TEST_PLAN.md
docs/GROUDEAL_CUSTOMER_1_30_FINAL_VALIDATION.md
docs/GROUDEAL_CUSTOMER_RELEASE_READINESS.md
docs/GROUDEAL_SCREENS_21_30_API_GAP_ANALYSIS.md
docs/GROUDEAL_SCREENS_21_30_PHASE1_VALIDATION.md
docs/GROUDEAL_SCREENS_21_30_PHASE3_INTEGRATION.md
docs/GROUDEAL_SCREENS_21_30_PHASE3_VALIDATION.md
docs/GROUDEAL_SCREENS_21_30_UI_DESIGN.md
e2e/checkout.spec.ts
e2e/customer-auth.spec.ts
e2e/customer-journeys.spec.ts
e2e/customer.spec.ts
e2e/demand.spec.ts
e2e/discovery.spec.ts
e2e/fixtures/diagnostics.ts
e2e/fixtures/discovery.ts
e2e/group-deals.spec.ts
e2e/home.spec.ts
e2e/module3-visual.spec.ts
e2e/module4-visual.spec.ts
e2e/navigation.spec.ts
e2e/orders.spec.ts
e2e/phase-one.spec.ts
e2e/real/customer-final.spec.ts
e2e/service-orders.spec.ts
package-lock.json
package.json
playwright.config.ts
playwright.real.config.ts
src/account.tsx
src/checkout/instant.tsx
src/checkout/pages.tsx
src/customer-service.css
src/discovery/chrome.tsx
src/discovery/pages.tsx
src/main.tsx
src/notifications.tsx
src/orders/instant-api.ts
src/orders/instant-pickup.tsx
src/orders/instant.tsx
src/orders/pages.tsx
src/orders/shared.tsx
src/orders/style.css
src/support.tsx
src/tracking.tsx
src/types.ts
tests/instant-order-presentation.test.ts
tests/orders.test.tsx
```


## Current full-run interruption

The current full runner `backend-7dcf0e9b9b5d4137a83cb2d3ab63de0e` passed restore, zero-warning build and all 260 units. Windows event 42 records sleep at 01:58:41 IST on 2026-12-02; Power-Troubleshooter event 1 records wake at 07:57:18. `Pilot_async_capture_refunds_when_checkout_participants_or_resources_become_unavailable(resource: "customer")` then failed in Setup/Register with TaskCanceledException before financial assertions, with a six-hour test duration. `interruption-evidence.json` retains event timestamps and a subsequent free-RAM measurement of 383624 KiB. Memory and sleep are observed conditions; a sole cause is not asserted. The existing temporary thread awake guard does not establish protection from lid/manual sleep. No power-plan settings were changed. This invocation cannot qualify for GO even if every remaining case passes; a clean uninterrupted full run is required.

## Final local decision and remaining blocker

The second full invocation ran for 7.6479 elapsed hours including system sleep. It was deliberately stopped after its already-recorded setup failure and continued severe memory pressure; only the verified task-owned testhost was stopped. This was not an unexplained application crash. Final TRX: 358 executed, 357 passed, one failed, zero reported skips; 163 of 521 are incomplete. No full-suite pass is claimed. Runner finally stopped the isolated cluster, released its temporary awake request and restored process environment variables. `14-cleanup.log` reports False/0/0 for owned PostgreSQL PID/new TLS clusters/new APIs. `final-cluster-data-cleanup.json` confirms its disposable data removed. The active test at termination is incomplete, not proven defective.

Required correction before GO: free sufficient RAM (roughly 2 GiB additional headroom was requested), keep the machine awake with its lid open, and obtain one clean all-521 PostgreSQL invocation with zero failures and unexplained skips. Recheck the named interrupted setup case and diagnose any failure that reproduces without interruption. Do not extend existing deadlines, suppress assertions, add unconditional retries, force GC or convert incomplete cases into skips. A fresh model check is already clean; no migration or production change is needed for that check.

The qualifying frontend application/dependency inputs passed 397 units, 210 applicable desktop cases, four mobile cases, production/PWA build and seven actual PostgreSQL browser journeys plus aggregate/restore assertions. These passes are retained; they do not replace the missing complete backend gate. Hosted sandbox/deployment requirements above remain separate future approvals. No commit, push, merge or deployment is authorized by this NO-GO.

Final post-documentation verification: frontend typecheck and lint exit zero; EF model check clean; security scan has no actual exposed credentials or tracked generated artifacts; preservation confirms unchanged heads and all 36 previous PNGs. `final-cleanup-verification.json` reports zero task-owned processes, data directories, source copies and temporary password files. `final-whitespace.json` records all four backend/frontend working-tree/cached checks passing. Exact final inventories remain 36 backend and 49 frontend files. All logs and qualifying evidence remain available.

NO-GO FOR GITHUB PUSH AND CI VERIFICATION
