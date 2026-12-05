# Backend Sprint 2 founder decision reconciliation

The explicit implementation authorization supersedes unapproved recommendations in historical planning documents. Approved product direction is implemented within the modular monolith; legal/provider policy is not inferred from engineering defaults.

| Decision | Executable resolution / remaining dependency |
|---|---|
| S2-D01 | Whole requested quantity, one seller-authorized slab. |
| S2-D02 | Inclusive minimum/exclusive maximum, nullable last maximum, no overlap; domain and native SQL validation. |
| S2-D03 | Missing slab reports NoAuthorizedPricingSlab; explicit manual request, no invented fallback price. |
| S2-D04 | Seller-authorized tax-inclusive gross amount. Unknown included tax split is null/IncludedUnspecified, never an invented rate. Statutory treatment and invoices remain external release dependencies. |
| S2-D05 | Default 30-minute quote; seller 10–60-minute input bounded by request, acceptance, preparation and authorization times. |
| S2-D06 | Existing direct order holds stock for at most 10 minutes and original quote/request cutoffs; 360 seconds minimum at selection. Existing provider preparation window remains unchanged. |
| S2-D07 | No renewal; recover same binding/hold after uncertain response. Explicit new demand after terminal expiry. |
| S2-D08 | Immutable seller quotation; price revision does not reprice earlier firm offer. Atomic accepted snapshot plus existing order at selection. |
| S2-D09 | Append-only manual revisions, current-version selection, preconversion withdrawal. Replays recover applied immutable quote revision. |
| S2-D10 | Explicit 15-minute manual response opportunity bounded by request; pending, deadline/no-response and infrastructure failure are separate outcomes. |
| S2-D11 | Full replacement requirements create a revision; open edit/refresh rematches; old quotes become unselectable. Converted requirements cannot be changed. |
| S2-D12 | Unconverted idempotent cancellation; converted unpaid cancellation uses the existing seller-locked direct-order guard plus receipt. |
| S2-D13 | One conversion per demand lifetime; explicit new request required after terminal unpaid order. This safe implementation limit is stricter than maximum one active order and prevents automatic competing holds. |
| S2-D14 | Existing verified capture and refund-review flow; invalid/expired/cancelled holds never regain stock. No new payment/refund rail. |
| S2-D15 | Existing paid cancellation restriction retained. Entitlements, no-show, deadlines and charge treatment need external policy confirmation. |
| S2-D16 | Dated seller location/variant acceptance/fulfillment windows, explicit preparation and attested dedicated residual commercial capacity. Seller must account for other workload when declaring capacity. |
| S2-D17 | Offset-bearing inputs normalized to UTC; explicit windows, 24-hour freshness. Frontend displays local time. No assumed recurring opening hours. |
| S2-D18 | Customer-selected actual point, reviewed actual seller coordinates/address digest, server Haversine distance for supported radii; no postal centroid or fabricated coverage. |
| S2-D19 | Minimal immutable product definition binds exact category/unit/package/spec to seller-owned variant pricing. Existing catalog remains authoritative. |
| S2-D20 | Full physical quantity; explicit offered specification for manual custom physical requests. Service products cannot become physical orders; existing service redemption remains separate. |
| S2-D21 | Free seller pickup executable; delivery preference gets explicit unavailable result. No automatic pickup substitution or production service-area configuration. |
| S2-D22 | Existing seller approval plus default-off commercial activation, admin MFA/evidence/version and verified coordinates. No invented completed KYC/provider approval. |
| S2-D23 | Private precise point/budget/instructions encrypted with customer-specific Data Protection purpose. Seller never receives them. Proposed retention duration is not activated without legal confirmation; no blind financial deletion. |
| S2-D24 | Actor/operation/key receipts with canonical route/payload hash, atomic business/receipt/audit/notification effects. Existing HTTP limits plus persisted 5 active/20 daily demands, 5 hourly manual/refresh requests per demand, 50 hourly quote mutations. Retention/key reuse policies remain external. |
| S2-D25 | Individual request/order/payment identity preserved; full shared commitment mechanics deferred to Sprint 4. Existing free community interest unchanged. |
| S2-D26 | 0% commission, zero platform fee, no invented gateway surcharge. paymentChargeMinor null/ProviderConfirmationRequired; locked total is gross item amount. PhonePe marketplace/fee/tax/settlement capabilities remain release dependencies; no payout engine. |
| S2-D27 | Existing internal notifications/audit/job ledger, optional quote preference flags, required financial/pickup records. No external messaging provider activated. |
| S2-D28 | Private advisory budget; owner-only aboveExpectedBudget warning. No forced cheapest seller, exclusion of above-budget offers, or budget disclosure to seller. |

Consolidations: one Domain commercial source, one DTO source, one model mapping, one endpoint mapper, Marketplace partials for behavior; ten tables with immutable JSON slabs rather than eleven tables. Existing inventory formula unchanged. New source uses existing direct payment/pickup rows. Minimal admin reads reuse existing audit API. No unrelated frontend, architecture rebuild or Sprint 3 work.


Seller authorization history acceptance: S2-C now includes seller-owned paginated immutable pricing-revision history, in addition to current rule detail. Historical terms are read-only and do not supply a stale mutation version or reprice existing offers. This corrects the initially omitted historical GET.

