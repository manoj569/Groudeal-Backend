using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public async Task<PageResponse<AdminMvpSellerView>> AdminMvpSellers(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var term = Search(f.Search); var locality = Search(f.Locality); var business = Search(f.BusinessType); var now = clock.GetUtcNow();
        CC(f.Activation == null || new[] { "Active", "Expired", "Pending", "Never" }.Contains(f.Activation), "invalid_activation_filter", "Invalid activation filter.");
        var q = db.Sellers.AsNoTracking().Where(s => (f.SellerId == null || s.Id == f.SellerId) && (f.Verification == null || s.VerificationStatus == f.Verification) &&
            (term == "" || s.BusinessName.ToLower().Contains(term)) && (locality == "" || db.Locations.Any(l => l.SellerId == s.Id && l.Area.ToLower().Contains(locality))) &&
            (business == "" || db.SellerShops.Any(sh => sh.SellerId == s.Id && sh.BusinessType.ToLower().Contains(business))) &&
            (f.FromUtc == null || s.CreatedAt >= f.FromUtc && s.CreatedAt < f.UntilUtc));
        if (f.Status != null) { CC(Enum.TryParse<ResourceStatus>(f.Status, out var state) && Enum.IsDefined(state), "invalid_status", "Invalid seller state."); q = q.Where(s => s.Status == state); }
        if (f.Activation == "Active") q = q.Where(s => db.SellerActivations.Any(a => a.SellerId == s.Id && a.State == SellerActivationState.Active && a.EndsAtUtc > now && a.StartsAtUtc <= now));
        if (f.Activation == "Expired") q = q.Where(s => db.SellerActivations.Any(a => a.SellerId == s.Id && a.State == SellerActivationState.Active && a.EndsAtUtc <= now) && !db.SellerActivations.Any(a => a.SellerId == s.Id && a.State == SellerActivationState.Active && a.EndsAtUtc > now));
        if (f.Activation == "Pending") q = q.Where(s => db.SellerActivations.Any(a => a.SellerId == s.Id && a.State == SellerActivationState.PendingPayment && a.PaymentExpiresAtUtc > now));
        if (f.Activation == "Never") q = q.Where(s => !db.SellerActivations.Any(a => a.SellerId == s.Id));
        var count = await q.CountAsync(ct); var eligible = SellerMvpVisibility.AcquirableSellers(db);
        var rows = await (from s in q join shop in db.SellerShops on s.Id equals shop.SellerId into shops from sh in shops.DefaultIfEmpty()
            orderby s.CreatedAt descending, s.Id
            select new AdminMvpSellerView(s.Id, s.OwnerUserId, s.BusinessName, sh == null ? s.SellerType.ToString() : sh.BusinessType, s.VerificationStatus,
                s.Status, sh == null ? null : sh.Publication, sh == null ? 0 : sh.Version, eligible.Any(e => e.Id == s.Id),
                db.SellerActivations.Where(a => a.SellerId == s.Id && a.State == SellerActivationState.Active && a.StartsAtUtc <= now && a.EndsAtUtc > now).Max(a => a.EndsAtUtc), s.CreatedAt))
            .Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new(rows, page.Page, page.PageSize, count);
    }
    public async Task<object> AdminMvpSeller(Actor actor, Guid id, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var seller = await db.Sellers.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw Missing();
        var shop = await db.SellerShops.AsNoTracking().SingleOrDefaultAsync(s => s.SellerId == id, ct);
        return new { Seller = await AdminSeller(actor, id, ct), Shop = shop == null ? null : await MvpShopDto(seller, shop, ct),
            Activations = await SellerActivationHistory(actor, new(1, 20), id, ct), Orders = await AdminMvpOrders(actor, new(SellerId: id), ct) };
    }
    private IQueryable<User> AdminCustomerRows() => db.UsersProfile.AsNoTracking().Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == "CUSTOMER")) &&
        !db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == "ADMIN")));
    private IQueryable<AdminMvpCustomerView> AdminCustomerProjection(IQueryable<User> q) => q.Select(u => new AdminMvpCustomerView(u.Id, u.DisplayName, u.Status, u.CreatedAt,
        db.PaymentOrders.Count(o => o.CustomerId == u.Id) + db.InstantOrders.Count(o => o.CustomerId == u.Id) + db.Reservations.Count(r => r.CustomerUserId == u.Id && !db.PaymentOrders.Any(o => o.ReservationId == r.Id)),
        db.SupportTickets.Count(t => t.CustomerId == u.Id)) { Version = db.Users.Where(a => a.Id == u.Id).Select(a => a.TokenVersion).Single() });
    public async Task<PageResponse<AdminMvpCustomerView>> AdminMvpCustomers(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var term = Search(f.Search);
        var q = AdminCustomerRows().Where(u => (f.CustomerId == null || u.Id == f.CustomerId) && (term == "" || u.DisplayName.ToLower().Contains(term)) && (f.FromUtc == null || u.CreatedAt >= f.FromUtc && u.CreatedAt < f.UntilUtc));
        if (f.Status != null) { CC(Enum.TryParse<AccountStatus>(f.Status, out var status) && Enum.IsDefined(status), "invalid_status", "Invalid customer state."); q = q.Where(u => u.Status == status); }
        return new(await AdminCustomerProjection(q.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id).Skip(page.Offset).Take(page.PageSize)).ToArrayAsync(ct), page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<object> AdminMvpCustomer(Actor actor, Guid id, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var customer = await AdminCustomerProjection(AdminCustomerRows().Where(u => u.Id == id)).SingleOrDefaultAsync(ct) ?? throw Missing();
        return new { Customer = customer, Orders = await AdminMvpOrders(actor, new(CustomerId: id), ct), Payments = await AdminMvpPayments(actor, new(CustomerId: id), ct) };
    }
    public async Task<PageResponse<AdminMvpProductView>> AdminMvpProducts(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var term = Search(f.Search);
        var q = db.Products.AsNoTracking().Where(p => (f.ProductId == null || p.Id == f.ProductId) && (f.SellerId == null || p.SellerId == f.SellerId) &&
            (f.CategoryId == null || p.CategoryId == f.CategoryId) && (term == "" || p.Name.ToLower().Contains(term)) && (f.FromUtc == null || p.CreatedAt >= f.FromUtc && p.CreatedAt < f.UntilUtc));
        CC(f.Status == null || f.Status is "Blocked" or "Active" or "Inactive", "invalid_status", "Use Blocked, Active or Inactive.");
        if (f.Status == "Blocked") q = q.Where(p => p.AdminSaleBlocked); else if (f.Status != null) { var state = Enum.Parse<ResourceStatus>(f.Status); q = q.Where(p => p.Status == state); }
        var count = await q.CountAsync(ct); var rows = await q.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        var ids = rows.Select(p => p.Id).ToArray(); var free = InventoryAvailability.Rows(db, clock.GetUtcNow());
        var variants = await (from v in db.Variants.AsNoTracking() join policy in db.SellerVariantPolicies on v.Id equals policy.VariantId into policies from pol in policies.DefaultIfEmpty()
            where ids.Contains(v.ProductId) orderby v.Id select new { v, Policy = pol, Free = free.Where(i => i.VariantId == v.Id).Select(i => i.Quantity).Single() }).Take(2000).ToArrayAsync(ct);
        var images = config.GetValue<bool>("Media:Enabled") ? await db.CatalogImages.AsNoTracking().Where(i => i.IsActive && i.ProductId != null && ids.Contains(i.ProductId.Value)).OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToArrayAsync(ct) : [];
        var result = rows.Select(p => new AdminMvpProductView(p.Id, p.SellerId, p.CategoryId, p.Name, p.Description, p.Status, p.AdminSaleBlocked, p.AdminModerationVersion, p.AdminModerationReason, p.AdminModeratedAtUtc,
            variants.Where(r => r.v.ProductId == p.Id).Take(100).Select(r => new AdminMvpVariantView(r.v.Id, r.v.VariantName, CustomerPublicBrand(r.v.AttributesJson), r.v.UnitOfMeasure, r.v.UnitQuantity,
                r.v.InstantUnitPrice, r.Policy?.Grade ?? "", r.Policy?.Quality ?? "", r.Policy?.Storage ?? "", r.Policy?.ExpiresAtUtc, r.Policy?.MinimumQuantity, r.Policy?.QuantityIncrement, r.Free, CustomerPublicAttribute(r.v.AttributesJson, "origin"), r.Policy?.ManufacturedAtUtc)).ToArray(),
            images.Where(i => i.ProductId == p.Id).Select(CatalogImageService.Reference).ToArray()) { ProductType = p.ProductType }).ToArray();
        return new(result, page.Page, page.PageSize, count);
    }
    public async Task<AdminMvpProductView> AdminMvpProduct(Actor actor, Guid id, CancellationToken ct)
        => (await AdminMvpProducts(actor, new(ProductId: id), ct)).Items.SingleOrDefault() ?? throw Missing();

    private IQueryable<SellerMvpOrderView> AdminOrderRows(AdminMvpFilter f)
    {
        var term = Search(f.Search); var q = MvpOrderRows(f.SellerId, clock.GetUtcNow(), f.CustomerId);
        if (f.OrderSource != null) q = q.Where(o => o.Source == f.OrderSource);
        if (f.GroupId != null) q = q.Where(o => o.GroupId == f.GroupId);
        if (f.Status != null) q = q.Where(o => o.Status == f.Status || o.PaymentStatus == f.Status);
        if (f.FromUtc != null) q = q.Where(o => o.CreatedAtUtc >= f.FromUtc && o.CreatedAtUtc < f.UntilUtc);
        if (f.ProductId != null) q = q.Where(o => db.Variants.Any(v => v.Id == o.VariantId && v.ProductId == f.ProductId));
        if (term != "") q = q.Where(o => o.ProductName.ToLower().Contains(term) || o.VariantName.ToLower().Contains(term));
        return q;
    }
    public async Task<PageResponse<AdminMvpOrderView>> AdminMvpOrders(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var q = AdminOrderRows(f); var count = await q.CountAsync(ct);
        var rows = await (from o in q join v in db.Variants on o.VariantId equals v.Id orderby o.CreatedAtUtc descending, o.Source, o.Id
            select new AdminMvpOrderView(o, v.SellerId,
                o.Source == SellerMvpOrderSource.GroupBuy ? db.PaymentOrders.Where(p => p.Id == o.Id).Select(p => p.CustomerId).SingleOrDefault() :
                o.InstantOrderId != null ? db.InstantOrders.Where(p => p.Id == o.Id).Select(p => (Guid?)p.CustomerId).SingleOrDefault() :
                o.Source == SellerMvpOrderSource.LegacyReservation ? db.Reservations.Where(r => r.Id == o.Id).Select(r => (Guid?)r.CustomerUserId).SingleOrDefault() : null,
                o.GroupId != null ? db.Campaigns.Where(c => c.Id == o.GroupId).Select(c => (Guid?)c.SellerLocationId).SingleOrDefault() :
                o.InstantOrderId != null ? db.InstantOrders.Where(p => p.Id == o.Id).Select(p => (Guid?)p.SellerLocationId).SingleOrDefault() : null))
            .Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new(rows, page.Page, page.PageSize, count);
    }
    public async Task<object> AdminMvpOrder(Actor actor, SellerMvpOrderSource source, Guid id, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); CC(Enum.IsDefined(source), "invalid_source", "Invalid source.");
        var order = await MvpOrderRows(null, clock.GetUtcNow()).SingleOrDefaultAsync(o => o.Source == source && o.Id == id, ct) ?? throw Missing();
        PickupResponse? pickup = null;
        Guid? location = order.GroupId != null ? await db.Campaigns.Where(c => c.Id == order.GroupId).Select(c => (Guid?)c.SellerLocationId).SingleAsync(ct) :
            order.InstantOrderId != null ? await db.InstantOrders.Where(o => o.Id == id).Select(o => (Guid?)o.SellerLocationId).SingleAsync(ct) : null;
        if (location is {} locationId) pickup = Pickup(await db.Locations.AsNoTracking().SingleAsync(l => l.Id == locationId, ct));
        else if (order.CounterReceiptId is {} receiptId) pickup = CR<PickupResponse>(await db.CounterReceipts.Where(r => r.Id == receiptId).Select(r => r.PickupSnapshotJson).SingleAsync(ct));
        var events = await AdminAudit(actor, new(1, 20), null, null, null, id, null, null, ct);
        var refunds = await AdminMvpRefunds(actor, new(), ct, id);
        return new { Order = order, Pickup = pickup, Events = events, Refunds = refunds, SecretAccessAvailable = false };
    }
    public async Task<PageResponse<AdminMvpGroupView>> AdminMvpGroups(Actor actor, AdminMvpFilter f, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); var page = AdminPage(f); var term = Search(f.Search); var area = Search(f.Locality);
        var q = db.Campaigns.AsNoTracking().Where(c => (f.SellerId == null || c.SellerId == f.SellerId) && (f.GroupId == null || c.Id == f.GroupId) &&
            (f.ProductId == null || db.Variants.Any(v => v.Id == c.ProductVariantId && v.ProductId == f.ProductId)) &&
            (term == "" || c.Title.ToLower().Contains(term)) && (area == "" || db.Locations.Any(l => l.Id == c.SellerLocationId && l.Area.ToLower().Contains(area))) &&
            (f.FromUtc == null || c.CreatedAt >= f.FromUtc && c.CreatedAt < f.UntilUtc));
        if (f.Status == "Forming") q = q.Where(c => c.Status == CampaignStatus.Open || c.Status == CampaignStatus.MinimumReached);
        else if (f.Status != null) { CC(Enum.TryParse<CampaignStatus>(f.Status, out var state) && Enum.IsDefined(state), "invalid_status", "Invalid group state."); q = q.Where(c => c.Status == state); }
        var count = await q.CountAsync(ct);
        var rows = await (from c in q join s in db.Sellers on c.SellerId equals s.Id join v in db.Variants on c.ProductVariantId equals v.Id join p in db.Products on v.ProductId equals p.Id
            orderby c.CreatedAt descending, c.Id select new AdminMvpGroupView { Id = c.Id, SellerId = s.Id, ProductId = p.Id, VariantId = v.Id, LocationId = c.SellerLocationId,
                SellerName = s.BusinessName, ProductName = p.Name, Status = c.Status, UnitPrice = c.FinalUnitPrice ?? c.GroupUnitPrice, MinimumQuantity = c.TargetQuantity,
                CommittedQuantity = c.ReservedQuantity, RemainingQuantity = Math.Max(0, c.TargetQuantity - c.ReservedQuantity),
                OnlineParticipants = db.PaymentOrders.Count(o => o.CampaignId == c.Id && o.CustomerId != null && o.CapturedAtUtc != null && db.Reservations.Any(r => r.Id == o.ReservationId && (r.Status == ReservationStatus.Active || r.Status == ReservationStatus.Completed))),
                WalkInParticipants = db.CounterReceipts.Count(r => r.CampaignId == c.Id && r.Evidence != CounterEvidence.Tentative && db.PaymentOrders.Any(o => o.Id == r.PaymentOrderId && o.CapturedAtUtc != null && db.Reservations.Any(a => a.Id == o.ReservationId && (a.Status == ReservationStatus.Active || a.Status == ReservationStatus.Completed)))),
                TentativeEntries = db.CounterReceipts.Count(r => r.CampaignId == c.Id && r.Evidence == CounterEvidence.Tentative), CreatedAtUtc = c.CreatedAt, ExpiresAtUtc = c.ExpiresAtUtc, FulfillByUtc = c.SellerMvpFulfillByUtc })
            .Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new(rows, page.Page, page.PageSize, count);
    }
    public async Task<object> AdminMvpGroup(Actor actor, Guid id, CancellationToken ct)
    {
        var group = (await AdminMvpGroups(actor, new(GroupId: id), ct)).Items.SingleOrDefault() ?? throw Missing();
        return new { Group = group, Orders = await AdminMvpOrders(actor, new(GroupId: id), ct), Fulfillments = await AdminMvpPickups(actor, new(GroupId: id), ct) };
    }
}
