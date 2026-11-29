# Backend CI failure resolution

Branch: `feature/physical-market`; investigated baseline: `427dd80`.

## Reported GitHub failure

The supplied GitHub Actions result was 260 unit tests passed, 467 integration tests passed and 30 integration tests failed. The failures comprised seven group refunds, eight instant payments, nine instant refunds, five group payments and one authentication/categories test. Restore and Release build passed; model consistency and vulnerability steps had not run.

## Reproduction and root causes

### Reconciliation fixture isolation

All four reconciliation theories are partial members of `BackendTests`, whose `IClassFixture<DatabaseFixture>` shares one database across its methods and theory rows. Merchant references contain new order/refund GUIDs and inbox deduplication uses event type plus merchant reference; identifiers are not accidentally reused.

`PhonePeWebhookLeaseService.AcquireAsync` intentionally chooses the oldest eligible inbox event across the database. The recovery and refund-worker tests legitimately enqueue events without reconciling them. A later reconciliation theory assumed the next global lease belonged to its own new event. It could therefore receive an earlier scenario's inbox GUID, or a refund event when constructing a payment verification. `ValidateInboxReference` correctly rejected that event-type mismatch.

The standalone instant-payment success case passed. Running the 31 reconciliation cases together without recovery/refund workers also passed all 31; the independent OpenAPI test failed. Including the existing recovery/refund workers ran 42 cases and reproduced exactly the 29 reported financial failures: seven group refunds, eight instant payments, nine instant refunds and five group payments (13 passed). Group payments reproduced the event-type mismatch as well as the GUID failures in the other groups. The independent authentication/OpenAPI run reproduced the 30th failure. These failures are execution-order/state dependent, rather than evidence that expected GUID assertions should change.

The reconciliation theory files and shared-fixture design are unchanged between `18ee231` and `427dd80`. The isolation defect therefore predates the first-10-screen changes. This conclusion uses source comparison and current-baseline reproductions; the complete older commit was not checked out or executed.

Correction: each reconciliation scenario gets a new migrated database on the existing positively isolated disposable server. An asynchronously disposed fixture drops only that database and clears only its connection pool. The shared server/container is still owned by its parent fixture. No queue rows are deleted to force lease order, no expected GUID is replaced, and no global test parallelization setting changes. The group-payment theory additionally checks its acquired inbox identity immediately.

Two new regression rows leave an older event pending in one database, enqueue the same merchant/event identity in another, and verify independent leases and within-database deduplication in both database orders.

### OpenAPI failure

The reported line 295 calls `GET /openapi/v1.json`, after successful authentication, authorization and category assertions. An isolated run reproduces HTTP 500 with a `System.Text.Json.JsonException`; it is not a category query, migration or runtime-grant failure.

The added OpenAPI regression captured the bounded diagnostic: the JSON value could not be converted to `System.Guid`. The new `DealCard` and `GroupDealDetail` positional constructors had optional non-nullable `Guid` identity parameters with `default` values. Schema export attempted to convert that default metadata to a Guid. Removing those four optional defaults fixes the invalid schema input. Every application constructor call already supplies seller and variant IDs; their non-nullable types, property names and actual response values remain unchanged. No category query, schema migration, grants, endpoint path or payment behavior is changed. This schema defect was introduced by the first-10-screen contract additions in `427dd80`.

After this correction, the original authentication/categories test passes. The additional HTTP regression exposed a second specification defect: expanding `DiscoveryFilter` on the storefront route described `sellerId` twice as a path parameter. The endpoint now binds its supported query filters explicitly and supplies the route seller ID directly. The service continues to enforce that same seller ID. URLs, filtering behavior and response DTOs are preserved. The regression checks actual OpenAPI generation, catalog media routes and storefront parameter uniqueness. Final verification results follow below.

## Safety and scope

