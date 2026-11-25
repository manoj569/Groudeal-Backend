using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed class SellerCommerceService(MarketplaceDb db, IConfiguration config) : ISellerCommerce
{
    private static BusinessException Missing() => new(404, "not_found", "Seller not found.");
    private decimal Rate(string key, decimal fallback)
    {
        var rate = config.GetValue<decimal?>("Commerce:Commission:" + key) ?? fallback;
        if (rate < 0 || rate > 100) throw new InvalidOperationException("Invalid commerce commission configuration.");
        return rate;
    }
    public async Task<SellerCommerceOverview> Overview(Actor actor, CancellationToken ct)
    {
        if (actor.IsAdmin || !await db.UsersProfile.AnyAsync(x => x.Id == actor.UserId && x.Status == AccountStatus.Active, ct))
            throw new BusinessException(403, "forbidden", "An active seller account is required.");
        var seller = await db.Sellers.AsNoTracking().SingleOrDefaultAsync(x => x.OwnerUserId == actor.UserId, ct) ?? throw Missing();
        var visible = seller.TradeType == SellerTradeType.Retailer && seller.Status == ResourceStatus.Active && seller.VerificationStatus == VerificationStatus.Approved;
        return new(seller.Id, seller.VerificationStatus, seller.Status, seller.TradeType == SellerTradeType.Retailer ? "Retail" : "Wholesale", false,
            visible ? $"/store/{seller.Id:D}" : null,
            Rate("RetailInstant", 2m), Rate("RetailGroup", 3m), Rate("WholesaleInstant", 0.5m), Rate("WholesaleGroup", 1m));
    }
    public async Task<SellerStorefront> Storefront(Guid sellerId, PageRequest page, CancellationToken ct)
    {
        if (page.Page < 1 || page.Page > 100000 || page.PageSize < 1 || page.PageSize > 100)
            throw new BusinessException(400, "invalid_page", "Invalid pagination.");
        var seller = await db.Sellers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sellerId && x.TradeType == SellerTradeType.Retailer && x.Status == ResourceStatus.Active && x.VerificationStatus == VerificationStatus.Approved, ct) ?? throw Missing();
        var locations = await db.Locations.AsNoTracking().Where(x => x.SellerId == sellerId && x.IsActive && x.IsPickupEnabled).OrderBy(x => x.Id)
            .Select(x => new StorefrontLocation(x.Id, x.AddressLine1, x.AddressLine2, x.Area, x.City, x.State, x.PostalCode, x.IsPickupEnabled)).ToListAsync(ct);
        var query = PublicCatalog.Products(db).AsNoTracking().Where(x => x.SellerId == sellerId && db.Variants.Any(v => v.ProductId == x.Id && v.SellerId == sellerId && v.IsActive));
        var total = await query.CountAsync(ct);
        var products = await query.OrderBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        var ids = products.Select(x => x.Id).ToArray();
        var variants = await db.Variants.AsNoTracking().Where(x => x.SellerId == sellerId && x.IsActive && ids.Contains(x.ProductId)).OrderBy(x => x.Id).ToListAsync(ct);
        var items = products.Select(p => new StorefrontProduct(p.Id, p.Name, p.Description, variants.Where(v => v.ProductId == p.Id).Select(v => new VariantResponse(v.Id, v.SKU, v.VariantName, v.UnitOfMeasure, v.UnitQuantity, v.AttributesJson)).ToArray())).ToArray();
        return new(seller.Id, seller.BusinessName, seller.Description, locations, new(items, page.Page, page.PageSize, total));
    }
}
