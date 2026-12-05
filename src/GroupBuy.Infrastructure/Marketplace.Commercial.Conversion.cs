using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private string CommercialOrderDisplay(InstantOrder o) => o.Status switch
    {
        InstantOrderStatus.PendingPayment => o.ExpiresAtUtc <= clock.GetUtcNow() ? "Expired" : "PaymentPending",
        InstantOrderStatus.Paid => o.PreparationStartedAtUtc == null ? "Paid" : "Preparing",
        _ => o.Status.ToString()
    };

    public async Task<CommercialSelectionResult> SelectCommercialQuotation(Actor actor, Guid demandId, Guid quotationId,
        CommercialSelectRequest request, CancellationToken ct)
    {
        CommercialWrites(); await CommercialCustomer(actor, ct);
        CC(Microsoft.Extensions.Configuration.ConfigurationBinder.GetValue<bool>(config, "Commerce:InstantCheckoutEnabled"), "checkout_unavailable", "Direct checkout is disabled.", 503);
        // Ownership is checked before resolving seller identities or locking their stock.
        _ = await db.CommercialDemands.AsNoTracking().SingleOrDefaultAsync(x => x.Id == demandId && x.CustomerId == actor.UserId, ct) ?? throw Missing();
        var result = await CommercialCommand(actor, "select_quotation", request.IdempotencyKey, new { demandId, quotationId, request }, async () =>
        {
            var candidate = await db.CommercialQuotes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == quotationId &&
                db.CommercialDemandRevisions.Any(r => r.Id == x.DemandRevisionId && r.DemandId == demandId), ct) ?? throw Missing();
            var seller=await LockSeller(candidate.SellerId, ct);
            await MvpNewSales(seller,"CommercialQuotes",ct);await MvpQuantity(candidate.VariantId,(await db.CommercialQuoteRevisions.Where(r=>r.Id==request.QuotationRevisionId && r.QuotationId==candidate.Id).Select(r=>(decimal?)r.Quantity).SingleOrDefaultAsync(ct))??throw Missing(),ct);
            var d = await LockCommercialDemand(demandId, actor.UserId, ct);
            var q = await LockCommercialQuote(quotationId, candidate.SellerId, ct);
            CV(d.Version, request.ExpectedDemandVersion); CV(q.Version, request.ExpectedQuotationVersion);
            CommercialOpen(d, clock.GetUtcNow());
            CC(!await db.CommercialSelections.AnyAsync(x => x.DemandId == d.Id, ct), "already_converted", "This request already has an order.", 409);
            var r = await db.CommercialDemandRevisions.SingleAsync(x => x.Id == d.CurrentRevisionId && x.DemandId == d.Id, ct);
            var revision = await db.CommercialQuoteRevisions.SingleOrDefaultAsync(x => x.Id == request.QuotationRevisionId && x.QuotationId == q.Id, ct) ?? throw Missing();
            CC(revision.TermsDigest == request.TermsDigest, "terms_changed", "Accepted quotation terms do not match.", 409);
            var terms = CR<CommercialTerms>(revision.TermsJson);
            var reasons = await CommercialQuoteEligibility(d, r, q, revision, terms, ct);
            CC(reasons.Count == 0, "quotation_unavailable", "Quotation is no longer selectable. Refresh comparison.", 409);
            var now = clock.GetUtcNow();
            var until = new[] { now.AddMinutes(10), revision.ExpiresAtUtc, d.ExpiresAtUtc,
                terms.RequiredAtUtc.AddMinutes(-terms.PreparationMinutes) }.Min();
            CC(until >= now.AddSeconds(360), "checkout_window_too_short", "Insufficient safe checkout time.", 409);
            var selection = new CommercialSelection { DemandId = d.Id, DemandRevisionId = r.Id,
                QuotationRevisionId = revision.Id, CustomerId = actor.UserId, SellerId = q.SellerId, CreatedAtUtc = now };
            var order = new InstantOrder { SourceKind = DirectOrderSource.Demand, CommercialDemandId = d.Id,
                QuotationRevisionId = revision.Id, AvailabilityWindowId = revision.AvailabilityWindowId,
                RequiredAtUtc = terms.RequiredAtUtc, CustomerId = actor.UserId, SellerId = q.SellerId,
                ProductVariantId = q.VariantId, SellerLocationId = q.LocationId, Quantity = revision.Quantity,
                UnitPriceSnapshot = revision.UnitPriceGrossMinor / 100m, TotalAmount = revision.TotalMinor / 100m,
                IdempotencyKey = "commercial:" + selection.Id.ToString("N"), CreatedAt = now, UpdatedAt = now, ExpiresAtUtc = until };
            selection.InstantOrderId = order.Id;
            db.InstantOrders.Add(order); db.CommercialSelections.Add(selection);
            d.State = CommercialDemandState.Converted; d.ClosedAtUtc = now; d.Version++; d.UpdatedAt = now;
            q.State = CommercialQuoteState.ConvertedToOrder; q.Version++; q.UpdatedAt = now;
            Notify(actor.UserId, NotificationType.CommercialSelected, order.Id);
            Audit(actor, "CommercialQuotationConverted", selection);
            return selection.Id;
        }, ct);
        var saved = await db.CommercialSelections.AsNoTracking().SingleAsync(x => x.Id == result.Id && x.CustomerId == actor.UserId, ct);
        var selected = await db.CommercialQuoteRevisions.AsNoTracking().SingleAsync(x => x.Id == saved.QuotationRevisionId, ct);
        var orderRow = await db.InstantOrders.AsNoTracking().SingleAsync(x => x.Id == saved.InstantOrderId, ct);
        var demand = await db.CommercialDemands.AsNoTracking().SingleAsync(x => x.Id == saved.DemandId, ct);
        var snapshot = CR<CommercialTerms>(selected.TermsJson);
        return new(saved.Id, saved.DemandId, demand.Version, selected.QuotationId, selected.Id, new(orderRow.Id),
            new(snapshot.Price, snapshot.Product.SpecificationDigest, snapshot.Quantity, snapshot.Unit, snapshot.UnitQuantity),
            new(orderRow.ExpiresAtUtc, CommercialOrderDisplay(orderRow)), clock.GetUtcNow(), result.Replayed, request.ExpectedDemandVersion + 1);
    }

    private async Task<CommercialOrderView> CommercialOrderDto(InstantOrder order, CancellationToken ct)
    {
        var revision = await db.CommercialQuoteRevisions.AsNoTracking().SingleAsync(x => x.Id == order.QuotationRevisionId, ct);
        var t = CR<CommercialTerms>(revision.TermsJson);
        var dto = InstantDto(order) with { Display = new(t.Product.Description, t.Product.VariantName, t.Unit, t.UnitQuantity, t.Seller.DisplayName, t.SellerLocation) };
        return new(new(order.Id), order.CommercialDemandId!.Value, revision.Id, dto,
            new(t.Price, t.Product.SpecificationDigest, t.Quantity, t.Unit, t.UnitQuantity), t.RequiredAtUtc,
            CommercialOrderDisplay(order), CommercialOrderDisplay(order), clock.GetUtcNow());
    }

    public async Task<CommercialOrderView> GetCommercialOrder(Actor actor, Guid id, bool seller, CancellationToken ct)
    {
        var q = db.InstantOrders.AsNoTracking().Where(x => x.Id == id && x.SourceKind == DirectOrderSource.Demand);
        q = seller ? q.Where(x => db.Sellers.Any(s => s.Id == x.SellerId && s.OwnerUserId == actor.UserId)) : q.Where(x => x.CustomerId == actor.UserId);
        return await CommercialOrderDto(await q.SingleOrDefaultAsync(ct) ?? throw Missing(), ct);
    }

    public async Task<PageResponse<CommercialOrderView>> CommercialOrders(Actor actor, bool seller, PageRequest page, CancellationToken ct)
    {
        Page(page); var q = db.InstantOrders.AsNoTracking().Where(x => x.SourceKind == DirectOrderSource.Demand);
        q = seller ? q.Where(x => db.Sellers.Any(s => s.Id == x.SellerId && s.OwnerUserId == actor.UserId)) : q.Where(x => x.CustomerId == actor.UserId);
        var rows = await q.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        var views = new List<CommercialOrderView>(); foreach (var row in rows) views.Add(await CommercialOrderDto(row, ct));
        return new(views, page.Page, page.PageSize, await q.CountAsync(ct));
    }

    public async Task<CommercialOrderView> PrepareCommercialOrder(Actor actor, Guid id, CommercialPrepareRequest request, CancellationToken ct)
    {
        await CommercialCommand(actor, "prepare_commercial_order", request.IdempotencyKey, new { id, request }, async () =>
        {
            var (order, _) = await LockInstantPickup(actor, id, false, ct);
            CC(order.SourceKind == DirectOrderSource.Demand, "not_found", "Commercial order not found.", 404);
            CC(request.ExpectedOrderStatus == InstantOrderStatus.Paid && order.Status == InstantOrderStatus.Paid, "invalid_order_state", "Paid order required.", 409);
            if (order.PreparationStartedAtUtc == null)
            {
                order.PreparationStartedAtUtc = order.UpdatedAt = clock.GetUtcNow(); Audit(actor, "CommercialPreparationStarted", order);
            }
            return order.Id;
        }, ct);
        return await GetCommercialOrder(actor, id, true, ct);
    }
}
