using GroupBuy.Domain;

namespace GroupBuy.Infrastructure;

// Existing catalog metadata visibility; discovery adds current checkout/resource eligibility.
internal static class PublicCatalog
{
    public static IQueryable<Seller> Sellers(MarketplaceDb db) => db.Sellers.Where(s=>s.TradeType==SellerTradeType.Retailer && s.Status==ResourceStatus.Active && s.VerificationStatus==VerificationStatus.Approved &&
        db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active) && db.Locations.Any(l=>l.SellerId==s.Id && l.IsActive && l.IsPickupEnabled));
    public static IQueryable<Product> Products(MarketplaceDb db) => db.Products.Where(p => p.Status == ResourceStatus.Active
        && db.Categories.Any(c => c.Id == p.CategoryId && c.IsActive && (c.ParentCategoryId==null || db.Categories.Any(parent=>parent.Id==c.ParentCategoryId && parent.IsActive)))
        && db.Sellers.Any(s => s.Id == p.SellerId && s.TradeType == SellerTradeType.Retailer && s.Status == ResourceStatus.Active && s.VerificationStatus == VerificationStatus.Approved && db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active)));
}
