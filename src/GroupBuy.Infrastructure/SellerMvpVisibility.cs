using GroupBuy.Domain;

namespace GroupBuy.Infrastructure;

public static class SellerMvpVisibility
{
    public static readonly string[] CoreFeatures=["Registration","Activation","Trials","PublicSelling","Listing","Instant","Groups","Bulk","WalkIn","OfflineSales","Pickup","Orders","Sharing","Summary","Support"];
    public static readonly string[] AdvancedFeatures=["Demand","Community","CommercialQuotes","AdvancedTiers","Capacity","Monitoring","SellerDelivery","GroudealDelivery"];
    public static IQueryable<Seller> AcquirableSellers(MarketplaceDb db)
    {
        if(!db.SellerMvpMode)return db.Sellers.Where(s=>s.TradeType==SellerTradeType.Retailer && s.Status==ResourceStatus.Active && s.VerificationStatus==VerificationStatus.Approved && db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active));
        var now=db.SellerMvpNow;var mode=db.SellerMvpMode;
        return db.Sellers.Where(s=>(!mode && s.TradeType==SellerTradeType.Retailer || mode) && s.Status==ResourceStatus.Active && s.VerificationStatus==VerificationStatus.Approved &&
            db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active) && (!mode ||
                !db.SellerFeatures.Any(f=>(f.Key=="PublicSelling" || f.Key=="Activation") && !f.Enabled) &&
                db.SellerShops.Any(sh=>sh.SellerId==s.Id && sh.Publication==ShopPublication.Approved && sh.IsOpen && sh.OpenFromUtc<=now && sh.OpenUntilUtc>now) &&
                db.SellerActivations.Any(a=>a.SellerId==s.Id && a.State==SellerActivationState.Active && a.StartsAtUtc<=now && a.EndsAtUtc>now)));
    }
    public static IQueryable<Product> AcquirableProducts(MarketplaceDb db)
    {
        if(!db.SellerMvpMode)return PublicCatalog.Products(db);
        var now=db.SellerMvpNow;var mode=db.SellerMvpMode;var sellers=AcquirableSellers(db);
        return PublicCatalog.Products(db).Where(p=>sellers.Any(s=>s.Id==p.SellerId) && (!mode ||
            !db.SellerFeatures.Any(f=>f.Key=="Listing" && !f.Enabled) && db.SellerVariantPolicies.Any(v=>v.SellerId==p.SellerId && v.Publication==SellerProductPublication.Published &&
                (v.ExpiresAtUtc==null || v.ExpiresAtUtc>now) && db.Variants.Any(sku=>sku.Id==v.VariantId && sku.ProductId==p.Id && sku.IsActive))));
    }
}
