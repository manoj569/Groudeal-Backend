# Customer Backend MVP Phase 1 validation

5 December 2026 IST. Customer Backend MVP Phase 1 implementation and focused validation are complete. No production-readiness claim. All historical reports are preserved. Full combined regression is deferred under the latest founder decision.

## Entry audit

Read the founder Customer Backend MVP prompt, Seller backend handoff/validation and sibling frontend Seller implementation/final acceptance reports. Existing authentication/profile/address/consent, catalogue/media, group/instant financial engines, shared inventory, pickup, notifications and support were inspected. A Git-visible entry hash manifest and branch/HEAD/status evidence are under the ignored customer-mvp evidence directory referenced by .local/customer-mvp-current.txt. No reset, restore, stash, clean, stage, commit, push or deployment is performed.

## Restore

Passed with vulnerability auditing retained; dependencies were up to date. No dependency/project additions.

## Build

Production code compiled with zero warnings/errors. The first test build found xUnit2013 (collection-count assertion); changed to Assert.Single without weakening the assertion. Subsequent build passed with zero warnings/errors. Failed logs are preserved. Final build passed with zero warnings/errors after the public-brand contract completion; evidence: build-final.log in the task directory.

## Focused unit tests

Selected affected checkout, commercial quantity/money, phase-one state, campaign predicate, zero-fee and operational rules passed83/83 in each focused attempt, including the current frozen run. No complete unit or historical integration rerun is claimed.

## Focused PostgreSQL integration tests

New scenarios exercise actual APIs, real disposable PostgreSQL migrations, SQL geographic filtering, anonymous/owned boundaries, threshold permutations, customer-created groups, guest progress, online/offline stock contention, stale price/policy rejection, failure/expiry/refunds, notifications, history/pickup after expiry/mobile move, support ownership, password reset and migration preservation. Discovery smoke tests resolved SQL/binding defects before broader affected coverage. The final frozen Customer selection passed20/20 cases across16 methods and two disjoint batches, with20 distinct test IDs and no failures/skips/aborts. Evidence: .local/customer-mvp-5b223f29af3f41ffb2c373f9aead2c0f/focused4/07-focused-integration-coverage.json and batch TRX files. The affected regression selection passed107/107 cases across59 methods and six disjoint batches, with107 distinct test IDs and zero failures/skips/aborts (08-affected-integration-coverage.json). After this frozen pass, only the new Customer public-brand projection/DTO and discovery assertion were added; shared financial/fulfillment code was unchanged. The final contract run passed3/3 discovery/OpenAPI cases and83/83 focused units for that additive completion. It verifies the stored public brand in list/detail responses while arbitrary metadata remains absent, optional-GPS/radius SQL behavior and valid OpenAPI. Evidence: contract-final/07-focused-integration-coverage.json and TRX files.

## Migration/model checks

One additive migration:20261204165938_CustomerMvpFoundation. New preferences table; nullable source columns on existing campaigns/support only. No User/account financial rewrite. Down explicitly refuses destructive rollback. Upgrade/data-preservation and native negative tests passed in the20 Customer cases. EF reported no pending model changes after the107 affected cases. The final contract run also passed the EF pending-model check; no model changes remain. Migration generation was offline and all applied migration/upgrade checks used disposable PostgreSQL only.

## Security, preservation and cleanup

Tests use fresh owned PostgreSQL17 loopback clusters and generated credentials. Protected Sprint5.1 container/volume/database/network/port55432 and its roles are excluded; no production Neon, hosting, provider activation or grant changes. Final preservation proof confirms15 pre-existing files extended for Customer functionality,16 new Customer files, all83 prior documents byte-preserved, no missing baseline files, unchanged feature/physical-market branch and HEAD0be9194246cba2af923013515b3108023010c3f1, and an empty index. Earlier Seller checkout correction and deployment/nginx.conf were preserved. The final scan reviewed148 Git-visible changed/untracked files and found0 secret-pattern or production-connection findings; the Customer-only31-file scan also found0. Generated random sandbox/database credentials and existing synthetic test passwords are test fixtures, not production credentials; new Customer location data is encrypted per customer. No private key, JWT signing literal, live payment credential or production connection was introduced. git diff --check passed. .local, credentials/media under it, bin/obj and log paths are ignored. Both final harnesses report0 remaining owned PostgreSQL/TLS/API processes. After checking absolute containment, PostgreSQL17 identity, no PID/process and no reparse targets, all8 stopped task-owned data directories were removed; password files remaining0. Logs/TRX/coverage manifests and all previous evidence remain. See final-preservation.json, final-data-cleanup.json, focused4/11-scans.log, contract-final/11-scans.log and their14-cleanup.log files.

