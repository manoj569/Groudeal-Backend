# Groudeal — persistent isolated first-10-screens environment

Verified 2026-11-29. **GO FOR REAL FRONTEND VERIFICATION**: the normal isolated API is running at `http://127.0.0.1:5028`, and populated real HTTP responses have been checked for every first-10-screen API. This is neither founder visual approval nor production readiness.

## Infrastructure audit and reuse

The existing .NET 10 / EF Core 10.0.14 solution, PostgreSQL 17.6 binaries in `.local/audit-postgres/pgsql/bin`, migration chain, database-backed SandboxPaymentGateway, marketplace services, discovery contracts, DevelopmentImageStore and automated test patterns were reused. Existing short-lived test clusters are not appropriate persistent frontend environments: their databases are generated and their servers are stopped during test cleanup. No existing test fixture behavior was changed.

The legacy DemoSeed was inspected but is not used: it creates legacy non-tier campaigns and direct reservations rather than the required paid tier states. The new seed reuses existing seller approval, product creation, instant pricing, inventory declaration, campaign creation/tier/submission/approval, Join/SandboxPay/Finalize, demand creation and media lifecycle services. It does not duplicate a checkout, inventory or payment engine. Existing categories and migrations are unchanged.

Docker configuration was inspected; no Docker container, volume or network was created, stopped or modified. The available native binaries avoid a dependency on Docker and avoid all protected Sprint 5.1 infrastructure.

## Database isolation evidence

| Property | Verified value |
|---|---|
| PostgreSQL address | `127.0.0.1:63830` (assigned once and persisted in ignored settings) |
| Database | `groudeal_first10_dev` |
| Bootstrap/migration/seed role | `gd_first10_bootstrap`, confined to the new local cluster |
| API runtime role | `gd_first10_runtime` |
| Data directory | Backend `.local/first10-dev/pgdata` |
| Cluster marker | Generated unique `groudeal_first10_<uuid>` cluster_name and matching database comment |
| Authentication | Fresh generated development SCRAM credentials; not production credentials |
| Binding | PostgreSQL and API bind only to loopback |
| Runtime authority | No superuser, createdb, createrole, replication or bypass-RLS; no schema/database CREATE; no migration-history writes |

Before migration or seed, code verifies the configured numeric loopback host, excluded ports, exact database/role names, actual current/session role, database, server address/port, cluster marker and actual PostgreSQL data directory. An existing same-named database without the correct ownership comment is refused. Runtime startup repeats actual identity checks and rejects elevated/schema/migration privileges. These checks do not rely solely on ASPNETCORE_ENVIRONMENT.

The launcher gives child API processes an isolated profile/AppData, clears inherited process variables, excludes user-secrets/ambient configuration, then loads only its owned settings. PhonePe is disabled; Razorpay configuration is forbidden. Only the local database-backed Sandbox gateway is accepted. Settings and generated keys live under ignored `.local/first10-dev`; the directory is restricted to the current Windows user. Passwords, signing keys and tokens are never placed in tracked documentation or command-line arguments.

The original restricted Neon verifier and all its safeguards remain unchanged. It is not started by this launcher. No Neon connection, production migrator, production data or production role/grant operation was used.

## Start and status

Run from an ordinary local PowerShell session with process inspection and child-process permissions:

```powershell
Set-Location 'D:\Manoj\Group-Buy\Group-Buying Backend'
.\scripts\first10-development.ps1 -Action Start
.\scripts\first10-development.ps1 -Action Status
```

Start checks the owned process or available port, starts/checks the dedicated cluster, verifies its identity, builds/restores the existing solution, applies pending migrations only to this owned database, seeds missing records idempotently, prepares local media, starts the normal API and checks populated discovery. To reuse an already built current binary, add `-SkipBuild`. Starting an already running owned host checks its health and returns without another process or seed. If 5028 is occupied by an unrelated process, its PID is reported and startup refuses; the process is never terminated automatically.

