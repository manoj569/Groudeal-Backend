# Backend Sprint 2 focused validation

Status: **PASSED for backend Sprint 2 frontend integration and combined acceptance**. Accepted latest-result coverage is **70 distinct PostgreSQL integration cases (35 Sprint 2 + 35 compatibility/recovery cases), all passed**, plus **15 domain/pricing unit cases**, all passed. No outstanding failed or skipped accepted cases. This is 85 distinct focused cases, not a complete regression run. The complete backend and combined frontend regressions remain deferred release gates, as instructed.

## Checks already completed

Restore passed with NuGet advisory metadata access. Release solution builds passed with zero warnings and errors. Fifteen CommercialRules domain/pricing unit cases passed. EF reports no pending model changes. NuGet transitive/top-level review covered all six projects and returned no known vulnerable packages. Changed-file secret/production-connection pattern scans and working/cached whitespace checks passed. No tracked .local, bin, obj, log or pgdata files were found.

## PostgreSQL evidence and corrections

| Attempt | Result | Finding/correction |
|---|---|---|
| Initial sandbox setup | No database started | Read-only CIM inventory required elevation; then temporary-directory setup was made restart-safe. |
| 1 | 15 unit passed, 2 integration failed | Empty automatic comparison; no readiness claimed. |
| 2 | 15 unit passed, 2 integration failed | Explicit InsufficientStock: reusable setup had committed all stock to Group Buy. Add a separate explicit free fixture balance; production inventory formula unchanged. |
| 3 | 15 unit + 2 integration passed | Atomic selection/replay, manual revision/withdrawal/privacy/ownership; migrations/model/cleanup passed. |
| 4 | 15 unit + 21 integration passed | Lifecycle, eligibility, stock race, late/cancelled/ineligible capture and secure pickup. |
| 5 | 15 unit + 25 integration passed | Added notification-failure rollback, retry, upgrade preservation and contract boundaries. |
| 6 | 15 unit passed; 50/51 integration passed | Existing pickup migration intentionally rejects Down. Preserve forward-only safeguard; replace fixture downgrade with copying synthetic seed into a fresh old-schema database, then forward upgrade. Original assertions retained. |
| 7 | 15 unit + 23 targeted integration passed | Corrected pickup upgrade, cross-seller race/ownership, withdrawal race, manual fallback, commercial definition deactivation, twelve checkout recovery/URL/expiry scenarios. |
| 8 | 15 unit + 8 integration passed | All-three acquisition stock race and cancellation/capture race, with commercial capture/pickup cases; EF, scans, whitespace and cleanup passed. |

All failed attempts and later corrections remain under ignored `.local/backend-sprint2-*` evidence. All completed runs report no owned PostgreSQL/API/TLS process remaining. Nine owned stopped PostgreSQL data directories were removed after absolute-path/PID verification. No generated password files or owned PostgreSQL processes remain; TRX, logs, baseline manifests and generated SQL are retained.

Review additionally corrected JSONB digest/spec comparisons to canonical JSON, normalized seller offset-bearing times before PostgreSQL writes/overlap queries, retained original applied manual quote revisions on replay, and kept unknown gateway charges nullable. Explicit +05:30 availability/pricing inputs are exercised by the final fixtures.

## Approved forty-case traceability

Test prefixes below refer to BackendTests unless DiscoveryTests is specified. The final accepted counts are derived from TRX test names, with corrected reruns replacing the earlier failing result; repeated executions are not counted as extra distinct cases.