## Deferred regression and external dependencies

Complete combined backend/frontend regression is intentionally deferred until Customer and Admin implementation finishes. Prior Seller587 integration and checkout-correction runs are preserved historical evidence. Carry forward current Seller Frontend2 unit failures,9 worker startup errors, incomplete full Chromium acceptance and standalone screen-reader verification. These are not passed by backend tests. Browser/customer UI work is excluded. Delivery partner and new seller-managed delivery are Phase2, not Phase1 blockers. Live provider qualification, approved marketplace settlement, legal/tax/invoice/cancellation/refund policies, production configuration and final acceptance remain release gates.

## Final status

No remaining Customer Phase1 backend implementation blockers were found by this focused validation. Frontend integration can use the documented contracts in an approved isolated environment. External release dependencies and the deferred combined regression remain outstanding.

CUSTOMER BACKEND MVP PHASE 1 IMPLEMENTED — FOCUSED VALIDATION PASSED, FULL REGRESSION DEFERRED

## Acceptance coverage map

The final focused run passed; the following table maps its coverage. Method prefixes below are `CustomerMvp_`; the affected regression selection additionally covers Seller MVP, Modules 5/6/7, payment/refund reconciliation, pilot payment outcomes, OTP and storefront OpenAPI. This is a selected affected suite, not the complete historical suite.

| Founder scenarios | Current coverage |
|---|---|
| 1, 3, 5: anonymous products, active shops, search/pagination | public browsing API test; distance-before-pagination test |
| 2: authentication | real register/login across fixtures; recent verified reset and token revocation; affected OTP tests |
| 4, 32: expired seller purchase rejection and paid pickup continuity | paid pickup after activation expiry; permanent expired share/shop resolution; affected Seller lifecycle tests |
| 6, 7: public shop QR/deep links | permanent shop, product and group share links; no private receipt secret exposure |
| 8, 19–21: instant purchase, replay, quantities, stale prices | instant preview/accepted-price hold, unchanged order ID on replay, cancel/release, stale policy/price rejection |
| 9–13: 1+5, three-person, bulk, above threshold, closure | five real payment permutations: 1+5, 2+2+2, single 6, single 8, 4+5; closed group rejects further joins |
| 14–16: walk-in, mixed sales, guest progress | collected cash plus online commitments; tentative quantities excluded; affected Seller counter/group tests |
| 17, 18: inventory and concurrency | online hold versus offline sale race; exactly one success and no oversell; affected inventory regressions |
| 22–24, 27: expiry/release/failure/refunds | failed payment then successful below-threshold purchase; expiry processing replay creates one refund and one initiation notification |
| 25, 26: disabled checkout and synthetic reconciliation | affected Seller checkout503 and group/instant reconciliation tests; group permutation tests use existing verified sandbox engine |
| 28, 29: owned history and IDOR | instant and group history, cross-customer404, foreign support rejection and native database ownership guard |
| 30, 31: secure pickup and replay | explicit fulfillment choice, seller preparation, secure pass, one-time handover and repeated handover rejection; affected Module7 protections |
| 33: mobile location | original committed pickup survives seller move; saved customer locality cannot rewrite pickup |
| 34, 35: disabled delivery/commercial initiation | pickup-only quote503, legacy raw-join bypass rejected, advanced demand and disabled groups initiation rejected |
| 36: historical preservation | additive migration over prior Seller schema with unchanged financial digest; no destructive Down; entry file hashes and existing history regressions |

Additional coverage: encrypted preferences and optimistic versioning, command replay, customer-created seller-term provenance (including native23514 rejection), restricted runtime grants, support idempotency, refund notification targets and feature-disabled historical reads.

## Failed attempts and corrections

Evidence is retained under the customer-mvp task directory. The initial two discovery attempts exposed optional-query binding and a no-coordinate EF projection defect; both were corrected and the third discovery smoke passed2/2. The first focused attempt identified three fixture configuration/sequence errors and the missing customer-detail fulfillment-choice contract. Fixtures now enable the existing instant checkout flag, use the existing confirm-choice transition before seller preparation and configure the restricted host explicitly. No financial or fulfillment guard was relaxed. The second focused attempt passed9/10 in its first batch but the restricted host still lacked sandbox secret/service-area validation inputs; corrected with generated sandbox credentials and explicitly synthetic test-only values. Production service areas remain unconfigured. The third focused attempt passed17/20; three multi-customer theory cases hit the real authentication rate quota because setup and additional synthetic registrations shared one anonymous partition. The fixture now reuses its already authenticated customer and waits for the next real window for the three-person case. Production quotas are unchanged. The final frozen rerun is recorded separately; earlier failures are not counted as passes.
