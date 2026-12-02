# Screens 21–30 backend validation

**NO-GO FOR PHASE 3 FRONTEND INTEGRATION.** Required MVP API gaps are implemented, but there is no clean full PostgreSQL run for the final 518-case test tree. The completed full invocation ran 517 cases with 515 passes and two registration/setup cancellations. Both failed cases passed in the final focused run; that does not replace a clean full-suite result.

## Baseline and safety

Backend started clean on feature/physical-market at975996f; locally available origin/main fece6b1. Frontend read-only Git inventory contains14 modified tracked files and8 untracked Phase1 files. No frontend edits, resets, stashes, commits/pushes, deployments or production actions are authorized/performed.

Protected Sprint5.1 container/volume/database/network/55432 endpoint/roles are excluded. Existing populated first-ten development API remains running and untouched; its Debug DLL lock caused the initial Debug build failure. Release configuration isolates build/test binaries from that process.

## Restore and build

Initial restore passed. Initial Debug build failed with MSB3027/MSB3021 file-copy errors because the preexisting API held Debug assemblies open; no process was stopped. First Release build exposed xUnit2031 in a new assertion. Assertion was corrected using the analyzer's predicate overload. Subsequent Release build passed with0 warnings/errors; a further harness build includes final API/filter/test changes.

## Disposable PostgreSQL and quality gates

Task-local harness `.local/screens21-gate.ps1` adapts existing `scripts/verify-module7-readiness.ps1`. Fresh GUID PostgreSQL17 cluster under ignored backend .local, random generated password, ephemeral loopback port excluding55432, task-specific bootstrap role; test fixture validates loopback/protected exclusions and creates/drops random groupbuy_test databases. No persistent development or production database is used. Native TLS fixtures retain their own disposable safety/cleanup. Harness restores temporary environment and stops only owned cluster/resources in finally. Temporary thread sleep request is released at cleanup; saved Windows power settings are unchanged.

Focused suite includes Screens21To30 tests and existing OpenAPI schema regression. Full unit and PostgreSQL integration suites, pending-model check, offline SQL generation, dependency vulnerabilities, whitespace, secret/production-connection review and cleanup results will be recorded below. Prior sessions' results are historical context only and are not counted as current passes.

## Initial failures and superseded runs

- `.local/screens21-40f6322d3b674838b17ab6a63e2f7579`: restore/build passed; focused16 executed,9 passed/7 failed. All seven failures were the new test comparing initial .NET100ns precision with PostgreSQL microsecond persistence. The test now compares the persisted readiness timestamp against readiness retry, retaining exact idempotency verification. Cleanup recorded zero owned PostgreSQL/TLS/API processes remaining.
- `.local/screens21-94e958d2ff224e05b7b3b34167ad790f`: restore/build and260/260 unit tests passed. Expanded focused run was deliberately interrupted after detecting incremental output older than the latest cooldown-source edit. Only its verified descendant testhost was stopped; the still-running harness executed finally and verified zero remaining owned PostgreSQL/TLS/API processes. This aborted run is not presented as a focused/full-suite pass. A compiled-source freshness assertion was added to the ignored task harness before rerunning.
- Main gate `.local/screens21-d2969f28a36e4a4a8f1e7252f3cda491`: restore passed, Release build passed with 0 warnings/errors in 1m41.44s, source freshness checks passed, full unit 260/260 passed in 19.7883s. Focused 34/34 passed in 4.9883 minutes, zero failures/skips/aborts. Full integration completed all 517: 515 passed, 2 failed, 0 skipped, 0 aborted, console duration 1.3378 hours. Its finally cleanup verified no owned PostgreSQL PID file, no new TLS PostgreSQL process and no new API process remaining. This invocation preceded the test-only failure-cleanup improvement described below; shipping API code has not changed since it ran.

## Coverage added