All test database operations use a newly initialized PostgreSQL 17 cluster in ignored `.local/ci-failure-review/data`, numeric loopback port 65074, bootstrap role `ci_failure_fixture`, and cluster marker `groudeal_ci_failure_review`. Actual database, role, port and cluster identity were queried before subsequent checks. Each test database has a generated `groupbuy_test_` name. Existing synthetic providers are used; no real provider credentials or financial operations are required.

Production database writes: zero. Production migrations: zero. Production permission changes: zero. Live payment operations: zero. Live refund operations: zero. Frontend source changes: zero. Deployments: zero. No commit, push or merge is performed. Protected Sprint 5.1 resources and the persistent populated first10 development database are not used for tests or modified.

## Additional parallel host-environment race found by the full suite

The first complete Release attempt passed all 260 unit tests, then exposed an intermittent discovery-host startup failure outside the original 30 failures. The exception was the existing fail-closed data-protection startup error, with bounded diagnostics identifying a cryptographic failure.

`DataProtectionPersistenceTests` and `ProductionSecurityTests` mutated process-wide database/certificate environment variables across entire asynchronous test bodies, outside the existing `ApiFactory` startup lock. Another class could start a host while those temporary values were present. The discovery request itself had not executed; its normal development host had captured another test's configuration. This is another test-fixture isolation defect, not a reason to weaken encryption, production startup validation or discovery assertions.

Both tests now pass their complete environment override dictionaries to one guarded per-host startup helper, which restores every value in `finally`, including when startup throws. The factory's `CreateHost` override covers client-options overloads and derived `WithWebHostBuilder` factories with the same existing startup lock. HTTP requests and test classes remain parallel; no global parallelization setting changes. A new regression checks environment restoration after failed startup. All certificate rejection, TLS, outage, encryption, redirect and readiness assertions remain.

The intermediate full run was canceled to apply this correction; it is not claimed as a completed or passing suite. Its log was retained as `before-environment-fix-final-full.log`. Cleanup inspection after cancellation found no test host or disposable TLS helper; only the owned CI PostgreSQL cluster remained. Its actual role, port, cluster marker and data directory were revalidated before resuming verification.

## Changed files

| File | Correction |
|---|---|
| `tests/GroupBuy.IntegrationTests/BackendTests.cs` | Reuse verified disposable server for fresh scenario databases; asynchronous ownership, scoped pool cleanup and guarded per-host environment capture |
| `tests/GroupBuy.IntegrationTests/PhonePeGroupPaymentTests.cs` | Isolated database and immediate lease/inbox identity assertion |
| `tests/GroupBuy.IntegrationTests/PhonePeGroupRefundTests.cs` | Isolated scenario database |
| `tests/GroupBuy.IntegrationTests/PhonePeInstantPaymentTests.cs` | Isolated scenario database |
| `tests/GroupBuy.IntegrationTests/PhonePeInstantRefundTests.cs` | Isolated scenario database |
| `tests/GroupBuy.IntegrationTests/CiRegressionTests.cs` | Two database-order isolation cases, failed-startup environment restoration, and actual HTTP OpenAPI/media/storefront schema regression with bounded diagnostics |
| `tests/GroupBuy.IntegrationTests/DataProtectionPersistenceTests.cs` | Scope temporary production database/certificate configuration to each host startup |
| `tests/GroupBuy.IntegrationTests/ProductionSecurityTests.cs` | Use the same guarded environment scope, including the no-redirect client-options path |
| `src/GroupBuy.Application/DiscoveryContracts.cs` | Required non-nullable seller/variant constructor parameters, without invalid optional Guid defaults |
| `src/GroupBuy.Application/GroupDealContracts.cs` | Same schema-export correction for deal details |
| `src/GroupBuy.API/SellerCommerceEndpoints.cs` | Explicit query bindings prevent duplicate seller path parameter; same seller authority and response behavior |
| This document | Reproduction, root causes, corrections, verification and safety report |

