using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public async Task<PageResponse<AdminMvpInventoryView>> AdminMvpInventory(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var term = Search(f.Search); var now = clock.GetUtcNow(); var free = InventoryAvailability.Rows(db, now);
        var q = from v in db.Variants.AsNoTracking() join p in db.Products on v.ProductId equals p.Id join inv in db.Inventories on v.Id equals inv.ProductVariantId into stocks from stock in stocks.DefaultIfEmpty()
            where (f.SellerId == null || v.SellerId == f.SellerId) && (f.ProductId == null || p.Id == f.ProductId) && (term == "" || p.Name.ToLower().Contains(term))
            select new AdminMvpInventoryView { VariantId = v.Id, SellerId = v.SellerId, ProductName = p.Name, Unit = v.UnitOfMeasure, Version = stock == null ? 0 : stock.Version,
                PhysicalQuantity = stock == null ? 0 : stock.AvailableQuantity, FreeQuantity = free.Where(i => i.VariantId == v.Id).Select(i => i.Quantity).Single(),
                PendingQuantity = (db.InstantOrders.Where(o => o.ProductVariantId == v.Id && o.Status == InstantOrderStatus.PendingPayment && o.ExpiresAtUtc > now).Sum(o => (decimal?)o.Quantity) ?? 0) +
                    (db.PaymentOrders.Where(o => o.CapturedAtUtc == null && o.ExpiresAtUtc > now && (o.State == PaymentState.Creating || o.State == PaymentState.Pending || o.State == PaymentState.Authorized) && db.Campaigns.Any(c => c.Id == o.CampaignId && c.ProductVariantId == v.Id && c.SellerMvpFixedPrice)).Sum(o => (decimal?)o.Quantity) ?? 0),
                ConfirmedAllocation = (db.Campaigns.Where(c => c.ProductVariantId == v.Id).Sum(c => (decimal?)c.CommittedQuantity) ?? 0) + (db.InstantOrders.Where(o => o.ProductVariantId == v.Id && (o.Status == InstantOrderStatus.Paid || o.Status == InstantOrderStatus.ReadyForPickup)).Sum(o => (decimal?)o.Quantity) ?? 0),
                OpeningQuantity = db.InventoryMovements.Where(m => m.VariantId == v.Id && (m.Kind == "OpeningBalance" || m.Kind == "MigrationOpeningBalance")).Sum(m => (decimal?)m.Delta) ?? 0,
                RestockedQuantity = db.InventoryMovements.Where(m => m.VariantId == v.Id && m.Kind == "Restock").Sum(m => (decimal?)m.Delta) ?? 0,
                DamagedQuantity = -(db.InventoryMovements.Where(m => m.VariantId == v.Id && m.Kind == "Damage").Sum(m => (decimal?)m.Delta) ?? 0),
                AdjustedDelta = db.InventoryMovements.Where(m => m.VariantId == v.Id && m.Kind == "Adjustment").Sum(m => (decimal?)m.Delta) ?? 0,
                FulfilledQuantity = -(db.InventoryMovements.Where(m => m.VariantId == v.Id && (m.Kind == "OfflineSale" || m.Kind == "GroupFulfillment" || m.Kind == "InstantFulfillment")).Sum(m => (decimal?)m.Delta) ?? 0) };
        return new(await q.OrderBy(r => r.VariantId).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct), page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<PageResponse<InventoryMovement>> AdminMvpInventoryMovements(Actor actor, Guid variantId, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var q = db.InventoryMovements.AsNoTracking().Where(m => m.VariantId == variantId &&
            (f.SellerId == null || m.SellerId == f.SellerId) && (f.FromUtc == null || m.CreatedAtUtc >= f.FromUtc && m.CreatedAtUtc < f.UntilUtc));
        return new(await q.OrderByDescending(m => m.CreatedAtUtc).ThenBy(m => m.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct), page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<PageResponse<AdminMvpPickupView>> AdminMvpPickups(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f);
        var group = from fulfillment in db.OrderFulfillments.AsNoTracking() join o in db.PaymentOrders on fulfillment.PaymentOrderId equals o.Id join c in db.Campaigns on o.CampaignId equals c.Id
            where (f.SellerId == null || c.SellerId == f.SellerId) && (f.GroupId == null || c.Id == f.GroupId) &&
                (f.FromUtc == null || fulfillment.CreatedAt >= f.FromUtc && fulfillment.CreatedAt < f.UntilUtc)
            select new { fulfillment.Id, OrderId = o.Id, c.SellerId, LocationId = c.SellerLocationId, fulfillment.State, fulfillment.ChoiceConfirmed,
                DeadlineUtc = c.PickupDeadlineUtc, ReadyAtUtc = fulfillment.State == FulfillmentState.ReadyForCollection ? (DateTimeOffset?)fulfillment.UpdatedAt : null, CompletedAtUtc = fulfillment.RedeemedAtUtc };
        if (f.Status != null) { CC(Enum.TryParse<FulfillmentState>(f.Status, out var state) && Enum.IsDefined(state), "invalid_status", "Use an existing fulfillment state."); group = group.Where(r => r.State == state); }
        var groupCount = await group.CountAsync(ct);
        // Each source is independently paginated; no secret-bearing domain object is serialized.
        var rows = await group.OrderBy(r => r.DeadlineUtc).ThenBy(r => r.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new(rows.Select(r => new AdminMvpPickupView(r.Id, "GroupBuy", r.OrderId, r.SellerId, r.LocationId, r.State.ToString(), r.ChoiceConfirmed, r.DeadlineUtc, r.ReadyAtUtc, r.CompletedAtUtc)).ToArray(), page.Page, page.PageSize, groupCount);
    }
    public async Task<PageResponse<AdminMvpPickupView>> AdminMvpInstantPickups(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f);
        var q = db.InstantOrders.AsNoTracking().Where(o => o.PaidAtUtc != null && (f.SellerId == null || o.SellerId == f.SellerId) && (f.FromUtc == null || o.CreatedAt >= f.FromUtc && o.CreatedAt < f.UntilUtc));
        if (f.Status != null) { CC(Enum.TryParse<InstantOrderStatus>(f.Status, out var state) && Enum.IsDefined(state), "invalid_status", "Invalid instant state."); q = q.Where(o => o.Status == state); }
        var count = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id).Skip(page.Offset).Take(page.PageSize)
            .Select(o => new { o.Id, o.SellerId, o.SellerLocationId, o.Status, o.ExpiresAtUtc, o.ReadyAtUtc, o.CompletedAtUtc }).ToArrayAsync(ct);
        return new(rows.Select(o => new AdminMvpPickupView(o.Id, "InstantBuy", o.Id, o.SellerId, o.SellerLocationId, o.Status.ToString(), true, null, o.ReadyAtUtc, o.CompletedAtUtc)).ToArray(), page.Page, page.PageSize, count);
    }
    public async Task<PageResponse<AdminMvpSupportView>> AdminMvpSupport(Actor actor, string source, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var term = Search(f.Search);
        CC(source is "Customer" or "Seller", "invalid_source", "Choose Customer or Seller.");
        if (source == "Customer")
        {
            var q = db.SupportTickets.AsNoTracking().Where(t => (f.CustomerId == null || t.CustomerId == f.CustomerId) &&
                (term == "" || t.Subject.ToLower().Contains(term) || t.Category.ToLower().Contains(term)) && (f.FromUtc == null || t.CreatedAt >= f.FromUtc && t.CreatedAt < f.UntilUtc));
            if (f.Status != null) { CC(Enum.TryParse<SupportTicketStatus>(f.Status, out var state) && Enum.IsDefined(state), "invalid_status", "Invalid ticket state."); q = q.Where(t => t.Status == state); }
            var count = await q.CountAsync(ct); var rows = await q.OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
            return new(rows.Select(t => new AdminMvpSupportView(t.Id, source, t.CustomerId, t.OrderId, t.OrderSource, t.Category, t.Subject, t.Message, t.Status.ToString(), t.CreatedAt, t.UpdatedAt)).ToArray(), page.Page, page.PageSize, count);
        }
        else
        {
            var q = db.SellerIssues.AsNoTracking().Where(t => (f.SellerId == null || t.SellerId == f.SellerId) && (term == "" || t.Type.ToLower().Contains(term)) && (f.Status == null || t.State == f.Status) && (f.FromUtc == null || t.CreatedAt >= f.FromUtc && t.CreatedAt < f.UntilUtc));
            var count = await q.CountAsync(ct); var rows = await q.OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
            return new(rows.Select(t => new AdminMvpSupportView(t.Id, source, t.SellerId, t.OrderId, null, t.Type, t.Type,
                protection.CreateProtector("Groudeal.SellerIssue.v1", t.SellerId.ToString("N")).Unprotect(t.DescriptionCiphertext), t.State, t.CreatedAt, t.UpdatedAt)).ToArray(), page.Page, page.PageSize, count);
        }
    }
    private async Task SupportAccess(Actor actor, string source, Guid id, bool admin, CancellationToken ct)
    {
        CC(source is "Customer" or "Seller", "invalid_source", "Choose Customer or Seller.");
        if (admin) await AdminMvpAccess(actor, ct);
        else CC(!actor.IsAdmin && await db.UsersProfile.AnyAsync(u => u.Id == actor.UserId && u.Status == AccountStatus.Active, ct), "forbidden", "Active support owner required.", 403);
        var permitted = source == "Customer" ? await db.SupportTickets.AnyAsync(t => t.Id == id && (admin || t.CustomerId == actor.UserId), ct) :
            await db.SellerIssues.AnyAsync(t => t.Id == id && (admin || db.Sellers.Any(s => s.Id == t.SellerId && s.OwnerUserId == actor.UserId)), ct);
        CC(permitted, "not_found", "Resource not found.", 404);
    }
    public async Task<PageResponse<AdminSupportMessageView>> SupportResponsesFor(Actor actor, string source, Guid id, PageRequest page, bool admin, CancellationToken ct)
    {
        Page(page); await SupportAccess(actor, source, id, admin, ct);
        var q = db.SupportResponses.AsNoTracking().Where(r => (source == "Customer" ? r.CustomerTicketId == id : r.SellerIssueId == id) && (admin || !r.Internal));
        var count = await q.CountAsync(ct); var rows = await q.OrderByDescending(r => r.CreatedAtUtc).ThenBy(r => r.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new(rows.Select(r => new AdminSupportMessageView(r.Id, r.AuthorUserId, r.Internal,
            protection.CreateProtector("Groudeal.SupportResponse.v1", source, id.ToString("N")).Unprotect(r.BodyCiphertext), r.CreatedAtUtc)).ToArray(), page.Page, page.PageSize, count);
    }
    public async Task<object> AdminMvpSupportDetail(Actor actor, string source, Guid id, CancellationToken ct)
    {
        await SupportAccess(actor, source, id, true, ct);
        AdminMvpSupportView ticket;
        if (source == "Customer") { var t = await db.SupportTickets.AsNoTracking().SingleAsync(t => t.Id == id, ct); ticket = new(t.Id, source, t.CustomerId, t.OrderId, t.OrderSource, t.Category, t.Subject, t.Message, t.Status.ToString(), t.CreatedAt, t.UpdatedAt); }
        else { var t = await db.SellerIssues.AsNoTracking().SingleAsync(t => t.Id == id, ct); ticket = new(t.Id, source, t.SellerId, t.OrderId, null, t.Type, t.Type, protection.CreateProtector("Groudeal.SellerIssue.v1", t.SellerId.ToString("N")).Unprotect(t.DescriptionCiphertext), t.State, t.CreatedAt, t.UpdatedAt); }
        return new { Ticket = ticket, Responses = await SupportResponsesFor(actor, source, id, new(1, 20), true, ct) };
    }
    public async Task<object> AdminRespondSupport(Actor actor, string source, Guid id, AdminSupportResponseRequest r, CancellationToken ct)
    {
        await SupportAccess(actor, source, id, true, ct); var body = CT(r.Body, 3000);
        var result = await CommercialCommand(actor, "admin_support_response", r.IdempotencyKey, new { source, id, r }, async () => {
            await Advisory("support-response:" + source + ":" + id, ct);
            if (source == "Customer")
            {
                var ticket = await db.SupportTickets.SingleAsync(t => t.Id == id, ct); await db.Entry(ticket).ReloadAsync(ct);
                CC(ticket.Status.ToString() == r.ExpectedStatus, "version_conflict", "Ticket state changed.", 409);
                CC(Enum.TryParse<SupportTicketStatus>(r.Status, out var status) && Enum.IsDefined(status) && (status == ticket.Status || ticket.Status == SupportTicketStatus.Open && status is SupportTicketStatus.InProgress or SupportTicketStatus.Resolved or SupportTicketStatus.Closed || ticket.Status == SupportTicketStatus.InProgress && status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed || ticket.Status == SupportTicketStatus.Resolved && status == SupportTicketStatus.Closed), "invalid_transition", "Invalid ticket transition.", 409);
                var before = ticket.Status.ToString(); ticket.Status = status; ticket.UpdatedAt = clock.GetUtcNow();
                if (status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed) ticket.ResolvedAtUtc ??= clock.GetUtcNow();
                AdminChange(actor, "AdminSupportResponded", ticket, r.Reason, before, r.Status);
            }
            else
            {
                var ticket = await db.SellerIssues.SingleAsync(t => t.Id == id, ct); await LockSeller(ticket.SellerId, ct); await db.Entry(ticket).ReloadAsync(ct);
                CC(ticket.State == r.ExpectedStatus, "version_conflict", "Issue state changed.", 409);
                CC(r.Status == ticket.State || ticket.State == "Open" && r.Status is "Reviewed" or "Closed" || ticket.State == "Reviewed" && r.Status == "Closed", "invalid_transition", "Invalid issue transition.", 409);
                var before = ticket.State; ticket.State = r.Status; ticket.UpdatedAt = clock.GetUtcNow(); AdminChange(actor, "AdminSupportResponded", ticket, r.Reason, before, r.Status);
            }
            var message = new SupportResponse { CustomerTicketId = source == "Customer" ? id : null, SellerIssueId = source == "Seller" ? id : null, AuthorUserId = actor.UserId,
                Internal = r.Internal, BodyCiphertext = protection.CreateProtector("Groudeal.SupportResponse.v1", source, id.ToString("N")).Protect(body), CreatedAtUtc = clock.GetUtcNow() };
            db.SupportResponses.Add(message); return message.Id;
        }, ct);
        return new { ResponseId = result.Id, Detail = await AdminMvpSupportDetail(actor, source, id, ct) };
    }
}