Seventeen new PostgreSQL cases: 14 instant pickup scenarios (QR, backup code, concurrent redemption, wrong seller/customer, expired pass, lockout, regeneration, unpaid/cancelled/refund-pending/refunded/completed/not-ready), notification ownership/bulk read/idempotency/OpenAPI schema privacy, support ticket validation/ownership/list/detail, and deterministic failed-setup host disposal. Existing eight instant payment and nine instant refund reconciliation scenarios now additionally verify safe owned status/refund projections and exactly-once notification counts, including duplicate/concurrent processing. Existing group ownership/payment/finalization/refund/fulfillment, authentication and discovery remain in the full regression suite. Saved-address encryption/ownership/default behavior was audited in source; this checkout has no dedicated backend saved-address CRUD test cases. Historical Phase 1 browser/API address checks are not counted as current backend-suite coverage. No address behavior was modified.

## Full-suite setup failures observed

The final-source full invocation has reported the following failures during existing `Setup` → `Register` HTTP calls, before reaching each test's business assertions:

- `Module4_multiple_seller_offers_share_only_the_demand_and_reject_cross_seller_edits` — TaskCanceledException, HTTP content-stream copy cancellation/client-aborted request, Module4GroupDealTests.cs:162 → BackendTests.cs:205/188.
- `Admin_summary_and_governance_reads_include_real_inactive_private_records_without_pickup_secrets` — same registration/setup cancellation, AdministrationTests.cs:31 → BackendTests.cs:205/188.

No assertions or request timeouts were changed. The full run completed before isolated retries. A focused retry cannot turn this invocation into a clean full-suite pass.

Resource evidence at 2026-11-30T17:15:14Z: physical total 8,075,316 KiB, free 570,188 KiB; task testhost private memory 2,987.5 MiB versus resident 406.7 MiB. Earlier free-memory observations were approximately 0.3–0.7 GiB. These measurements and slow process/filesystem operations are consistent with resource pressure, but do not alone prove the cause of either cancellation. No dump containing secrets was collected. Evidence: `.local/screens21-phase2/resource-observation.json`.

## Test-only failure ownership fix

Setup previously created its ApiFactory/clients before returning a tuple to callers' using statements. If Register or any later setup step threw, no caller received ownership, so the host could remain alive; expiry-worker errors continued after the corresponding fixture database was dropped. Setup now catches failure, disposes all created clients and awaits factory disposal, then rethrows the original exception. A cleanup failure is aggregated with the original rather than hidden. Success-path ownership, assertions, timeouts, role/MFA rules and product behavior remain unchanged.

The new deterministic regression injects a synthetic failure immediately after host startup and asserts ApplicationStopped before the original exception reaches the caller. Final focused gate `.local/screens21-de7e94b4921b4b87aed528790a3b2210` restored and rebuilt successfully with 0 warnings/errors in 33.42 seconds. All 37 focused cases passed in 7.2061 minutes with zero failures/skips/aborts: prior focused coverage, the new host-lifetime case and both full-suite failed tests. The final test tree contains 518 integration cases; a clean full invocation of those 518 remains outstanding. No shipping API code was changed after the 517-case full run. The two legacy cases passed individually within this fresh focused invocation in 11s and 8s respectively; no request timeout was increased.

## Final quality-gate results

| Check | Result |
|---|---|
| NuGet restore | Passed; auditing enabled, final retry restore up to date. |
| Release build | Passed, 0 warnings/errors; final build includes test-only setup cleanup. |
| Full unit suite | 260 executed, 260 passed, 0 failed/skipped/aborted. Shipping code did not change afterward. |
| Initial corrected focused run | 34/34 passed on shipping source used by the full run. |
| Completed full PostgreSQL invocation | 517 executed, 515 passed, 2 failed, 0 skipped/aborted; not clean. |
| Final focused verification and retries | 37/37 passed, including both prior failures and host-disposal regression. Subset, not a full pass. |
| EF pending-model-change check | Passed: “No changes have been made to the model since the last migration.” |
| Migration SQL generation/review | Passed offline; only eight additive instant_orders columns and migration history entry; no production execution. |
| OpenAPI generation/schema privacy | Passed through actual `/openapi/v1.json` requests; new paths/schema verified, pickup hashes absent. |
| Dependency vulnerabilities | No vulnerable packages reported across all six projects including transitive packages. |
| Whitespace | Main/focused harness git checks passed; final tracked/staged/new-file checks recorded below. |
| Secret/production connection review | No actual secrets or production connection strings added; final 25-file scan recorded below. |
| Frontend preservation | Tracked UTF-8 diff and all eight untracked SHA-256 fingerprints unchanged. |
| Owned-resource cleanup | All four task clusters stopped and data directories removed; no PID/password files remain; temporary sleep guard released; preexisting development API preserved. |