First-time media preparation reads approved frontend sample assets and uses installed Node/Playwright plus Edge/Chrome codecs offline. Converted PNGs are cached; subsequent startups can reuse them without reconversion. No external assets are downloaded and no frontend files are modified. Required local PostgreSQL/.NET executables must already exist at the documented paths; startup fails rather than falling back to production if they are unavailable.

```powershell
Invoke-RestMethod 'http://127.0.0.1:5028/health/live'
Invoke-RestMethod 'http://127.0.0.1:5028/health/development'
.\scripts\verify-first10-development.ps1
```

`/health/development` is the relevant readiness check: it revalidates actual runtime identity, pending migrations and disabled execution flags. Existing `/health/ready` intentionally stays 503 because background workers are disabled; production readiness logic was not weakened.

## Shutdown, persistence and reset

```powershell
.\scripts\first10-development.ps1 -Action Stop
```

Stop verifies the recorded API command and PostgreSQL process/data path before stopping only owned services. Data, credentials, keys and media remain. Restart with Start. Stop/start and reseed were exercised: public identifiers and dataset counts remained unchanged. A stale PID file is recovered only after validating its owned data-directory path, absence of a matching PostgreSQL process and absence of a listener on the expected port. Unverified occupied ports or unrelated processes cause refusal.

Normal startup never resets data. A reset requires an explicit confirmation string and archives the stopped owned directory rather than recursively deleting it:

```powershell
# DESTRUCTIVE TO THE ACTIVE DEVELOPMENT ENVIRONMENT: only run deliberately.
.\scripts\first10-development.ps1 -Action Reset -ConfirmReset 'RESET GROUDEAL FIRST10 DEV'
.\scripts\first10-development.ps1 -Action Start
```

Reset without the exact confirmation was tested and refused without stopping the API. A confirmed reset was not executed, so the populated verification environment remains intact. Archived credentials/data remain private development artifacts; their retention/deletion is a separate deliberate local operation.

### Refresh expired campaigns

```powershell
.\scripts\first10-development.ps1 -Action Start -RefreshCampaigns
```

This stops only the owned API if necessary. Expired active seed campaigns are finalized through the existing domain service, then a new inventory-backed campaign generation is created/approved and progressed through the local sandbox. It does not reopen terminal campaigns, rewrite payment/reservation counters, silently extend deadlines or reset inventory. Existing successful/failed fixture campaigns remain historical. Stock commitments are still authoritative; if accumulated development history eventually exhausts stock, use an intentional reset or reviewed local inventory adjustment, not an eligibility bypass.

## Migrations, schema and runtime permissions

All **23** existing migrations were applied, including `20261128121142_AddCatalogImages`. No migration was created or modified for this setup. There are zero pending migrations and no pending model changes. All **41** model tables exist; the **42nd** public table is EF migration history.

The image table has **2 check constraints**, **3 foreign keys** and **6 indexes including its primary-key index** (five secondary indexes). Runtime can read image metadata and perform the existing authentication/table operations required by this development host, while schema creation and migration-history writes are denied. Audit update/delete permissions are revoked. Runtime grants apply only inside this positively identified new cluster/database; production grants are untouched.

Evidence: `.local/first10-dev/database-validation.json`, `verification/migration-source-review.json` and `verification/runtime-permissions.json`. The complete source migration-operation inventory was reviewed; no external SQL connection feature is used.

## Synthetic dataset

| Dataset | Persisted count |
|---|---:|
| Approved active retail sellers | 5 |
| Additional excluded sellers | 2: pending retail and pending wholesale |
| Products / variants | 25 / 25 |
| Priced instant offers | 20, including 2 out-of-stock offers |
| Eligible open tier campaigns | 10: 6 primary area, 4 secondary area |
| Additional closed campaigns | 2: legitimately successful target-reached and expired/failed |
| Customer demands | 6, with real synthetic memberships |
| Active images | 42 |

Areas are **development fixtures only**, not approved production delivery coverage:

