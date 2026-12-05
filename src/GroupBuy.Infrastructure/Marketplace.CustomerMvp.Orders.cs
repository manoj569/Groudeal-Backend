using System.Data;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private async Task<IReadOnlyList<CustomerOrderView>> CustomerOrderCards(IReadOnlyList<SellerMvpOrderView> rows, CancellationToken ct)
    {
        var variants = rows.Select(r => r.VariantId).ToArray(); var groups = rows.Where(r => r.GroupId != null).Select(r => r.GroupId!.Value).ToArray();
        var instant = rows.Where(r => r.InstantOrderId != null).Select(r => r.InstantOrderId!.Value).ToArray();
        var sellers = await (from v in db.Variants join s in db.Sellers on v.SellerId equals s.Id where variants.Contains(v.Id) select new { v.Id, SellerId = s.Id, s.BusinessName }).ToDictionaryAsync(r => r.Id, ct);
        var groupRows = await db.Campaigns.AsNoTracking().Where(c => groups.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        var directRows = await db.InstantOrders.AsNoTracking().Where(o => instant.Contains(o.Id)).ToDictionaryAsync(o => o.Id, ct);
        var locations = groupRows.Values.Select(c => c.SellerLocationId).Concat(directRows.Values.Select(o => o.SellerLocationId)).Distinct().ToArray();
        var pickups = await db.Locations.AsNoTracking().Where(l => locations.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        return rows.Select(row =>
        {
            var seller = sellers[row.VariantId]; var campaign = row.GroupId is {} group ? groupRows[group] : null;
            var location = campaign?.SellerLocationId ?? directRows[row.Id].SellerLocationId;
            return new CustomerOrderView(row, seller.SellerId, seller.BusinessName, Pickup(pickups[location]), campaign?.Status.ToString(),
                row.CountsAsCommitted || row.RefundedMinor > 0, "/api/v1/customer-mvp/me/orders/" + row.Source + "/" + row.Id);
        }).ToArray();
    }
    public async Task<PageResponse<CustomerOrderView>> CustomerOrders(Actor actor, PageRequest page, string? status, SellerMvpOrderSource? source, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct); Page(page);
        CC(source == null || source is SellerMvpOrderSource.GroupBuy or SellerMvpOrderSource.InstantBuy or SellerMvpOrderSource.Demand or SellerMvpOrderSource.LegacyReservation,
            "invalid_source", "Choose an owned order source.");
        CC(status == null || status is "all" or "GroupForming" or "PendingPayment" or "Confirmed" or "Preparing" or "Ready" or "Completed" or "Cancelled" or "RefundRelated",
            "invalid_status", "Choose a supported order status.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var query = MvpOrderRows(null, clock.GetUtcNow(), actor.UserId);
        if (source != null) query = query.Where(o => o.Source == source);
        if (status != null && status != "all") query = query.Where(o => o.Status == status);
        var count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(o => o.CreatedAtUtc).ThenBy(o => o.Source).ThenBy(o => o.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        var cards = await CustomerOrderCards(rows, ct); await transaction.CommitAsync(ct);
        return new(cards, page.Page, page.PageSize, count);
    }
    public async Task<CustomerOrderDetail> CustomerOrder(Actor actor, SellerMvpOrderSource source, Guid id, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct);
        var row = await MvpOrderRows(null, clock.GetUtcNow(), actor.UserId).SingleOrDefaultAsync(o => o.Id == id && o.Source == source, ct) ?? throw Missing();
        var card = (await CustomerOrderCards([row], ct)).Single();
        MyOrderDetail? group = null; InstantOrderResponse? instant = null;
        if (source is SellerMvpOrderSource.GroupBuy or SellerMvpOrderSource.LegacyReservation) group = await MyOrder(actor, id, ct);
        else instant = await GetInstantOrder(actor, id, ct);
        var actions = new List<string> { "view_order", "contact_support" };
        var fulfillment = row.FulfillmentId is {} fulfillmentId ? await Fulfillment(actor, fulfillmentId, "customer", ct) : null;
        if (fulfillment is { ChoiceConfirmed: false, Redeemed: false, State: FulfillmentState.CampaignConfirmed } &&
            fulfillment.DeadlineUtc > clock.GetUtcNow() && row.PaymentStatus == "Captured" && !row.IsCancelled)
            actions.Add("confirm_fulfillment_choice");
        if (group?.Cancellation.CanCancel == true || instant?.CanCancel == true) actions.Add("cancel");
        if (group?.Order.Fulfillment.CanRequestPass == true || instant?.CanRequestPickupPass == true) actions.Add("request_pickup_pass");
        if (!row.IsCancelled && row.PaymentStatus is "Pending" or "Creating" && row.CountsAsCommitted == false) actions.Add("view_payment_status");
        return new(card, group, instant, actions) { Fulfillment = fulfillment };
    }
    public async Task<SupportTicketResponse> CustomerSupport(Actor actor, CustomerSupportRequest request, CancellationToken ct)
    {
        RequireCustomerMvp(); await CommercialCustomer(actor, ct); await MvpRequireFeature("Support", ct);
        CC(request.Category is "Payment" or "Quality" or "Quantity" or "GroupBuy" or "Pickup" or "Cancellation" or "Refund" or "Other",
            "invalid_category", "Choose a supported issue category.");
        CC(request.OrderId.HasValue == request.OrderSource.HasValue, "invalid_order_reference", "Supply both order source and ID, or neither.");
        var subject = CT(request.Subject, 120); var message = CT(request.Message, 2000);
        var result = await CommercialCommand(actor, "customer_mvp_support", request.IdempotencyKey, request, async () =>
        {
            if (request.OrderId is {} order)
                CC(await MvpOrderRows(null, clock.GetUtcNow(), actor.UserId).AnyAsync(o => o.Id == order && o.Source == request.OrderSource, ct), "not_found", "Resource not found.", 404);
            var ticket = new SupportTicket { CustomerId = actor.UserId, Category = request.Category, Subject = subject, Message = message,
                OrderId = request.OrderId, OrderSource = request.OrderSource?.ToString(), CreatedAt = clock.GetUtcNow(), UpdatedAt = clock.GetUtcNow() };
            db.SupportTickets.Add(ticket); Audit(actor, "CustomerSupportCreated", ticket); return ticket.Id;
        }, ct);
        var saved = await db.SupportTickets.AsNoTracking().SingleAsync(t => t.Id == result.Id && t.CustomerId == actor.UserId, ct);
        return new(saved.Id, saved.Category, saved.Subject, saved.Message, saved.Status, saved.CreatedAt, saved.UpdatedAt, saved.ResolvedAtUtc) { OrderSource = saved.OrderSource, OrderId = saved.OrderId };
    }
    public async Task<PageResponse<CustomerNotificationView>> CustomerNotifications(Actor actor, PageRequest page, bool unreadOnly, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct);
        var notifications = await Notifications(actor, page, unreadOnly, ct); var ids = notifications.Items.Select(n => n.EntityId).ToArray();
        var refunds = await db.PaymentRefunds.Where(r => ids.Contains(r.Id) && db.PaymentOrders.Any(o => o.Id == r.PaymentOrderId && o.CustomerId == actor.UserId)).ToDictionaryAsync(r => r.Id, r => r.PaymentOrderId, ct);
        var references = ids.Concat(refunds.Values).ToArray();
        var owned = await MvpOrderRows(null, clock.GetUtcNow(), actor.UserId).Where(o => references.Contains(o.Id) || o.GroupId != null && ids.Contains(o.GroupId.Value)
            || o.FulfillmentId != null && ids.Contains(o.FulfillmentId.Value) || o.PickupId != null && ids.Contains(o.PickupId.Value)).OrderByDescending(o => o.CreatedAtUtc).Take(2000).ToArrayAsync(ct);
        var rows = notifications.Items.Select(n =>
        {
            var target = refunds.GetValueOrDefault(n.EntityId, n.EntityId);
            var order = owned.FirstOrDefault(o => o.Id == target || o.GroupId == target || o.FulfillmentId == target || o.PickupId == target);
            // Existing commercial navigation is disabled in Phase1; point to owned history instead.
            var path = order == null || order.Source == SellerMvpOrderSource.Demand ? "/orders" : order.InstantOrderId != null ? "/purchases/orders/" + order.Id : "/orders/" + order.Id;
            return new CustomerNotificationView(n, path);
        }).ToArray();
        return new(rows, page.Page, page.PageSize, notifications.Total);
    }
    public async Task<CustomerGroupCheckout> CustomerQuote(Actor actor, Guid id, CheckoutQuoteRequest request, CancellationToken ct)
    {
        RequireCustomerMvp();
        CC(request.FulfillmentMode == OrderFulfillmentMode.SellerPickup && request.Address == null, "delivery_not_operational", "Phase1 checkout supports free pickup only.", 503);
        var quote = await Quote(actor, id, request, ct); var group = await CustomerGroup(id, request.Quantity, ct);
        var location = await db.Locations.AsNoTracking().SingleAsync(l => l.Id == group.LocationId, ct);
        return new(quote, group, Pickup(location), 0, 0, CustomerTax, CustomerCancellation);
    }
}