| Plan case | Focused verification |
|---|---|
| 1 no nearby seller | Sprint2_matching_reports_real_unavailable_reason / outside_radius |
| 2 insufficient stock | Matching/changed_eligibility stock; locked selection rejects, no partial binding |
| 3 no matching slab | Matching no_slab; missing_slab_supports_explicit_manual_fallback |
| 4 seller closed | Matching closed/stale; explicit availability, no assumed hours |
| 5 deactivation | changed_eligibility activation; verified_payment deactivated/definition |
| 6 edits invalidate | changed_eligibility edit; current revision before selection |
| 7 radius expansion | Revision/edit radius and actual-distance matching; earlier revision cannot select |
| 8 duplicate demand | contract_replays_drafts; mismatch 409 |
| 9 duplicate generation | automatic_quote_atomic_selection processes twice; job replay/current revision uniqueness |
| 10 manual revision | manual_revision_withdrawal_privacy_and_owner_guards |
| 11 quote expiry | changed_eligibility expired; no receipt/order/binding |
| 12 expiry during checkout | Bounded immutable hold; verified_payment expired; checkout invalid_expiry/expired |
| 13 withdrawal race | withdrawal_and_selection_have_one_authoritative_lock_winner |
| 14 two seller selections | two_seller_choices_convert_one_order; distinct keys and owned recovery |
| 15 duplicate selection | automatic_quote_atomic_selection replay/concurrent same intent |
| 16 price changes | contract_replays_drafts keeps earlier seller authorization firm |
| 17 stock changes | changed_eligibility stock and three-source stock races |
| 18 Group Buy allocation | all_three_acquisition_models; existing concurrent campaign submission |
| 19 Instant Buy hold | all_three_acquisition_models; direct_and_group_stock_compete_once |
| 20 hold expiry | verified_payment expired; no renewal, existing expiry/free-stock semantics |
| 21 failed payment | verified_payment failed; existing Instant/Group failure reconciliation |
| 22 late capture | verified_payment expired/cancelled; RefundPending, no pickup |
| 23 duplicate/out-of-order | verified_payment duplicate replay; existing Instant/Group reconciliation theories |
| 24 lost response | selection replay and PhonePe_checkout_initiation timeout/duplicate/concurrent |
| 25 transaction failure | notification_failure_rolls_back_entire_selection; same-key retry succeeds once |
| 26 unpaid cancellation | converted cancellation; existing cancellation exact release; capture race |
| 27 paid cancellation | verified successful payment rejects paid cancellation |
| 28 foreign customer | manual_revision ownership: demand/revision 404; role protection |
| 29 competitor quote | two_seller_choices competitor read 404; private opportunity projection |
| 30 competitor pricing | two_seller_choices: read/write 404 and native owner FK rejection |
| 31 unit/package | CommercialRules quantity/whole-count rules; exact definition/variant checks |
| 32 money boundaries | CommercialRules round-once/overflow/minimum; immutable INR round-trip; provider mismatch |
| 33 slab edge | Four boundary unit cases, gaps/overlap/open maximum, native overlap rejection |
| 34 impossible deadline | matching deadline; safe 360-second selection/330-second provider window |
| 35 notification failure | transactional fault injection and retry dedupe; no external sends |
| 36 unsupported delivery | matching delivery; unconfigured service area fails closed |
| 37 request/no response | generation_replay_expiry_and_manual_no_response; no false success for pending/incomplete/failed processing |
| 38 free community | DiscoveryTests free_text_demand_creation and concurrent canonical join |
| 39 existing Group | Seven verified Group payment reconciliation cases, inventory and service compatibility |
| 40 existing Instant | Eight verified Instant payment cases, checkout initiation, cancellation and old-schema pickup upgrade |

Additional coverage: abandoned commercial lease exhaustion/admin retry; source/revision immutability and forged source rejection; precise-point encryption/private budget; above-budget selection; explicit unconfigured area; service product rejected from physical conversion; old direct-order monetary/status/identity hash preservation. Browser navigation/logout acceptance belongs to frontend/combined acceptance. Legal retention erasure is deliberately not invented or activated.

## Final evidence

Latest accepted outcomes are deduplicated by TRX test name across attempts 6, 7 and 8. Attempt 6 retains its original 50-pass/1-fail result; the corrected upgrade passes in attempt 7 and is not hidden or deleted. Attempts 7/8 include the subsequently changed payment eligibility paths and final concurrency additions. The accepted manifest reports 70/70 passing, including 35 Sprint 2 cases. Earlier repeated passes are not added to this distinct count.

Generated `sprint2-up.sql` is 29,724 characters, creates ten tables and contains zero destructive Up statements or old money/status backfills. Fresh application, additive upgrade and native guards were exercised only against disposable PostgreSQL 17. EF model checks passed after the final source build.

Security review: generated PostgreSQL/JWT credentials were transient fixtures; explicit SYNTHETIC-TEST provider values and test account passwords are synthetic. Environment references/placeholders are not production credentials. Changed-file scan found no actual secret or production-connection pattern. The dependency advisory report contains all six projects and no known top-level/transitive vulnerable packages. No dependency versions were changed.

Preservation: all 407 entry files still exist; the five pre-existing tracked Sprint 1 changes remain byte-identical to entry. All 73 protected pre-existing backend documentation files remain byte-identical. The separately authorized Sprint 2 proposed contract update retains its original copy in ignored evidence. Sixteen master audit reports are present and hashed. Backend/readonly frontend branches and expected HEADs remain unchanged. No index staging, commit, push, merge, deployment or production operation occurred.

Build correction history also includes NuGet advisory access failure (resolved with authorized network restore), two xUnit analyzer findings in new test assertions, and a new-test local variable naming conflict. They were corrected without weakening assertions. All final builds completed with zero warnings/errors.

Acceptance follow-up: frontend correctly identified that stored seller pricing revisions had no historical GET. Added seller-owned paginated GET /api/v1/seller/commercial/pricing-rules/{id}/revisions. Dedicated DTO CommercialPricingRevisionView exposes id, ruleId, revisionNumber, isCurrent, slabs, effectiveFromUtc, effectiveUntilUtc, pricesIncludeApplicableTaxes, quoteTtlMinutes, createdAtUtc and serverTimeUtc. Newest revision first; PageResponse envelope. No mutation keys, authorization evidence or customer data exposed. History stays readable when its own rule is paused. No migration or price/selection behavior change. Correction focused validation PASSED: two PostgreSQL integration tests and fifteen unit cases, Release build, EF no-pending-model, security/whitespace and cleanup checks. Retain the earlier accepted evidence.



Attempt 9 acceptance correction: 15 unit + 2 PostgreSQL integration cases passed, including the new seller pricing-history case and existing firm-price/replay/native-slab contract case. Latest-result union across attempts 6–9 is 70/70 distinct integration cases (35 Sprint 2 + 35 compatibility/recovery), plus 15 unit cases. No full regression repeated. The earlier 42-route readiness checkpoint omitted historical seller pricing GET; that acceptance gap is now corrected and the executable inventory is 43 routes.

