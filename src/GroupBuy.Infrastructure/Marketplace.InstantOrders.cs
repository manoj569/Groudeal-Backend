using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace : IInstantOrders
{
    private Task<decimal> InstantCommitted(Guid variant, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return db.InstantOrders.Where(o => o.ProductVariantId == variant &&
            ((o.Status == InstantOrderStatus.PendingPayment && o.ExpiresAtUtc > now) ||
             o.Status == InstantOrderStatus.Paid || o.Status == InstantOrderStatus.ReadyForPickup)).SumAsync(o => o.Quantity, ct);
    }

    private InstantOrderResponse InstantDto(InstantOrder o) => new(o.Id, o.CustomerId, o.SellerId,
        o.ProductVariantId, o.SellerLocationId, o.Quantity, o.UnitPriceSnapshot, o.TotalAmount,
        o.Currency, o.Status == InstantOrderStatus.PendingPayment && o.ExpiresAtUtc <= clock.GetUtcNow()
            ? InstantOrderStatus.Expired : o.Status, o.CreatedAt, o.ExpiresAtUtc, o.PaidAtUtc)
        {
            SourceKind = o.SourceKind, CommercialDemandId = o.CommercialDemandId,
            RequiredAtUtc = o.RequiredAtUtc, PreparationStartedAtUtc = o.PreparationStartedAtUtc,
            ReadyAtUtc = o.ReadyAtUtc, CompletedAtUtc = o.CompletedAtUtc, CancelledAtUtc = o.CancelledAtUtc,
            CanCancel = o.Status == InstantOrderStatus.PendingPayment && o.PaidAtUtc == null && o.ExpiresAtUtc > clock.GetUtcNow(),
            CanRequestPickupPass = o.Status == InstantOrderStatus.ReadyForPickup && o.PaidAtUtc != null &&
                (o.PickupLockedUntilUtc == null || o.PickupLockedUntilUtc <= clock.GetUtcNow()) &&
                (o.PickupIssuedAtUtc == null || o.PickupIssuedAtUtc <= clock.GetUtcNow().AddMinutes(-1)),
            PassRequestAvailableAtUtc = o.PickupLockedUntilUtc == null || o.PickupIssuedAtUtc?.AddMinutes(1) > o.PickupLockedUntilUtc
                ? o.PickupIssuedAtUtc?.AddMinutes(1) : o.PickupLockedUntilUtc
        };

    public async Task<InstantOrderResponse> CreateInstantOrder(Actor actor, CreateInstantOrderRequest request, CancellationToken ct)
    {
        Require(config.GetValue<bool>("Commerce:InstantCheckoutEnabled"), "Instant checkout is not enabled.", 503);
        if (CustomerMvpMode)
        {
            RequireCustomerMvp();
            CheckoutRequire(config.GetValue<bool>("PhonePe:Enabled") && config.GetValue<bool>("PhonePe:CheckoutEnabled"), "payments_unavailable", "Online checkout is currently unavailable.", 503);
            CheckoutRequire(request.ExpectedUnitPriceMinor != null && request.ExpectedPolicyVersion != null, "price_acceptance_required", "Review and accept the current price and listing terms.", 409);
        }
        Require(!string.IsNullOrWhiteSpace(request.IdempotencyKey) && request.IdempotencyKey.Length <= 100, "Invalid idempotency key.", 400);
        Require(await db.UsersProfile.AnyAsync(u => u.Id == actor.UserId && u.Status == AccountStatus.Active, ct), "Active customer required.", 403);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Serialize retries for the same customer even when requests target different sellers.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({actor.UserId.ToString()}, 0))", ct);
        var existing = await db.InstantOrders.AsNoTracking().SingleOrDefaultAsync(o => o.CustomerId == actor.UserId && o.IdempotencyKey == request.IdempotencyKey, ct);
        if (existing is not null)
        {
            Require(existing.SourceKind == DirectOrderSource.InstantBuy && existing.ProductVariantId == request.ProductVariantId && existing.SellerLocationId == request.SellerLocationId && existing.Quantity == request.Quantity, "Idempotency key already used for another request.");
            Require(request.ExpectedUnitPriceMinor == null || request.ExpectedUnitPriceMinor == TierPricing.Minor(existing.UnitPriceSnapshot), "Idempotency key already used for a different price.");
            await tx.CommitAsync(ct);
            return InstantDto(existing);
        }
        var sellerId = await db.Variants.Where(v => v.Id == request.ProductVariantId).Select(v => (Guid?)v.SellerId).SingleOrDefaultAsync(ct) ?? throw Missing();
        var seller = await LockSeller(sellerId, ct);
        await MvpNewSales(seller,"Instant",ct);await MvpQuantity(request.ProductVariantId,request.Quantity,ct);
        await MvpRequireFeature("Pickup",ct);
        Require(Eligible(seller) && await db.UsersProfile.AnyAsync(u => u.Id == seller.OwnerUserId && u.Status == AccountStatus.Active, ct), "Seller unavailable.");
        var variant = await db.Variants.AsNoTracking().SingleOrDefaultAsync(v => v.Id == request.ProductVariantId && v.SellerId == sellerId && v.IsActive && PublicProducts.Any(p => p.Id == v.ProductId && p.ProductType == ProductType.Physical), ct) ?? throw Missing();
        Require(await db.Locations.AnyAsync(l => l.Id == request.SellerLocationId && l.SellerId == sellerId && l.IsActive && l.IsPickupEnabled, ct), "Pickup location unavailable.", 400);
        CheckoutRules.ValidateQuantity(request.Quantity, 0.001m, 1000000m, variant.UnitOfMeasure);
        Require(variant.InstantUnitPrice is > 0, "Instant offer unavailable.");
        var currentPolicy = db.SellerMvpMode ? await db.SellerVariantPolicies.AsNoTracking().SingleOrDefaultAsync(p => p.VariantId == variant.Id, ct) : null;
        CheckoutRequire(request.ExpectedUnitPriceMinor == null || request.ExpectedUnitPriceMinor == TierPricing.Minor(variant.InstantUnitPrice!.Value), "stale_price", "The price changed. Review a new checkout preview.", 409);
        CheckoutRequire(request.ExpectedPolicyVersion == null || request.ExpectedPolicyVersion == currentPolicy?.Version, "stale_listing_terms", "The listing changed. Review a new checkout preview.", 409);
        Require(await FreeInventory(variant.Id, ct) >= request.Quantity, "Insufficient available stock.");
        var now = clock.GetUtcNow();
        var price = variant.InstantUnitPrice!.Value;
        var total = decimal.Round(price * request.Quantity, 2, MidpointRounding.AwayFromZero);
        Require(total > 0, "Order amount too small.", 400);
        var order = new InstantOrder { CustomerId = actor.UserId, SellerId = sellerId,
            ProductVariantId = variant.Id, SellerLocationId = request.SellerLocationId,
            Quantity = request.Quantity, UnitPriceSnapshot = price, TotalAmount = total,
            IdempotencyKey = request.IdempotencyKey, CreatedAt = now, UpdatedAt = now,
            ExpiresAtUtc = now.AddMinutes(10) };
        if(db.SellerMvpMode && await MvpEntitlementEnd(sellerId,ct) is {} entitlementEnd && entitlementEnd<order.ExpiresAtUtc)order.ExpiresAtUtc=entitlementEnd;
        db.InstantOrders.Add(order);
        Audit(actor, "InstantOrderHeld", order);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return InstantDto(order);
    }

    public async Task<InstantOrderResponse> GetInstantOrder(Actor actor, Guid id, CancellationToken ct)
    {
        var order = await db.InstantOrders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id && o.CustomerId == actor.UserId, ct) ?? throw Missing();
        return (await InstantDisplays([order], ct)).Single();
    }

    private async Task<IReadOnlyList<InstantOrderResponse>> InstantDisplays(IReadOnlyList<InstantOrder> orders, CancellationToken ct)
    {
        var ids = orders.Select(o => o.Id).ToArray();
        var displays = await (from o in db.InstantOrders.AsNoTracking()
            join v in db.Variants on o.ProductVariantId equals v.Id
            join p in db.Products on v.ProductId equals p.Id
            join s in db.Sellers on o.SellerId equals s.Id
            join l in db.Locations on o.SellerLocationId equals l.Id
            where ids.Contains(o.Id)
            select new { o.Id, Display = new InstantOrderDisplay(p.Name, v.VariantName, v.UnitOfMeasure,
                v.UnitQuantity, s.BusinessName, new PickupResponse(l.Id, l.AddressLine1, l.AddressLine2, l.Area, l.City, l.State, l.PostalCode)) })
            .ToDictionaryAsync(x => x.Id, x => x.Display, ct);
        foreach (var order in orders.Where(x => x.SourceKind == DirectOrderSource.Demand))
        {
            var revision = await db.CommercialQuoteRevisions.AsNoTracking().SingleAsync(x => x.Id == order.QuotationRevisionId, ct);
            var t = CR<CommercialTerms>(revision.TermsJson);
            displays[order.Id] = new(t.Product.Description, t.Product.VariantName, t.Unit, t.UnitQuantity, t.Seller.DisplayName, t.SellerLocation);
        }
        return orders.Select(o => InstantDto(o) with { Display = displays.GetValueOrDefault(o.Id) }).ToArray();
    }

    public async Task<PageResponse<InstantOrderResponse>> MyInstantOrders(Actor actor, PageRequest page, CancellationToken ct, InstantOrderStatus? status = null)
    {
        Page(page);
        var q = db.InstantOrders.AsNoTracking().Where(o => o.CustomerId == actor.UserId && o.SourceKind == DirectOrderSource.InstantBuy);
        if (status != null)
        {
            Require(Enum.IsDefined(status.Value), "Invalid order status.", 400);
            var now = clock.GetUtcNow();
            q = status == InstantOrderStatus.Expired
                ? q.Where(o => o.Status == InstantOrderStatus.Expired || o.Status == InstantOrderStatus.PendingPayment && o.ExpiresAtUtc <= now)
                : status == InstantOrderStatus.PendingPayment
                    ? q.Where(o => o.Status == InstantOrderStatus.PendingPayment && o.ExpiresAtUtc > now)
                    : q.Where(o => o.Status == status);
        }
        var items = await q.OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        return new(await InstantDisplays(items, ct), page.Page, page.PageSize, await q.CountAsync(ct));
    }

    public async Task<InstantOrderResponse> CancelInstantOrder(Actor actor, Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var sellerId = await db.InstantOrders.Where(o => o.Id == id && o.CustomerId == actor.UserId).Select(o => (Guid?)o.SellerId).SingleOrDefaultAsync(ct) ?? throw Missing();
        await LockSeller(sellerId, ct);
        var order = await db.InstantOrders.SingleAsync(o => o.Id == id && o.CustomerId == actor.UserId, ct);
        await db.Entry(order).ReloadAsync(ct);
        await CancelInstantOrderLocked(actor, order, ct);
        await tx.CommitAsync(ct);
        return InstantDto(order);
    }

    private async Task CancelInstantOrderLocked(Actor actor, InstantOrder order, CancellationToken ct)
    {
        Require(order.PaidAtUtc == null, "Paid order cancellation requires support review.");
        if (order.Status == InstantOrderStatus.PendingPayment)
        {
            var now = clock.GetUtcNow();
            order.Status = order.ExpiresAtUtc <= now ? InstantOrderStatus.Expired : InstantOrderStatus.Cancelled;
            if (order.Status == InstantOrderStatus.Cancelled) order.CancelledAtUtc = now;
            order.UpdatedAt = now;
            Audit(actor, "InstantOrderHoldReleased", order);
            if (order.Status == InstantOrderStatus.Cancelled) Notify(order.CustomerId, NotificationType.InstantOrderCancelled, order.Id);
            await db.SaveChangesAsync(ct);
        }
        else Require(order.Status is InstantOrderStatus.Cancelled or InstantOrderStatus.Expired, "Order cannot be cancelled through this endpoint.");
    }
}
