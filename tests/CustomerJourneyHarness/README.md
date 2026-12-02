# Isolated customer browser acceptance harness

This directory is intentionally outside the integration-test project. The harness is
compiled only into a disposable source copy by `scripts/verify-customer-journeys.ps1`.
It must never be added to the API or run against a populated database.

The bridge serves the built frontend and proxies the actual test host. Capability
protected helper operations exist only in that bridge. Customers create and pay for
orders in Chromium; helpers perform seller work and isolated provider reconciliation.
No helper bypasses campaign finalization, refund settlement or stock rules.

TestServer has no socket peer, so its documented handler callback assigns separate
loopback transport addresses to synthetic helper clients and browser devices.
Device selection is capability-bound inside the bridge; no such header handling
exists in the shipping API. The normal 10-per-minute IP authentication quota is
asserted and remains enabled, along with all per-user and pickup/checkout quotas.
This prevents unrelated synthetic devices from sharing the default unspecified-IP
partition without increasing limits or adding retries.