No production PhonePe transaction, inbox, lease, verification, amount/reference validation, payment/refund application, inventory, migration, worker, test parallelization or CI workflow implementation is changed. No failing test or assertion is removed, skipped or disabled.

## Verification evidence

All logs, TRX files, native PostgreSQL files and generated credentials are ignored under `.local/ci-failure-review`. Credential values are not included here.

| Baseline / intermediate check | Actual result |
|---|---|
| Standalone instant-payment success | 1 passed |
| Reconciliation-only theories plus authentication/OpenAPI | 31 passed, original OpenAPI failed |
| Reconciliation theories plus recovery/refund workers | 13 passed, exactly 29 reported financial failures reproduced |
| Original authentication test alone | Original HTTP 500 reproduced |
| New OpenAPI diagnostic before schema correction | Guid conversion exception captured with bounded redacted diagnostics |
| Guid-default correction, before duplicate-parameter correction | Original authentication test passed; new duplicate-parameter regression failed |
| Isolation + Guid-default intermediate focused run | All 30 original failures resolved; 45 passed, only new duplicate-parameter regression failed |

These intermediate failing results are retained as reproduction evidence and are not represented as successful final verification.


## Final verification results

| Required check | Result |
|---|---|
| Audited solution restore | Passed |
| Release solution build | Passed, zero warnings/errors |
| Expanded focused regression suite | 56 passed, zero failed/skipped |
| Reversed reconciliation-family invocations | 9 instant refunds + 8 instant payments + 7 group refunds + 7 group payments = 31 passed, zero failed/skipped |
| First10 API/media plus native Kestrel startup selection | 17 passed, zero failed/skipped |
| Complete Release solution run | Unit 260 passed; integration 498 passed / 3 failed; all 761 tests executed, zero skipped/aborted |
| Three full-run setup failures rerun in fresh fixtures | 3 passed, zero failed/skipped; does not replace the failed full-run result |
| Tool restore after the full run | Passed |
| Exact workflow EF pending-model command after the full run | Passed; no pending model changes |
| Exact workflow transitive vulnerability scan after the full run | No vulnerable packages reported for all six projects |
| `git diff --check` | Passed |
| Changed-file secret/production-connection scan | Passed; generated credentials/logs/data remain ignored |

The full local run remains **not green**. The isolated retries support setup/environment instability, but do not establish a clean full-suite result. No test, deadline, financial validation or assertion was removed or relaxed.

## Completed full Release attempt: not green

The uncapped, awake complete solution run executed all **761** tests: **260/260 unit tests passed**, and **498/501 integration tests passed with 3 failures**. There were **zero skipped, not-executed or aborted tests**. The integration run lasted approximately 76.7 minutes on the constrained native Windows host. This result is not a successful full-suite verification.

The three failures were HTTP request cancellations during fixture setup:

| Full-run failure | Actual failing stage |
|---|---|
| `PhonePe_group_payment_reconciliation("duplicate")` | `Setup → Login → CompleteMfa`, before reconciliation |
| `PhonePe_group_payment_reconciliation("wrong_reference")` | `Setup → Register`, before reconciliation |
| `Seller_lock_refreshes_approval_loaded_before_concurrent_profile_change` | `Setup → Register`, before its seller-lock assertion |

These are different from the original GUID/event-type failures. Severe memory pressure was observed (about 0.5 GiB free physical memory and a test host with approximately 3.3 GiB private memory but 326 MiB resident). Host resource pressure is a strong explanation for the setup delays, but the complete-run instability has not been eliminated and must not be declared fixed solely because targeted tests pass. Authentication, financial and lease deadlines remain unchanged.

Authoritative counters and failure names are retained in `.local/ci-failure-review/final-full-summary.json` and the two TRX files under `full-final-awake-no-cap`. Progress-line counts can lag the final TRX totals because console output is batched/interleaved; the report uses the TRX counters.

