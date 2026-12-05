# Backend Sprint 1 focused validation evidence

Date: 2 December 2026, Asia/Calcutta. Baseline `0be9194246cba2af923013515b3108023010c3f1`, branch `feature/physical-market`.

## Scope and evidence ownership

Run root: `D:/Manoj/Group-Buy/Group-Buying Backend/.local/backend-sprint1-32aa46ab16294a588b7cf1b0afef3c68`.

Fresh later attempts use sibling directories `.local/backend-sprint1-attempt2` through `.local/backend-sprint1-attempt6`. These folders retain logs/TRX, test host lifecycle and generated fixture configuration; they are ignored, not deliverable credentials. Earlier customer/audit validation directories are untouched. Every retry below follows an identified defect/correction; first failures remain recorded, never overwritten or called passing.

SDK: repository-local .NET 10.0.403; target .NET 10.0.14. Existing PG17 binaries reused, fresh owned cluster/data and random password each attempt, dynamically selected loopback port excluding 55432. Actual `postgres|sprint1_fixture|127.0.0.1|<owned-port>` identity checked before handing its connection to DatabaseFixture. Fixture creates new `groupbuy_test_<uuid>` databases, applies only existing migrations there, and drops them on disposal. No protected/existing server/database, Neon, production role/grant or service area is used.

