using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private IQueryable<AdminMvpPaymentView> AdminPaymentRows()
    {
        var group = from o in db.PaymentOrders.AsNoTracking() join c in db.Campaigns on o.CampaignId equals c.Id
            select new AdminMvpPaymentView { Id = o.Id, OrderId = o.Id, SellerId = c.SellerId, CustomerId = o.CustomerId, Purpose = "GroupBuy", Provider = o.Provider,
                State = o.State == PaymentState.Captured ? "Captured" : o.State == PaymentState.Refunded ? "Refunded" : o.State == PaymentState.RefundPending ? "RefundPending" : o.State == PaymentState.Failed ? "Failed" : o.State == PaymentState.Expired ? "Expired" : o.State == PaymentState.Authorized ? "Authorized" : o.State == PaymentState.Creating ? "Creating" : "Pending",
                AmountMinor = o.MaximumAmountMinor, DeliveryFeeMinor = o.DeliveryFeeMinor, RefundedMinor = o.RefundedMinor,
                RefundRequestedMinor = db.PaymentRefunds.Where(r => r.PaymentOrderId == o.Id).Sum(r => (long?)r.AmountMinor) ?? 0,
                Captured = o.CapturedAtUtc != null, QualifiedGateway = o.Provider == "phonepe" && db.PhonePePaymentLinks.Any(l => l.PaymentOrderId == o.Id && l.Environment == "PRODUCTION" && l.ProviderOrderId != null),
                Synthetic = o.Provider == "Sandbox" || db.PhonePePaymentLinks.Any(l => l.PaymentOrderId == o.Id && l.Environment == "UAT"), SellerCash = o.Provider == "seller_cash", SellerUpi = o.Provider == "seller_upi",
                Fulfilled = db.OrderFulfillments.Any(f => f.PaymentOrderId == o.Id && f.State == FulfillmentState.Delivered && f.RedeemedAtUtc != null), CreatedAtUtc = o.CreatedAt, CapturedAtUtc = o.CapturedAtUtc,
                PaymentExpiresAtUtc = o.ExpiresAtUtc, UnknownCheckout = db.PhonePePaymentLinks.Any(l => l.PaymentOrderId == o.Id && l.CheckoutState == PhonePeCheckoutState.Unknown) };
        var instant = db.InstantOrders.AsNoTracking().Select(o => new AdminMvpPaymentView { Id = o.Id, OrderId = o.Id, SellerId = o.SellerId, CustomerId = o.CustomerId, Purpose = o.SourceKind == DirectOrderSource.Demand ? "Demand" : "InstantBuy", Provider = "phonepe",
            State = o.Status == InstantOrderStatus.Refunded ? "Refunded" : o.Status == InstantOrderStatus.RefundPending ? "RefundPending" : o.PaidAtUtc != null ? "Captured" : o.Status == InstantOrderStatus.Cancelled ? "Cancelled" : o.Status == InstantOrderStatus.Expired ? "Expired" : "Pending",
            AmountMinor = (long)(o.TotalAmount * 100), DeliveryFeeMinor = 0,
            RefundedMinor = db.PhonePeRefundLinks.Where(r => r.Status == PhonePeRefundLinkStatus.Completed && db.PhonePePaymentLinks.Any(l => l.Id == r.PhonePePaymentLinkId && l.InstantOrderId == o.Id)).Sum(r => (long?)r.AmountMinor) ?? 0,
            RefundRequestedMinor = db.PhonePeRefundLinks.Where(r => db.PhonePePaymentLinks.Any(l => l.Id == r.PhonePePaymentLinkId && l.InstantOrderId == o.Id)).Sum(r => (long?)r.AmountMinor) ?? 0,
            Captured = o.PaidAtUtc != null, QualifiedGateway = db.PhonePePaymentLinks.Any(l => l.InstantOrderId == o.Id && l.Environment == "PRODUCTION" && l.ProviderOrderId != null),
            Synthetic = db.PhonePePaymentLinks.Any(l => l.InstantOrderId == o.Id && l.Environment == "UAT"), SellerCash = false, SellerUpi = false,
            Fulfilled = o.CompletedAtUtc != null && o.Status == InstantOrderStatus.Completed, CreatedAtUtc = o.CreatedAt, CapturedAtUtc = o.PaidAtUtc,
            PaymentExpiresAtUtc = o.ExpiresAtUtc, UnknownCheckout = db.PhonePePaymentLinks.Any(l => l.InstantOrderId == o.Id && l.CheckoutState == PhonePeCheckoutState.Unknown) });
        var activation = db.SellerActivations.AsNoTracking().Select(a => new AdminMvpPaymentView { Id = a.Id, OrderId = null, SellerId = a.SellerId, CustomerId = null, Purpose = "SellerActivation", Provider = a.Source == SellerActivationSource.Paid ? "phonepe" : "Complimentary",
            State = a.State == SellerActivationState.Active ? "Active" : a.State == SellerActivationState.Failed ? "Failed" : a.State == SellerActivationState.RefundRequired ? "RefundRequired" : a.State == SellerActivationState.Refunded ? "Refunded" : "Pending",
            AmountMinor = a.AmountMinor, DeliveryFeeMinor = 0,
            RefundedMinor = db.PhonePeRefundLinks.Where(r => r.Status == PhonePeRefundLinkStatus.Completed && db.PhonePePaymentLinks.Any(l => l.Id == r.PhonePePaymentLinkId && l.SellerActivationId == a.Id)).Sum(r => (long?)r.AmountMinor) ?? 0,
            RefundRequestedMinor = db.PhonePeRefundLinks.Where(r => db.PhonePePaymentLinks.Any(l => l.Id == r.PhonePePaymentLinkId && l.SellerActivationId == a.Id)).Sum(r => (long?)r.AmountMinor) ?? 0,
            Captured = a.Source == SellerActivationSource.Paid && a.VerifiedAtUtc != null,
            QualifiedGateway = a.Source == SellerActivationSource.Paid && db.PhonePePaymentLinks.Any(l => l.SellerActivationId == a.Id && l.Environment == "PRODUCTION" && l.ProviderOrderId != null),
            Synthetic = db.PhonePePaymentLinks.Any(l => l.SellerActivationId == a.Id && l.Environment == "UAT"), SellerCash = false, SellerUpi = false,
            Fulfilled = false, CreatedAtUtc = a.CreatedAt, CapturedAtUtc = a.Source == SellerActivationSource.Paid ? a.VerifiedAtUtc : null,
            PaymentExpiresAtUtc = a.PaymentExpiresAtUtc, UnknownCheckout = db.PhonePePaymentLinks.Any(l => l.SellerActivationId == a.Id && l.CheckoutState == PhonePeCheckoutState.Unknown) });
        var counter = db.CounterReceipts.AsNoTracking().Where(r => r.PaymentOrderId == null && r.InstantOrderId == null).Select(r => new AdminMvpPaymentView { Id = r.Id, OrderId = r.Id, SellerId = r.SellerId, CustomerId = r.CustomerId, Purpose = r.CampaignId == null ? "OfflineSale" : "TentativeWalkIn", Provider = r.Evidence == CounterEvidence.SellerRecordedCash ? "seller_cash" : r.Evidence == CounterEvidence.SellerRecordedUpi ? "seller_upi" : "Uncollected",
            State = r.Evidence == CounterEvidence.Tentative ? "Tentative" : "SellerRecordedCollection", AmountMinor = r.AmountMinor, DeliveryFeeMinor = 0, RefundedMinor = 0, RefundRequestedMinor = 0,
            Captured = r.Evidence == CounterEvidence.SellerRecordedCash || r.Evidence == CounterEvidence.SellerRecordedUpi, QualifiedGateway = false, Synthetic = false, SellerCash = r.Evidence == CounterEvidence.SellerRecordedCash, SellerUpi = r.Evidence == CounterEvidence.SellerRecordedUpi,
            Fulfilled = r.Evidence != CounterEvidence.Tentative && r.CampaignId == null, CreatedAtUtc = r.CreatedAt, CapturedAtUtc = r.Evidence == CounterEvidence.Tentative ? null : r.CreatedAt,
            PaymentExpiresAtUtc = null, UnknownCheckout = false });
        return group.Concat(instant).Concat(activation).Concat(counter);
    }
    private IQueryable<AdminMvpPaymentView> AdminFilteredPayments(AdminMvpFilter f)
    {
        var q = AdminPaymentRows().Where(p => (f.SellerId == null || p.SellerId == f.SellerId) && (f.CustomerId == null || p.CustomerId == f.CustomerId) &&
            (f.FromUtc == null || p.CreatedAtUtc >= f.FromUtc && p.CreatedAtUtc < f.UntilUtc));
        if (f.Status == "Unknown") q = q.Where(p => p.UnknownCheckout);
        else if (f.Status != null) q = q.Where(p => p.State == f.Status);
        return q;
    }
    public async Task<PageResponse<AdminMvpPaymentView>> AdminMvpPayments(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var q = AdminFilteredPayments(f);
        return new(await q.OrderByDescending(p => p.CreatedAtUtc).ThenBy(p => p.Purpose).ThenBy(p => p.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct), page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<object> AdminMvpPayment(Actor actor, Guid id, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var payment = await AdminPaymentRows().SingleOrDefaultAsync(p => p.Id == id, ct) ?? throw Missing();
        var links = await db.PhonePePaymentLinks.AsNoTracking().Where(l => l.PaymentOrderId == id || l.InstantOrderId == id || l.SellerActivationId == id)
            .Select(l => new { l.Id, l.Environment, l.CheckoutState, l.ExpectedAmountMinor, l.CreatedAtUtc, l.InitiationStartedAtUtc, l.InitiationCompletedAtUtc }).ToArrayAsync(ct);
        return new { Payment = payment, Attempts = links, Refunds = await AdminMvpRefunds(actor, new(), ct, id),
            Audit = await AdminAudit(actor, new(1, 20), null, null, null, id, null, null, ct), ManualVerificationAvailable = false };
    }
    public async Task<PageResponse<AdminMvpRefundView>> AdminMvpRefunds(Actor actor, AdminMvpFilter f, CancellationToken ct, Guid? orderId = null)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f);
        var group = from r in db.PaymentRefunds.AsNoTracking() join o in db.PaymentOrders on r.PaymentOrderId equals o.Id join c in db.Campaigns on o.CampaignId equals c.Id
            select new AdminMvpRefundView { Id = r.Id, PaymentId = o.Id, OrderId = o.Id, SellerId = c.SellerId, Source = o.Provider, Purpose = "GroupBuy",
                AmountMinor = r.AmountMinor, State = r.State == RefundState.Completed ? "Completed" : r.State == RefundState.Exhausted ? "Exhausted" : r.State == RefundState.ManualRequired ? "ManualRequired" : r.State == RefundState.Processing ? "Processing" : "Pending", Reason = r.Reason, ProviderReference = r.ProviderRefundId, RequestedAtUtc = r.CreatedAt, CompletedAtUtc = r.State == RefundState.Completed ? r.UpdatedAt : null,
                ProviderVerified = r.State == RefundState.Completed && o.Provider == "phonepe" && db.PhonePePaymentLinks.Any(l => l.PaymentOrderId == o.Id && l.Environment == "PRODUCTION"),
                Synthetic = o.Provider == "Sandbox" || db.PhonePePaymentLinks.Any(l => l.PaymentOrderId == o.Id && l.Environment == "UAT") };
        var direct = from r in db.PhonePeRefundLinks.AsNoTracking() join l in db.PhonePePaymentLinks on r.PhonePePaymentLinkId equals l.Id
            where r.PaymentRefundId == null && (l.InstantOrderId != null || l.SellerActivationId != null)
            select new AdminMvpRefundView { Id = r.Id, PaymentId = l.InstantOrderId ?? l.SellerActivationId!.Value, OrderId = l.InstantOrderId,
                SellerId = l.InstantOrderId != null ? db.InstantOrders.Where(o => o.Id == l.InstantOrderId).Select(o => o.SellerId).Single() : db.SellerActivations.Where(a => a.Id == l.SellerActivationId).Select(a => a.SellerId).Single(), Source = "phonepe", Purpose = l.SellerActivationId != null ? "SellerActivation" : db.InstantOrders.Where(o => o.Id == l.InstantOrderId).Select(o => o.SourceKind == DirectOrderSource.Demand ? "Demand" : "InstantBuy").Single(),
                AmountMinor = r.AmountMinor, State = r.Status == PhonePeRefundLinkStatus.Completed ? "Completed" : r.Status == PhonePeRefundLinkStatus.Failed ? "Failed" : r.Status == PhonePeRefundLinkStatus.Pending ? "Pending" : "Created", Reason = r.Reason, ProviderReference = r.ProviderRefundId, RequestedAtUtc = r.CreatedAtUtc, CompletedAtUtc = r.CompletedAtUtc,
                ProviderVerified = r.Status == PhonePeRefundLinkStatus.Completed && l.Environment == "PRODUCTION", Synthetic = l.Environment == "UAT" };
        var q = group.Concat(direct).Where(r => (f.SellerId == null || r.SellerId == f.SellerId) && (orderId == null || r.OrderId == orderId || r.PaymentId == orderId) &&
            (f.Status == null || r.State == f.Status) && (f.FromUtc == null || r.RequestedAtUtc >= f.FromUtc && r.RequestedAtUtc < f.UntilUtc));
        return new(await q.OrderByDescending(r => r.RequestedAtUtc).ThenBy(r => r.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct), page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<object> AdminMvpDashboard(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var (periodStart, periodEnd) = AdminPeriod(f); var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var orders = AdminOrderRows(f with { FromUtc = periodStart, UntilUtc = periodEnd });
        var payments = AdminFilteredPayments(f with { FromUtc = periodStart, UntilUtc = periodEnd }); var captured = payments.Where(p => p.Captured);
        var money = await captured.GroupBy(p => 1).Select(g => new {
            VerifiedCustomerCollectionsMinor = g.Where(p => p.QualifiedGateway && !p.Synthetic && p.Purpose != "SellerActivation").Sum(p => p.AmountMinor),
            VerifiedActivationCollectionsMinor = g.Where(p => p.QualifiedGateway && !p.Synthetic && p.Purpose == "SellerActivation").Sum(p => p.AmountMinor),
            ActivationRevenueMinor = g.Where(p => p.QualifiedGateway && !p.Synthetic && p.Purpose == "SellerActivation" && p.State == "Active").Sum(p => p.AmountMinor - p.RefundedMinor),
            SellerRecordedCashMinor = g.Where(p => p.SellerCash).Sum(p => p.AmountMinor), SellerRecordedUpiMinor = g.Where(p => p.SellerUpi).Sum(p => p.AmountMinor),
            SyntheticProductCollectionsMinor = g.Where(p => p.Synthetic && p.Purpose != "SellerActivation").Sum(p => p.AmountMinor),
            SyntheticActivationCollectionsMinor = g.Where(p => p.Synthetic && p.Purpose == "SellerActivation").Sum(p => p.AmountMinor),
            UnqualifiedRecordedCollectionsMinor = g.Where(p => !p.QualifiedGateway && !p.Synthetic && !p.SellerCash && !p.SellerUpi).Sum(p => p.AmountMinor),
            RecordedProductGmvMinor = g.Where(p => !p.Synthetic && p.Purpose != "SellerActivation").Sum(p => Math.Max(0, p.AmountMinor - p.DeliveryFeeMinor - p.RefundRequestedMinor)),
            RefundCompletedMinor = g.Where(p => p.QualifiedGateway && !p.Synthetic).Sum(p => p.RefundedMinor),
            SellerDirectRefundRecordedMinor = g.Where(p => p.SellerCash || p.SellerUpi).Sum(p => p.RefundedMinor),
            RefundObligationsMinor = g.Where(p => p.QualifiedGateway && !p.Synthetic).Sum(p => p.RefundRequestedMinor)
        }).SingleOrDefaultAsync(ct) ?? new { VerifiedCustomerCollectionsMinor = 0L, VerifiedActivationCollectionsMinor = 0L, ActivationRevenueMinor = 0L, SellerRecordedCashMinor = 0L, SellerRecordedUpiMinor = 0L,
            SyntheticProductCollectionsMinor = 0L, SyntheticActivationCollectionsMinor = 0L, UnqualifiedRecordedCollectionsMinor = 0L, RecordedProductGmvMinor = 0L,
            RefundCompletedMinor = 0L, SellerDirectRefundRecordedMinor = 0L, RefundObligationsMinor = 0L };
        CC(money.VerifiedCustomerCollectionsMinor <= CommercialRules.MaximumMinor && money.RecordedProductGmvMinor <= CommercialRules.MaximumMinor && money.SyntheticProductCollectionsMinor <= CommercialRules.MaximumMinor && money.ActivationRevenueMinor <= CommercialRules.MaximumMinor,
            "summary_range_too_large", "Narrow the period to keep money within supported exact numeric limits.");
        var group = db.Campaigns.Where(c => (f.SellerId == null || c.SellerId == f.SellerId) && c.CreatedAt >= periodStart && c.CreatedAt < periodEnd);
        var groupCount = await group.CountAsync(ct);
        var confirmedGroups = await group.CountAsync(c => c.Status == CampaignStatus.Successful || c.Status == CampaignStatus.FulfillmentInProgress || c.Status == CampaignStatus.Completed || c.Status == CampaignStatus.Confirmed, ct);
        var pickupOrders = orders.Where(o => o.FulfillmentKind == "seller_pickup" && o.CountsAsCommitted);
        var pickupCount = await pickupOrders.CountAsync(ct); var completedPickups = await pickupOrders.CountAsync(o => o.Status == "Completed", ct);
        var result = new { FromUtc = periodStart, UntilUtc = periodEnd, ReportTimeZone = "Asia/Kolkata", PeriodBasis = "Record creation cohort; current financial/fulfillment state. Not a settlement ledger.", ServerTimeUtc = now,
            Marketplace = new { Customers = await AdminCustomerRows().CountAsync(ct), RegisteredSellers = await db.Sellers.CountAsync(ct), ApprovedSellers = await db.Sellers.CountAsync(s => s.VerificationStatus == VerificationStatus.Approved, ct),
                PendingSellers = await db.Sellers.CountAsync(s => s.VerificationStatus == VerificationStatus.Pending, ct), SuspendedSellers = await db.Sellers.CountAsync(s => s.Status == ResourceStatus.Inactive, ct),
                ActiveShops = await SellerMvpVisibility.AcquirableSellers(db).CountAsync(ct), ExpiredActivations = await db.SellerActivations.CountAsync(a => a.State == SellerActivationState.Active && a.EndsAtUtc <= now, ct),
                ListedProducts = await db.Products.CountAsync(ct), PublishedProducts = await SellerMvpVisibility.AcquirableProducts(db).CountAsync(ct),
                NewCustomers = await AdminCustomerRows().CountAsync(u => u.CreatedAt >= periodStart && u.CreatedAt < periodEnd, ct), DailyActivations = await db.SellerActivations.CountAsync(a => a.CreatedAt >= periodStart && a.CreatedAt < periodEnd, ct) },
            Orders = new { Total = await orders.CountAsync(ct), InstantBuy = await orders.CountAsync(o => o.Source == SellerMvpOrderSource.InstantBuy, ct), GroupBuy = await orders.CountAsync(o => o.Source == SellerMvpOrderSource.GroupBuy, ct),
                IndividualBulk = await orders.CountAsync(o => o.IsBulkBuy, ct), WalkInGroups = await orders.CountAsync(o => o.Source == SellerMvpOrderSource.GroupBuy && o.CounterReceiptId != null, ct), OfflineSales = await orders.CountAsync(o => o.Source == SellerMvpOrderSource.OfflineSale, ct),
                Completed = await orders.CountAsync(o => o.Status == "Completed", ct), Cancelled = await orders.CountAsync(o => o.IsCancelled, ct), PendingPickups = await orders.CountAsync(o => o.FulfillmentKind == "seller_pickup" && (o.Status == "Confirmed" || o.Status == "Preparing" || o.Status == "Ready"), ct) },
            Groups = new { Total = await group.CountAsync(ct), Forming = await group.CountAsync(c => c.Status == CampaignStatus.Open || c.Status == CampaignStatus.MinimumReached, ct),
                Confirmed = await group.CountAsync(c => c.Status == CampaignStatus.Successful || c.Status == CampaignStatus.FulfillmentInProgress || c.Status == CampaignStatus.Completed || c.Status == CampaignStatus.Confirmed, ct),
                Expired = await group.CountAsync(c => c.Status == CampaignStatus.Expired || c.Status == CampaignStatus.Failed, ct), Cancelled = await group.CountAsync(c => c.Status == CampaignStatus.Cancelled, ct) },
            Financial = money, PaymentStatus = await payments.GroupBy(p => p.State).Select(g => new { State = g.Key, Count = g.Count(), AmountMinor = g.Sum(p => p.AmountMinor) }).ToArrayAsync(ct),
            UnknownCheckoutAttempts = await payments.CountAsync(p => p.UnknownCheckout, ct), CompletedPickups = completedPickups,
            GroupCompletionPercent = groupCount == 0 ? (decimal?)null : decimal.Round(100m * confirmedGroups / groupCount, 2),
            PickupCompletionPercent = pickupCount == 0 ? (decimal?)null : decimal.Round(100m * completedPickups / pickupCount, 2),
            CommissionMinor = 0, PlatformFeeMinor = 0, PickupFeeMinor = 0, PayoutExecutionEnabled = false,
            FinancialQualification = "Only captured PRODUCTION PhonePe mappings enter verified collections/revenue. UAT and sandbox are synthetic; historical environments without immutable qualification are separately unqualified. Cash/UPI are seller attestations. Free grants are not revenue." };
        await tx.CommitAsync(ct); return result;
    }
    public async Task<PageResponse<AdminMvpSettlementView>> AdminMvpSettlements(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var term = Search(f.Search);
        var sellers = db.Sellers.AsNoTracking().Where(s => (f.SellerId == null || s.Id == f.SellerId) && (term == "" || s.BusinessName.ToLower().Contains(term)));
        var count = await sellers.CountAsync(ct); var rows = await sellers.OrderBy(s => s.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct); var ids = rows.Select(s => s.Id).ToArray();
        var totals = await AdminFilteredPayments(f with { SellerId = null }).Where(p => ids.Contains(p.SellerId) && p.Purpose != "SellerActivation" && p.Captured).GroupBy(p => p.SellerId)
            .Select(g => new { SellerId = g.Key, Verified = g.Where(p => p.QualifiedGateway && !p.Synthetic).Sum(p => p.AmountMinor - p.DeliveryFeeMinor),
                Direct = g.Where(p => p.SellerCash || p.SellerUpi).Sum(p => p.AmountMinor), Synthetic = g.Where(p => p.Synthetic).Sum(p => p.AmountMinor),
                Refunds = g.Where(p => p.QualifiedGateway && !p.Synthetic).Sum(p => p.RefundRequestedMinor),
                Eligible = g.Where(p => p.QualifiedGateway && !p.Synthetic && p.Fulfilled).Sum(p => Math.Max(0, p.AmountMinor - p.DeliveryFeeMinor - p.RefundRequestedMinor)),
                Withheld = g.Where(p => p.QualifiedGateway && !p.Synthetic && !p.Fulfilled).Sum(p => Math.Max(0, p.AmountMinor - p.DeliveryFeeMinor - p.RefundRequestedMinor)) }).ToDictionaryAsync(r => r.SellerId, ct);
        return new(rows.Select(s => { var total = totals.GetValueOrDefault(s.Id); return new AdminMvpSettlementView(s.Id, s.BusinessName, total?.Verified ?? 0, total?.Direct ?? 0, total?.Synthetic ?? 0, total?.Refunds ?? 0, total?.Eligible ?? 0, total?.Withheld ?? 0, false, false,
            "Monitoring estimate only. Provider marketplace settlement architecture, lawful deductions and reconciliation require confirmation; no payout authority or completed settlement records are invented."); }).ToArray(), page.Page, page.PageSize, count);
    }
    public async Task<PageResponse<AdminMvpPerformanceView>> AdminMvpPerformance(Actor actor, string dimension, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var (periodStart, periodEnd) = AdminPeriod(f);
        CC(dimension is "sellers" or "products", "invalid_dimension", "Choose sellers or products.");
        var q = from o in AdminOrderRows(f with { FromUtc = periodStart, UntilUtc = periodEnd }) join v in db.Variants on o.VariantId equals v.Id join s in db.Sellers on v.SellerId equals s.Id
            group o by new { Id = dimension == "sellers" ? v.SellerId : v.ProductId, Name = dimension == "sellers" ? s.BusinessName : o.ProductName } into g
            select new AdminMvpPerformanceView { Id = g.Key.Id, Name = g.Key.Name, Orders = g.Count(), CompletedOrders = g.Count(o => o.Status == "Completed"), Quantity = g.Where(o => o.CountsAsCommitted).Sum(o => o.Quantity),
                RecordedProductMinor = g.Where(o => o.CountsAsCommitted && !o.IsSandbox && o.PaymentEvidence != "NotTracked").Sum(o => o.AmountMinor - o.DeliveryFeeMinor),
                SyntheticProductMinor = g.Where(o => o.CountsAsCommitted && o.IsSandbox).Sum(o => o.AmountMinor - o.DeliveryFeeMinor) };
        return new(await q.OrderByDescending(r => r.RecordedProductMinor).ThenBy(r => r.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct), page.Page, page.PageSize, await q.CountAsync(ct));
    }
}