The full-suite verification gate remains blocked until an adequately resourced execution completes with **260 unit and 501 integration passes, zero failures and zero unexpected skips**. No unconditional GO is justified by this attempt.

### Local resource limitation and retry

On the 8 GiB Windows machine, the unbounded full-run test host reached approximately 2.4 GiB private memory while system free physical memory fell below 400 MiB. Heavy paging coincided with progress-tool resets and two setup infrastructure failures: an HTTP setup request cancellation and a PostgreSQL connection timeout. Their stacks were in fixture/setup operations, not GUID assertions or financial reconciliation. The run was canceled and is not claimed green; `resource-constrained-full.log` retains the evidence.

The fresh full-run retry uses process-local `DOTNET_GCHeapHardLimit=0x40000000` (1 GiB managed GC heap budget) and `DOTNET_GCConserveMemory=6`. These are documented [Microsoft runtime GC settings](https://learn.microsoft.com/en-us/dotnet/core/runtime-config/garbage-collector). They are set only in the ignored local verification runner, not source, machine/user environment, production configuration or GitHub Actions. No application timeout, lease duration, financial validation, assertion or test parallelization setting is changed. All tests remain included. The already successful 56-case focused result is retained; no source changed after it passed.

The retry runs in an owned hidden background PowerShell process so a progress-tool runtime reset does not require restarting the verification. Its PID, output, errors, TRX and generated credentials remain ignored under the dedicated CI review directory.

Windows power-event inspection subsequently confirmed repeated Kernel-Power 506/507 Modern Standby transitions, including **Idle Timeout** entries spanning the apparent test stalls. Thus the long clock gaps were not solely a memory-pressure symptom. The memory-budget attempt also missed the unchanged native Kestrel 30-second readiness deadline during these suspensions; it is retained as failed evidence, not claimed green.

The existing native verification harness uses a temporary `SetThreadExecutionState` request. The local retry reuses that pattern, including system/display requirements because the system-only request still allowed display-idle Modern Standby on this machine. The request is held only during verification and explicitly released afterward; saved power plans are unchanged. No test clock, timeout, lease duration, assertion, parallelization setting or production behavior is changed. The final complete run must still pass before GO can be reported.

With the awake guard, the native Kestrel deadline passed both in the 17-case first10/startup selection and inside the full run. However, the local experimental 1 GiB GC heap cap proved too low for the full suite's live workload: later hosts failed with `OutOfMemoryException`. That attempt was stopped and retained as `heap-cap-full.log`; those failures are not represented as application fixes or a successful suite. The next complete run removes the heap hard limit, retains memory conservation and the temporary awake guard, and requires sufficient available host RAM. No tracked runtime or CI configuration is modified.

## Final cleanup and remaining blocker

Generated `groupbuy_test_<uuid>` databases were removed only after revalidating the dedicated CI server's actual role, numeric loopback host, port, cluster marker and exact data directory. Zero generated test databases remain. The owned CI PostgreSQL server is stopped; no test host or disposable TLS helper remains. The temporary system/display execution request was released and its helper exited; saved power settings remain unchanged. Ignored logs/TRX and cluster files are retained for review. The preexisting populated first10 API process remains running; its database, credentials, media and configuration were not used for these tests or changed.

The remaining blocker is a **clean complete Release verification run**: the three listed setup HTTP cancellations must be absent in one full 761-test execution on an adequately resourced, continuously awake host. Approximately 0.5 GiB free RAM was observed during failures. Environmental pressure is a strong explanation, not proof that complete-run stability is resolved. Retain default assertions, deadlines and parallelization, and use disposable PostgreSQL only.

The tracked changes comprise twelve files listed above. No GitHub Actions failure-ignore change, tracked runtime memory cap, global parallelization disable, migration change or production financial implementation change is included. No commit, push, merge or deployment was performed.

**NO-GO FOR BACKEND CI RE-PUSH** until the complete suite is green.