## Cleanup verification

Each harness verified zero remaining owned PostgreSQL PID files, zero new TLS PostgreSQL processes and zero new API processes. After the final focused harness completed, `.local/screens21-phase2/cleanup-owned.ps1` verified exact absolute paths, stopped state and absent postgres processes before removing only the four task-created data directories. All four report `dataDirectoryRemaining=false`, `postgresPidFileRemaining=false`, and `passwordFileRemaining=false`. The independent temporary sleep guard exited; no saved Windows power configuration was changed. The preexisting development API process remained running. Logs/TRX/SQL-review evidence remain in ignored .local. Final cleanup report: `.local/screens21-phase2/cleanup-final.json`.

Protected Sprint 5.1 resources, populated first-ten development database/media/keys, frontend source, Neon, Render, Vercel, live payment configuration, production roles/grants and real OTP delivery were not modified or used for writes. No commit, push, merge or deployment occurred.

## Remaining gates and decisions

1. Obtain a clean full 518-case PostgreSQL invocation after the test-only setup cleanup change, in a sufficiently provisioned isolated environment. If registration cancellations recur, diagnose them before changing the readiness verdict. Current evidence does not prove a cause or justify increasing timeouts/weakening assertions.
2. Authorized hosted PhonePe UAT initiation/return/webhook verification remains an external acceptance dependency; credentials and approved hosted routing were unavailable. Local simulator tests passed but are not hosted-provider verification.
3. Paid instant cancellation/deadlines/reason choices require founder policy. This phase intentionally supports existing unpaid cancellation and authoritative refund reads only. Synchronized wishlist, support association/replies, new account deletion/password flows and external notification delivery remain separately approved enhancements.

The required correction for the Phase 3 validation blocker is a clean final full-suite result, not another isolated pass or a production policy change. See the deployment requirements for the later separately authorized migration/configuration sequence.

## Dependency and security checks

`dotnet list GroupBuy.sln package --vulnerable --include-transitive` completed successfully: all six projects report no vulnerable packages against current NuGet sources. Changed-file scan examined24 files with zero private-key, live-key or production-connection pattern findings; no values were printed. Manual review distinguishes existing synthetic test credentials/environment references and illustrative API placeholders from deployed secrets. Task data/logs/generated credentials are under ignored .local; bin/obj and private key formats remain ignored; no generated local/build/log/key artifacts are tracked. A final scan follows documentation completion.

## Executed command contract

SDK: repository-local .NET SDK 10.0.403, runtime 10.0.14; EF tool 10.0.14; native PostgreSQL 17. The following commands are run from the backend root using `.local/dotnet10/dotnet.exe`, with DOTNET_ROOT/DOTNET_CLI_HOME scoped to the task. The harness sets GROUPBUY_TEST_POSTGRES only to its newly initialized loopback cluster and GROUPBUY_TEST_PG_BIN to the existing native binaries; it never prints the generated connection/password. Do not substitute a populated development or production connection.

```powershell
dotnet restore GroupBuy.sln --disable-parallel -m:1
dotnet build GroupBuy.sln --configuration Release --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test tests/GroupBuy.UnitTests --configuration Release --no-build --no-restore -m:1 --settings scripts/customer-authentication.runsettings --blame-hang-timeout 5m --blame-hang-dump-type none --results-directory <task-run> --logger 'trx;LogFileName=04-unit.trx' --logger 'console;verbosity=normal'
dotnet test tests/GroupBuy.IntegrationTests --configuration Release --no-build --no-restore -m:1 --settings scripts/customer-authentication.runsettings --blame-hang-timeout 5m --blame-hang-dump-type none --results-directory <task-run> --logger 'trx;LogFileName=07-focused-integration.trx' --logger 'console;verbosity=normal' --filter 'FullyQualifiedName~Screens21To30|FullyQualifiedName~OpenApi_includes_storefront|FullyQualifiedName~PhonePe_instant_payment_reconciliation|FullyQualifiedName~PhonePe_instant_refund_reconciliation'
dotnet test tests/GroupBuy.IntegrationTests --configuration Release --no-build --no-restore -m:1 --settings scripts/customer-authentication.runsettings --blame-hang-timeout 5m --blame-hang-dump-type none --results-directory <task-run> --logger 'trx;LogFileName=08-integration.trx' --logger 'console;verbosity=normal'
dotnet ef migrations has-pending-model-changes --project src/GroupBuy.Infrastructure --configuration Release --no-build
dotnet ef migrations script 20261128121142_AddCatalogImages 20261130155328_AddInstantPickupPass --project src/GroupBuy.Infrastructure --configuration Release --no-build --output docs/screens21-30-instant-pickup.sql
dotnet list GroupBuy.sln package --vulnerable --include-transitive
git diff --check
```

