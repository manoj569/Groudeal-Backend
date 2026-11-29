using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed record InstantOfferResponse(Guid VariantId, decimal? UnitPrice, decimal AvailableQuantity, bool CheckoutEnabled);

public sealed partial class Marketplace
{
    public async Task<InstantOfferResponse> SetInstantPrice(Actor actor, Guid id, decimal? price, CancellationToken ct)
    {
        Require(price is null || (price > 0 && price <= 1000000 && decimal.Round(price.Value, 2) == price.Value), "Invalid instant unit price.", 400);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var seller = await OwnedSeller(actor, ct);
        seller = await LockSeller(seller.Id, ct);
        Require(Eligible(seller), "Approved retailer required.", 403);
        var variant = await db.Variants.SingleOrDefaultAsync(v => v.Id == id && v.SellerId == seller.Id && v.IsActive && PublicProducts.Any(p => p.Id == v.ProductId), ct) ?? throw Missing();
        Require(await PhysicalVariant(id, ct), "Instant pricing requires a physical product.", 400);
        variant.InstantUnitPrice = price;
        Audit(actor, "InstantPriceUpdated", variant);
        await db.SaveChangesAsync(ct);
        var result = new InstantOfferResponse(id, price, Math.Max(0, await FreeInventory(id, ct)), false);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<InstantOfferResponse> InstantOffer(Guid id, CancellationToken ct)
    {
        var variant = await db.Variants.AsNoTracking().SingleOrDefaultAsync(v => v.Id == id && v.IsActive && PublicProducts.Any(p => p.Id == v.ProductId && p.ProductType == ProductType.Physical && db.Sellers.Any(s => s.Id == p.SellerId && db.UsersProfile.Any(u => u.Id == s.OwnerUserId && u.Status == AccountStatus.Active)) && db.Locations.Any(l => l.SellerId == p.SellerId && l.IsActive && l.IsPickupEnabled)), ct) ?? throw Missing();
        return new(id, variant.InstantUnitPrice, variant.InstantUnitPrice is null ? 0 : Math.Max(0, await FreeInventory(id, ct)), false);
    }
}