- `pune-central` / Pune Central / PIN **411001**: three approved retailers and 12 instant offers.
- `dev-test-west` / DEV Synthetic West / PIN **411099**: two approved retailers and 8 instant offers. This is a synthetic test PIN/identifier assignment.

Catalogue examples cover rice, wheat flour, dals, sugar, salt, oils, nuts/dried fruit, fruit, vegetables, milk and daily essentials, with INR pricing and 250 g, 1 kg, 5 kg, 10 kg, litre and pack variants. All names/descriptions identify development/synthetic content. No real customer or production marketplace data was copied.

Active category slugs: `grocery`, `wheat-flour`, `rice`, `dal-pulses`, `cooking-oil`, `sugar-salt`, `daily-essentials`. Existing category seeds are reused without duplicates.

Partial progress is backed by actual local Sandbox receipts, captured sandbox orders and reservations created by existing services. Full capacity is reached through that same flow and finalized normally. The expired fixture is finalized only after real expiry. An insufficient-stock campaign attempt is rejected through the existing stock guard; no inconsistent campaign is fabricated to force an unavailable state. Instant listings subtract the same campaign and instant commitments as authoritative offer checks.

Every seed lookup uses stable development account email, seller ownership, product slug/SKU, campaign identity and demand title/area. Seed operations serialize with a database advisory lock. Ordinary reruns preserve completed records and do not overwrite price, inventory or campaign history.

## Payment, mutation and account boundaries

The normal API is available for real discovery reads. All background expiry/payment/refund workers are absent in this mode. PhonePe is disabled, Razorpay credentials/configuration are forbidden, and instant checkout remains disabled. The sandbox's capture operations occur only during the guarded internal seed and are local database transactions, not external financial transactions.

HTTP mutations are blocked, except existing development login/logout. An authenticated instant-order attempt was tested and returned 503 before execution. This environment is for the first 10 browsing screens, not customer checkout acceptance or screens 11–65.

Optional existing email/password development login: `customer@first10.invalid` through `POST /api/v1/auth/login`. Its generated password is available only in the ignored, ACL-protected `.local/first10-dev/settings.json` under LocalDevelopment.AccountPassword. Do not copy it into source, documentation, shell history or screenshots. OTP delivery and Google authentication remain unconfigured/disabled. Guest browsing covers the first 10 screens; no real identity provider is required. The internal seed operator is not a founder/admin-login acceptance fixture.

## Development media

The existing DevelopmentImageStore is reused with a bounded optional `Media:DevelopmentRoot`. The isolated launcher sets this to backend `.local/first10-dev/media`; paths outside the content root's ignored `.local` are rejected. The original default path remains unchanged for other callers. Media:Enabled is true only in this owned development configuration; production availability remains false.

Nine approved frontend sample assets are read-only inputs, converted to noninterlaced 8-bit PNG without ancillary metadata, and passed through the existing full PNG validator. Product primary/gallery images, five seller logos/banners and seven category images are real stored metadata/files returned through `/api/v1/media/{id}`. Some unpriced products deliberately have no image to exercise neutral fallback. Missing media returns 404; malformed PNG rejection and storage-root containment are tested. HTTP image mutation is intentionally blocked by browsing-mode policy; seed media creation uses the existing ownership-checked service.

This is local development storage, not a production object store. Cached inputs and attribution/source paths are in `.local/first10-dev/assets/sources.json`; bytes and metadata survive ordinary restarts. No frontend assets were changed.

## Actual HTTP verification matrix

`scripts/verify-first10-development.ps1` made real requests against the running Kestrel API, not WebApplicationFactory or mocked responses. **105 assertions passed, zero failed** in the final run; the earlier 103-check suite also passed before and after restart. The final run adds direct UUID storefront exclusion checks for both ineligible sellers.