The existing runsettings serialize test collections on this resource-constrained machine; no tracked parallelization setting, HTTP timeout, production policy or assertion was weakened. `<task-run>` above is the exact final-source evidence directory recorded earlier, not a command to execute literally. The complete task-local provisioning/cleanup adaptation is retained in ignored `.local/screens21-gate.ps1`; no helper was installed globally.

## Final safety verification and changed files

Final `git diff --check` and `git diff --cached --check` passed. The 25-file review found zero private-key/live-key/production-connection findings, zero new-file whitespace findings, and zero tracked generated local/build/log/key artifacts. Both frontend preservation checks passed. Backend HEAD remains975996f on feature/physical-market; no paths were staged. Evidence: `.local/screens21-phase2/final-safety-check.json`.

Final focused command used the same test options shown above, with this complete filter (37 passed):

```text
FullyQualifiedName~Screens21To30|FullyQualifiedName~OpenApi_includes_storefront|FullyQualifiedName~PhonePe_instant_payment_reconciliation|FullyQualifiedName~PhonePe_instant_refund_reconciliation|FullyQualifiedName~Module4_multiple_seller_offers_share_only_the_demand_and_reject_cross_seller_edits|FullyQualifiedName~Admin_summary_and_governance_reads_include_real_inactive_private_records_without_pickup_secrets
```

Exact changed inventory (25 files, all uncommitted):

- `docs/GROUDEAL_SCREENS_21_30_API_HANDOFF.md`
- `docs/GROUDEAL_SCREENS_21_30_BACKEND_IMPLEMENTATION.md`
- `docs/GROUDEAL_SCREENS_21_30_BACKEND_VALIDATION.md`
- `docs/GROUDEAL_SCREENS_21_30_DEPLOYMENT_REQUIREMENTS.md`
- `docs/screens21-30-instant-pickup.sql`
- `src/GroupBuy.API/InstantOrderEndpoints.cs`
- `src/GroupBuy.API/OperationsEndpoints.cs`
- `src/GroupBuy.Application/InstantOrderContracts.cs`
- `src/GroupBuy.Application/OperationsContracts.cs`
- `src/GroupBuy.Domain/InstantOrders.cs`
- `src/GroupBuy.Domain/Operations.cs`
- `src/GroupBuy.Infrastructure/Database.InstantOrders.cs`
- `src/GroupBuy.Infrastructure/Marketplace.InstantFulfillment.cs`
- `src/GroupBuy.Infrastructure/Marketplace.InstantOrders.cs`
- `src/GroupBuy.Infrastructure/Marketplace.Operations.cs`
- `src/GroupBuy.Infrastructure/Marketplace.PhaseOne.Fulfillment.cs`
- `src/GroupBuy.Infrastructure/Marketplace.PhonePe.InstantPayments.cs`
- `src/GroupBuy.Infrastructure/Marketplace.PhonePe.Refunds.cs`
- `src/GroupBuy.Infrastructure/Migrations/20261130155328_AddInstantPickupPass.Designer.cs`
- `src/GroupBuy.Infrastructure/Migrations/20261130155328_AddInstantPickupPass.cs`
- `src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs`
- `tests/GroupBuy.IntegrationTests/BackendTests.cs`
- `tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs`
- `tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs`
- `tests/GroupBuy.IntegrationTests/Screens21To30Tests.cs`
