using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private async Task AdminMvpAccess(Actor actor, CancellationToken ct)
    {
        Admin(actor);
        var account = await users.FindByIdAsync(actor.UserId.ToString()) ?? throw Missing();
        CC(account.TwoFactorEnabled && await users.IsInRoleAsync(account, "Admin") &&
            await db.UsersProfile.AnyAsync(u => u.Id == actor.UserId && u.Status == AccountStatus.Active, ct),
            "forbidden", "Active MFA-authorized administrator required.", 403);
    }
    private static PageRequest AdminPage(AdminMvpFilter f)
    {
        var page = new PageRequest(f.Page ?? 1, f.PageSize ?? 20); Page(page);
        _ = Search(f.Search); _ = Search(f.Locality); _ = Search(f.BusinessType); _ = Search(f.Status);
        Status(f.Verification); Status(f.OrderSource);
        CC(f.FromUtc.HasValue == f.UntilUtc.HasValue && (f.FromUtc == null || f.UntilUtc > f.FromUtc && f.UntilUtc - f.FromUtc <= TimeSpan.FromDays(93)),
            "invalid_range", "Supply a positive paired date range of at most 93 days.");
        CC(f.FromUtc == null || f.FromUtc.Value.Offset == TimeSpan.Zero && f.UntilUtc!.Value.Offset == TimeSpan.Zero,
            "invalid_range", "Use UTC date range boundaries.");
        return page;
    }
    private (DateTimeOffset From, DateTimeOffset Until) AdminPeriod(AdminMvpFilter f)
    {
        _ = AdminPage(f); var local = clock.GetUtcNow().ToOffset(TimeSpan.FromMinutes(330));
        var from = f.FromUtc?.ToUniversalTime() ?? new DateTimeOffset(local.Year, local.Month, local.Day, 0, 0, 0, local.Offset).ToUniversalTime();
        return (from, f.UntilUtc?.ToUniversalTime() ?? from.AddDays(1));
    }
    private void AdminChange(Actor actor, string action, Entity entity, string reason, object previous, object current)
        => db.AuditLogs.Add(new AuditLog { ActorUserId = actor.UserId, Action = action, EntityType = entity.GetType().Name,
            EntityId = entity.Id, CorrelationId = actor.CorrelationId, TimestampUtc = clock.GetUtcNow(),
            SafeMetadataJson = JsonSerializer.Serialize(new { reason = CT(reason, 300), previous, current, featureKey = entity is SellerFeature feature ? feature.Key : null }) });

    public async Task<object> AdminMvpCapabilities(Actor actor, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct);
        return new { Enabled = true, Authorization = "Existing Admin role plus verified MFA; no new role hierarchy",
            CommissionPercent = 0, CustomerPlatformFeeMinor = 0, PickupFeeMinor = 0, NewDeliveryEnabled = false,
            PayoutExecutionEnabled = false, SettlementLedgerAvailable = false, AutomaticRenewal = false,
            SellerMode = db.SellerMvpMode, CustomerMode = CustomerMvpMode, ServerTimeUtc = clock.GetUtcNow() };
    }
    public async Task<object> AdminRequestSellerVerification(Actor actor, Guid id, AdminReasonRequest r, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct);
        await CommercialCommand(actor, "admin_verification_request", r.IdempotencyKey, new { id, r }, async () => {
            var seller = await LockSeller(id, ct); var shop = await db.SellerShops.SingleOrDefaultAsync(s => s.SellerId == id, ct) ?? throw Missing(); CV(shop.Version, r.ExpectedVersion);
            CC(seller.Status == ResourceStatus.Active && shop.Publication != ShopPublication.Suspended, "invalid_transition", "Reinstate a suspended shop through the existing reviewed decision first.", 409);
            var before = shop.Publication.ToString(); shop.Publication = ShopPublication.VerificationPending; shop.IsOpen = false; shop.Version++; shop.UpdatedAt = clock.GetUtcNow();
            AdminChange(actor, "AdminVerificationRequested", shop, r.Reason, before, shop.Publication.ToString()); return id;
        }, ct);
        return await AdminSeller(actor, id, ct);
    }
    public async Task<object> AdminCustomerStatus(Actor actor, Guid id, AdminAccountRequest r, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct); CC(Enum.IsDefined(r.Status), "invalid_status", "Invalid account state.");
        await CommercialCommand(actor, "admin_customer_status", r.IdempotencyKey, new { id, r }, async () => {
            await Advisory("admin-customer:" + id, ct);
            var account = await SecurityTokens.LockAccount(db, id, ct); var roles = await users.GetRolesAsync(account);
            CC(id != actor.UserId && roles.Contains("Customer") && !roles.Contains("Admin") && !await db.Sellers.AnyAsync(s => s.OwnerUserId == id, ct),
                "protected_account", "Use the appropriate seller or administrator security policy for this account.", 403);
            var row = await db.UsersProfile.SingleOrDefaultAsync(u => u.Id == id, ct) ?? throw Missing(); await db.Entry(row).ReloadAsync(ct); CV(account.TokenVersion, r.ExpectedVersion);
            var before = row.Status.ToString(); row.Status = r.Status; row.UpdatedAt = clock.GetUtcNow();
            account.TokenVersion++; SecurityTokens.Check(await users.UpdateAsync(account));
            AdminChange(actor, "AdminCustomerStatusChanged", row, r.Reason, before, row.Status.ToString()); return id;
        }, ct);
        return await AdminMvpCustomer(actor, id, ct);
    }
    public async Task<object> AdminModerateProduct(Actor actor, Guid id, AdminProductModerationRequest r, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct);
        await CommercialCommand(actor, "admin_product_moderate", r.IdempotencyKey, new { id, r }, async () => {
            var sellerId = await db.Products.Where(p => p.Id == id).Select(p => (Guid?)p.SellerId).SingleOrDefaultAsync(ct) ?? throw Missing(); await LockSeller(sellerId, ct);
            var row = await db.Products.SingleAsync(p => p.Id == id, ct); await db.Entry(row).ReloadAsync(ct); CV(row.AdminModerationVersion, r.ExpectedVersion);
            var before = row.AdminSaleBlocked; row.AdminSaleBlocked = r.Blocked; row.AdminModerationVersion++; row.AdminModerationReason = CT(r.Reason, 300);
            row.AdminModeratedAtUtc = clock.GetUtcNow(); row.AdminModeratedByUserId = actor.UserId; row.UpdatedAt = clock.GetUtcNow();
            AdminChange(actor, "AdminProductModerated", row, r.Reason, before, row.AdminSaleBlocked); return id;
        }, ct);
        return await AdminMvpProduct(actor, id, ct);
    }
    public async Task<object> AdminCategoryVisibility(Actor actor, Guid id, AdminCategoryVisibilityRequest r, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct);
        await CommercialCommand(actor, "admin_category_visibility", r.IdempotencyKey, new { id, r }, async () => {
            await Advisory("admin-category:" + id, ct); var row = await db.Categories.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw Missing();
            await db.Entry(row).ReloadAsync(ct); CV(row.AdminVisibilityVersion, r.ExpectedVersion);
            var before = row.IsActive; row.IsActive = r.Active; row.AdminVisibilityVersion++; AdminChange(actor, "AdminCategoryVisibilityChanged", row, r.Reason, before, row.IsActive); return id;
        }, ct);
        return await db.Categories.Where(c => c.Id == id).Select(c => new AdminCategoryResponse(c.Id, c.ParentCategoryId, c.Name, c.Slug, c.IsActive, c.SortOrder) { Version = c.AdminVisibilityVersion }).SingleAsync(ct);
    }
    public async Task<object> AdminMvpFeature(Actor actor, string key, SellerFeatureRequest r, CancellationToken ct)
    {
        await AdminMvpAccess(actor, ct);
        CC(!r.Enabled || !SellerMvpVisibility.AdvancedFeatures.Contains(key), "phase1_feature_unavailable", "New advanced commercial and delivery initiation is unavailable in Phase1.", 409);
        return await SetSellerMvpFeature(actor, key, r, ct);
    }
}