Owned Nginx binary downloaded over HTTPS from the [official Windows stable download](https://nginx.org/download/nginx-1.30.8.zip); ZIP SHA-256 `CCD0C03FF665D4534E6595E455624EDEDC9EEB11A81A6A128920FCC928BE1151`. This hash records the retrieved artifact, not a separately verified vendor signature. It is a disposable local test tool, not a package/project dependency or deployment. Docker Linux daemon was unavailable; no Docker resource was started or changed.

Tests use the existing ApiFactory with inherited `UseKestrel(0)` before host startup. They execute the real Program pipeline/endpoint registrations, existing DI/auth/PNG/store with isolated DB/media, not an imitation upload server. Nginx first validates the SSL template with adapted local paths, owned loopback listener/test certificate and upstream. It retains that `tls-template.conf` evidence, then removes SSL from the **owned test listener only** for HTTP loopback body-limit integration. Template route/body limits/proxy/security/rate directives remain intact; production TLS source stays unchanged. No certificate-verification bypass or antivirus change is introduced. Hosted TLS/Render/production ingress/storage are not tested or changed.

## Commands and frozen focused cases

Restore: `dotnet restore GroupBuy.sln --disable-parallel -m:1`.

Build: `dotnet build GroupBuy.sln --configuration Release --no-restore -m:1 -p:UseSharedCompilation=false`.

Focused tests use Release/no-build/no-restore, `scripts/customer-authentication.runsettings` (one test thread), TRX, five-minute blame-hang limit without dumps, bounded setup deadlines and disabled ordinary background workers. Existing assertions/deadlines remain unchanged. The new transport fixture's TLS scope is syntax-only, explicitly distinguished from HTTP body integration and hosted TLS acceptance. A temporary owned thread sleep guard is released in finally; no saved Windows power setting changes.

Unit filter: `FullyQualifiedName~MvpCommercialPolicyTests|FullyQualifiedName~CampaignReadPredicateTests`, expected **18** discovered/passed: one zero-fee policy fact and all 17 campaign statuses.

Integration filter: `FullyQualifiedName~Sprint1_` plus the seven exact existing cases below, expected **11** discovered cases (four new cases including both transport theory rows, seven reuse cases):

1. `Inventory_versions_and_concurrent_campaign_submissions_prevent_double_allocation`
2. `Seller_dashboard_inventory_and_reservations_are_owner_scoped`
3. `First10_group_and_instant_commitments_match_authoritative_inventory`
4. `CustomerFinal_unpaid_instant_cancellation_releases_only_its_hold_once`
5. `First10_authenticated_image_API_validates_mime_size_content_ownership_and_admin_policy`
6. `Administrative_reads_reject_guests_customers_and_sellers_and_service_forgery`
7. `Admin_summary_and_governance_reads_include_real_inactive_private_records_without_pickup_secrets`

New commerce case checks all four fields under obsolete nonzero config, Retail/Wholesale and wholesale-disabled/storefront semantics, guest/customer/admin rejection and no campaign payment creation. Summary case reaches MinimumReached through actual sandbox paid checkout, verifies both counts/current paid state/read-only quantity/owner scope and additional accepted checkout. No real payment/refund/notification is sent.

Transport rows cover all four path shapes, exact valid 2 MiB PNG round-trip, Content-Length and chunked bodies, one-byte-over 413, wrong MIME/malformed PNG, missing ownership, guest/customer guards, DELETE, query handling and ordinary JSON/unmatched-path 64 KiB rejection. Existing image validation tests retain their original assertions.

## Execution history

| Invocation | Unit pass/fail/skip | Integration pass/fail/skip | Finding |
|---|---|---|---|
| Initial run root | 18 / 0 / 0 | 8 / 3 / 0 | New summary test omitted seller token refresh after role approval; direct unauthorized large body reset during early rejection; Nginx fixture certificate pin mismatch. Existing seven cases passed. |
| attempt2 | 18 / 0 / 0 | 9 / 2 / 0 | Summary setup corrected and passes. Expect-Continue exposed numeric Kestrel Host rejected by existing AllowedHosts; strict Nginx certificate mismatch persisted. No application assertion relaxed. |
| attempt3 | 18 / 0 / 0 | 10 / 1 / 0 | Real Kestrel row passes including exact boundary/chunked/ordinary JSON. Proxy diagnostic referenced a disposed certificate. A source edit overlapped the preceding build; a subsequent incremental build was up-to-date against its newer output timestamp. Clean `-t:Rebuild` used before further diagnostics; no change to application semantics. |
| attempt4 diagnostic | Not run | Not run | Clean rebuild passed, zero warnings/errors. An owned no-database TLS probe proved Avast Web/Mail Shield replaced the generated localhost certificate and key. Strict pin correctly rejected it. Probe failed and is retained; no complete suite or focused PostgreSQL run executed in this directory. |
| attempt5 | 18 / 0 / 0 | 10 / 1 / 0 | TLS template syntax valid. HTTP proxy reached Kestrel; oversized unauthenticated body was closed before authenticated endpoint budget, so Nginx returned 502 rather than the new test's assumed 401. Role assertions moved to a small valid PNG; all authenticated exact-2-MiB assertions retained. Global budget/security checks unchanged. |
| Final focused invocation: attempt6 | **18 / 0 / 0** | **11 / 0 / 0** | All 29 focused cases pass on frozen final source. Integration duration 1.7526 minutes; unit duration 1.7069 seconds. All original security/stock assertions retained; exact 2 MiB assertions retained for authenticated requests. |

The machine reported approximately 423 MiB free RAM during attempt2; execution stayed serial and existing deadlines were retained. Low resource conditions explain variable setup duration, not a pass claim or reason to weaken checks.

## Separate verification checks

| Check | Evidence/result |
|---|---|
| Restore | Passed; initial `01-restore.log` |
| Build | Passed, zero warnings/errors; latest final build log retained per attempt |
| Pending EF model changes | Passed: attempt6 `09-model.log`, “No changes have been made to the model since the last migration.” No migration generated. |
| Dependency vulnerabilities | `dotnet list GroupBuy.sln package --vulnerable --include-transitive --no-restore`: all six projects report no vulnerable packages from current sources; `dependency-review-network.log`. Initial sandbox DNS failure retained in `dependency-review.log`; network-enabled read succeeded. No package/version/project edit. |
| Secret/production signatures | Changed/untracked files scanned without printing values; zero private-key/token/credentialed URI/Neon-host signatures. Initial/final `security-scan.log`/`final-review.log`. Manual source review confirms random fixture credentials, environment references and public certificate fingerprints are not production secrets. No new fixed password/API key/private-key material in deliverables. |
| Whitespace | Working `git diff --check` and `git diff --cached --check` passed, including final report check. Untracked new source/tests/docs also checked for trailing whitespace, extra blank EOF and missing newline. |
| Git exclusions | `.local` credentials/data/evidence, nested `.local` media, bin/obj, TestResults and `.env` probes ignored; no tracked runtime-artifact candidates. Tests keep generated Nginx logs/private test keys under ignored owned fixture paths. |
| Audit preservation | All sixteen plan manifest SHA-256 values verified. 385 baseline files outside the five approved modifications unchanged, including the approved plan/eight backend audits/all migration and DTO/project files. Branch/HEAD/index unchanged; nineteen intended implementation deliverables separately identified from nine pre-existing untracked audit/plan documents. |
| Cleanup | Passed: `final-cleanup.log`. All six owned run roots have zero owned processes, PostgreSQL data/PID, Nginx PID, temporary request bodies, passwords/private test keys; no Sprint 1 media directory remains. Logs/TRX/configuration/hash evidence retained. No unrelated resource stopped/deleted. Sleep guard released in each PostgreSQL run. |

## Deliberately deferred validation

Complete backend unit/integration and complete frontend/combined regression suites are **not run**, as explicitly restricted for this sprint. The historical full backend invocation is still **357 passed / 1 failed / 163 incomplete of 521**; it has never been relabeled green. Current new cases change the eventual suite size; the later release gate must discover and pass the complete then-current suite. No Sprint 1 focused count substitutes for it.

No production migration/DDL/write, role/grant change, normal production worker, live PhonePe/Razorpay/refund/payout, real notification, hosting/Nginx reload/DNS, frontend change, commit/push/merge/deploy or Sprint 2 work occurred. No new business schema, provider approval, actual service area or settlement guarantee is inferred.

## Actual elapsed time and conclusion

Implementation session began **2026-12-02 10:50:49 UTC / 16:20:49 IST**. Final verification/cleanup completed at **2026-12-02 11:30:09 UTC / 17:00:09 IST**: **39 minutes 20 seconds actual wall elapsed** through that acceptance snapshot, including inspection, implementation, reports, builds, failed-attempt diagnostics, focused checks and cleanup. Closing report formatting follows that snapshot. This is actual session time, not the 79–121 estimated engineering hours and not a fixed delivery commitment.

All approved Sprint 1 design deliverables and three bounded runtime corrections are complete; focused acceptance and cleanup passed. No remaining bounded Sprint 1 implementation blocker. Frontend alignment/founder review are next, not approvals claimed by this report. External release dependencies remain in RELEASE_BLOCKERS independently of this verdict.

BACKEND SPRINT 1 COMPLETE — READY FOR FRONTEND ALIGNMENT AND FOUNDER REVIEW
