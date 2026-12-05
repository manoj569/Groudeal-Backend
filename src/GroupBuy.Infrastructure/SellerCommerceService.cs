using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed class SellerCommerceService(MarketplaceDb db, DiscoveryAreas areas, DiscoveryQueries queries, IDiscovery discovery) : ISellerCommerce
{
    private static BusinessException Missing() => new(404, "not_found", "Seller not found.");
    public async Task<SellerCommerceOverview> Overview(Actor actor, CancellationToken ct)
    {
        if (actor.IsAdmin || !await db.UsersProfile.AnyAsync(x => x.Id == actor.UserId && x.Status == AccountStatus.Active, ct))
            throw new BusinessException(403, "forbidden", "An active seller account is required.");
        var seller = await db.Sellers.AsNoTracking().SingleOrDefaultAsync(x => x.OwnerUserId == actor.UserId, ct) ?? throw Missing();
        var visible = await SellerMvpVisibility.AcquirableSellers(db).AnyAsync(s=>s.Id==seller.Id,ct);
        return new(seller.Id, seller.VerificationStatus, seller.Status, seller.TradeType == SellerTradeType.Retailer ? "Retail" : "Wholesale", false,
            visible ? $"/store/{seller.Id:D}" : null,
            MvpCommercialPolicy.CommissionPercent, MvpCommercialPolicy.CommissionPercent,
            MvpCommercialPolicy.CommissionPercent, MvpCommercialPolicy.CommissionPercent);
    }
    public async Task<SellerStorefront> Storefront(Guid sellerId, PageRequest page, CancellationToken ct, DiscoveryFilter? filter = null)
    {
        if (page.Page < 1 || page.Page > 100000 || page.PageSize < 1 || page.PageSize > 100)
            throw new BusinessException(400, "invalid_page", "Invalid pagination.");
        filter=(filter??new()) with {SellerId=sellerId};var location=areas.Resolve(filter);
        var seller = (await discovery.LocalSellers(filter with {Search=null,Sort=null},new(1,1),ct)).Items.SingleOrDefault() ?? throw Missing();
        var locations=seller.PickupLocations.Select(x=>new StorefrontLocation(x.Id,x.AddressLine1,x.AddressLine2,x.Area,x.City,x.State,x.PostalCode,true)).ToArray();
        var query = queries.Products(location,filter.CategoryId).Where(x => x.SellerId == sellerId);
        if(filter.Search!=null) {var match=DiscoveryInput.Query(filter.Search).ToLowerInvariant();query=query.Where(p=>p.Name.ToLower().Contains(match));}
        var total = await query.CountAsync(ct);
        var products = await query.OrderBy(x => x.Name).ThenBy(x=>x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        var ids = products.Select(x => x.Id).ToArray();
        var variantQuery=db.Variants.AsNoTracking().Where(x=>x.SellerId==sellerId && x.IsActive && ids.Contains(x.ProductId));
        if(db.SellerMvpMode){var now=db.SellerMvpNow;variantQuery=variantQuery.Where(v=>db.SellerVariantPolicies.Any(p=>p.VariantId==v.Id && p.Publication==SellerProductPublication.Published && (p.ExpiresAtUtc==null || p.ExpiresAtUtc>now)));}
        var variants = await variantQuery.OrderBy(x => x.Id).ToListAsync(ct);
        var images=await queries.ProductImages(ids,ct);
        var items = products.Select(p => new StorefrontProduct(p.Id, p.Name, p.Description, variants.Where(v => v.ProductId == p.Id).Select(v => new VariantResponse(v.Id, v.SKU, v.VariantName, v.UnitOfMeasure, v.UnitQuantity, v.AttributesJson)).ToArray(),images.GetValueOrDefault(p.Id))).ToArray();
        var categoryIds=await queries.Products(location,null).Where(p=>p.SellerId==sellerId).Select(p=>p.CategoryId).Distinct().ToArrayAsync(ct);
        var categories=await db.Categories.AsNoTracking().Where(c=>categoryIds.Contains(c.Id)).OrderBy(c=>c.SortOrder).ThenBy(c=>c.Id)
            .Select(c=>new DiscoveryCategory {Id=c.Id,Name=c.Name,Slug=c.Slug,ParentCategoryId=c.ParentCategoryId,Description=c.Description,SortOrder=c.SortOrder,IsDiscoverable=true}).ToListAsync(ct);
        return new(seller.Id, seller.BusinessName, seller.Description, locations, new(items, page.Page, page.PageSize, total),seller.VerificationStatus,seller.LogoUrl,seller.BannerUrl,
            await discovery.InstantProducts(filter,page,ct),await discovery.Deals("new",filter,page,ct),await queries.CategoryImages(categories,ct));
    }
}