| Screen | Actual methods/routes exercised | Populated evidence |
|---|---|---|
| 01 Location | GET `/api/v1/discovery/service-area` | Both PINs supported; selection_required without a location; unsupported 999999; invalid PIN 400 |
| 02 Home | GET `/api/v1/discovery/home?postalCode=411001` | Real categories, three six-card deal previews and popular demands |
| 03 Group Deals | GET `/api/v1/discovery/deals/trending`, `/near-you`, `/new` under the same deals prefix | Six eligible primary-area campaigns; valid actual prices/tiers/capacity and sandbox-backed progress |
| 04 Detail | GET `/api/v1/group-buys/{id}/deal` | Tiers, quantity bounds, seller, gallery; successful and failed closed campaigns reject joining |
| 05 Buy Now | GET `/api/v1/discovery/instant-products`, GET `/api/v1/variants/{id}/instant-offer` | 12 primary/8 secondary offers; authoritative stock agreement; out-of-stock, price/sort/page filters |
| 06 Categories | GET `/api/v1/categories`, GET `/api/v1/categories/rice` | Seven active categories, six children, category images; inactive electronics 404 |
| 07 Category products | GET `/api/v1/categories/rice/discovery`, GET `/api/v1/categories/grocery/discovery` | Real rice offers/deals and discoverable child categories |
| 08 Search | GET `/api/v1/discovery/search`, GET `/api/v1/discovery/search/suggestions` | Real products/offers/deals/categories, bounded suggestions, empty search with explicit demand handoff |
| 09 Local Sellers | GET `/api/v1/sellers?postalCode=411001`, second-area and search variants | Three primary/two secondary approved retailers, no cross-area seller IDs, excluded seller searches empty |
| 10 Storefront | GET `/api/v1/storefronts/{sellerId}` | Five catalogue products, four offers, two deals, logo/banner; search, missing store and wrong-area 404 |
| Media | GET `/api/v1/media/{id}` | Actual product, logo, banner and category PNG bytes; missing media 404 |

Additional checks cover public DTO minimization, unsupported-location emptiness, invalid prices/pages, disabled checkout, customer login and blocked authenticated purchase execution. Node HTTP also verified `http://localhost:5028` returns populated offers, matching the existing Vite proxy target.

Evidence: `.local/first10-dev/verification/checks.json`, `summary.txt` and per-route JSON files. Responses contain development data only; login passwords/tokens are not saved to that evidence.

## Build, tests and safety probes

- Full solution build: passed, zero warnings/errors; target framework retained.
- Full unit suite: **260 passed, 0 failed, 0 skipped**. The first sandboxed VSTest handshake timed out before executing tests; the retry outside that restriction passed. The aborted result is retained and not claimed green.
- New focused tests reject remote/default/protected-port/wrong-role/wrong-database targets before connection and validate dedicated media-root containment.
- Actual incorrect cluster-marker preflight: rejected before migration preparation; original private settings restored in finally; running API preserved.
- Reset without the exact confirmation: rejected; no reset executed.
- Stop/start/reseed: identical seller/product/variant/campaign IDs and dataset counts. Media is retained.
- Prior 125-case PostgreSQL regression evidence is documented in the earlier backend report; it was not rerun or represented as a new execution for this environment task. Current acceptance uses the persistent database and actual HTTP suite.

## Frontend connection handoff — commands to run separately

No frontend command or source modification was performed by this task. In a separate PowerShell terminal:

```powershell
Set-Location 'D:\Manoj\Group-Buy\Group-Buying Frontend'
$env:VITE_GROUPDEAL_DEMO='false'
$env:VITE_API_BASE_URL='/api/v1'
$env:API_PROXY_TARGET='http://localhost:5028'
npm run dev -- --host 127.0.0.1 --port 5173 --strictPort
```

Frontend URL: `http://127.0.0.1:5173` (localhost is also an allowed origin). Select PIN 411001, then switch to 411099. Restart Vite after changing environment variables. Existing cached location selection must be revalidated against this two-area development environment. Bind to normal API records with demo mode false; never copy development area/PIN fixtures into production configuration or frontend source.

## Example live identifiers

The following identifiers are current local synthetic records, not production records. After a confirmed reset, read replacements from `.local/first10-dev/manifest.json` or real API responses.

- Seller: `41867ed9-126c-4f7b-b612-8569eb6f5518`.
- Campaign: `aa31ef46-563d-47ef-b530-2f691904f491`.
- Product: `bd13d866-ec04-40d6-8b66-d95e2dfe8f3d`.
- Variant: `da0d567d-33c9-414b-a8e9-5bcf3af4b482`.

Use GET `/api/v1/group-buys/aa31ef46-563d-47ef-b530-2f691904f491/deal` and GET `/api/v1/storefronts/41867ed9-126c-4f7b-b612-8569eb6f5518?postalCode=411001`. Actual media URLs are listed in the generated examples below.



Example stored media URLs (actual verified local records):

- Product: http://127.0.0.1:5028/api/v1/media/23d919e1-9d87-44ae-9a16-5b8f7b9e1585
- Seller logo: http://127.0.0.1:5028/api/v1/media/f89ff21d-c6d9-41d4-9147-ef2ec1faa21b
- Seller banner: http://127.0.0.1:5028/api/v1/media/b05c3b34-6751-450f-83b7-c7e93c2190d3
- Rice category: http://127.0.0.1:5028/api/v1/media/f28b7f73-9519-45b1-8eb9-78242ca066d0

## Changed files for this task

The working tree already had 38 uncommitted files from the prior integration work. They were preserved; no reset, checkout, stash, commit, push or deploy occurred.

| File | Reason |
|---|---|
| `src/GroupBuy.API/Program.cs` | Explicit guarded local command path, local-only browsing policy, disabled workers and development health route; normal and restricted-verifier behavior preserved |
| `src/GroupBuy.API/LocalDevelopment.cs` | Positive actual database/cluster checks, owned migration/runtime setup and schema evidence |
| `src/GroupBuy.Infrastructure/IsolatedDevelopmentSafety.cs` | Shared fail-closed configured/actual target and runtime permission validation |
| `src/GroupBuy.Infrastructure/First10DevelopmentSeed.cs` | Idempotent domain-service-based synthetic dataset, real local sandbox progress and media |
| `src/GroupBuy.Infrastructure/DevelopmentImageStore.cs` | Optional backend-local development media directory; original default and production refusal retained |
| `tests/GroupBuy.UnitTests/IsolatedDevelopmentSafetyTests.cs` | Rejection of unsafe target shapes before connecting |
| `tests/GroupBuy.UnitTests/First10ImageTests.cs` | Regression for media-directory containment |
| `scripts/first10-development.ps1` | Owned persistent cluster/API lifecycle, identity checks, private generated configuration, explicit reset and repeatable seed |
| `scripts/prepare-first10-development-media.ps1` | Cached offline conversion and backend-local temporary files |
| `scripts/prepare-first10-media.cjs` | Read-only conversion of existing approved sample assets into validator-compatible PNG |
| `scripts/verify-first10-development.ps1` | Real populated HTTP checks and non-secret evidence |
| This document | Reusable operating procedure, actual results, connection handoff and boundaries |

Generated settings, credentials, data, logs, keys, media, evidence and manifest are ignored local artifacts. No existing automated fixture or migration was changed. No tracked file was deleted.

## Remaining boundaries and production safety

There is no remaining backend-environment blocker for first-10-screen real frontend verification. Frontend startup, real-browser visual checks and founder approval are still to be performed separately. Checkout, OTP delivery, production object storage, production service-area approval and production launch remain out of scope. Existing commission calculations were not changed.

Production database writes **0**; production migrations **0**; production permission changes **0**; live financial operations **0**; frontend source modifications **0**; commits/pushes **0**; deployments **0**. Protected Sprint 5.1 resources and the restricted verifier were not altered. The owned populated backend and PostgreSQL are deliberately left running for frontend verification.
