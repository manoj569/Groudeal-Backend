using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

internal sealed class InstantRow
{
    public Guid ProductId {get;init;} public Guid VariantId {get;init;} public Guid CategoryId {get;init;}
    public string Name {get;init;}="";public string Description {get;init;}="";public string VariantName {get;init;}="";
    public UnitOfMeasure Unit {get;init;} public decimal UnitQuantity {get;init;}
    public Guid SellerId {get;init;} public string SellerName {get;init;}="";public Guid SellerLocationId {get;init;}
    public decimal UnitPrice {get;init;} public decimal AvailableQuantity {get;init;} public bool InStock {get;init;} public bool CheckoutEnabled {get;init;}
    public InstantProduct ToDto(string? image) => new(ProductId,VariantId,CategoryId,Name,Description,VariantName,Unit,UnitQuantity,
        SellerId,SellerName,SellerLocationId,UnitPrice,"INR",AvailableQuantity,InStock,true,true,InStock,CheckoutEnabled,image);
}

public sealed partial class DiscoveryQueries
{
    internal bool ImagesEnabled => !VerificationOnly && config.GetValue<bool>("Media:Enabled");
    internal async Task<IReadOnlyList<DiscoveryCategory>> CategoryImages(IReadOnlyList<DiscoveryCategory> rows,CancellationToken ct)
    {
        if(!ImagesEnabled)return rows;
        var ids=rows.Select(c=>c.Id).ToArray();
        var images=await db.CatalogImages.AsNoTracking().Where(m=>m.IsActive && m.CategoryId!=null && ids.Contains(m.CategoryId.Value)).Select(m=>new {m.CategoryId,m.Id}).ToListAsync(ct);
        return rows.Select(c=>c with {ImageUrl=images.Where(m=>m.CategoryId==c.Id).Select(m=>$"/api/v1/media/{m.Id:D}").SingleOrDefault()}).ToArray();
    }
    internal async Task<Dictionary<Guid,string>> ProductImages(Guid[] ids,CancellationToken ct)
    {
        if(!ImagesEnabled || ids.Length==0)return new();
        var rows=await db.CatalogImages.AsNoTracking().Where(m=>m.IsActive && m.ProductId!=null && ids.Contains(m.ProductId.Value))
            .OrderBy(m=>m.SortOrder).ThenBy(m=>m.Id).Select(m=>new {m.ProductId,m.Id}).ToListAsync(ct);
        return rows.GroupBy(m=>m.ProductId!.Value).ToDictionary(g=>g.Key,g=>$"/api/v1/media/{g.First().Id:D}");
    }
    internal IQueryable<Seller> Sellers(DiscoveryLocation location,Guid? category,string? match=null)
    {
        var codes=areas.PostalCodes(location);var products=Products(location,category);
        return PublicCatalog.Sellers(db).AsNoTracking().Where(s=>location.Supported &&
            db.Locations.Any(l=>l.SellerId==s.Id && l.IsActive && l.IsPickupEnabled && codes.Contains(l.PostalCode)) &&
            (category==null || products.Any(p=>p.SellerId==s.Id)) && (match==null || s.BusinessName.ToLower().Contains(match)));
    }
    internal IQueryable<InstantRow> InstantRows(DiscoveryLocation location,DiscoveryFilter filter,string? match)
    {
        var now=clock.GetUtcNow();var codes=areas.PostalCodes(location);
        var checkout=config.GetValue<bool>("Commerce:InstantCheckoutEnabled") && !VerificationOnly;
        var variants=db.Variants.AsNoTracking();
        if(db.SellerMvpMode)variants=variants.Where(v=>db.SellerVariantPolicies.Any(p=>p.VariantId==v.Id && p.Publication==SellerProductPublication.Published && (p.ExpiresAtUtc==null || p.ExpiresAtUtc>now)));
        return from p in Products(location,filter.CategoryId)
               join v in variants on p.Id equals v.ProductId
               join s in db.Sellers.AsNoTracking() on p.SellerId equals s.Id
               join stock in InventoryAvailability.Rows(db,now) on v.Id equals stock.VariantId
               where p.ProductType==ProductType.Physical && v.IsActive && v.SellerId==s.Id && v.InstantUnitPrice>0 &&
                   (filter.SellerId==null || s.Id==filter.SellerId) && (match==null || p.Name.ToLower().Contains(match) || v.VariantName.ToLower().Contains(match)) &&
                   (filter.MinPrice==null || v.InstantUnitPrice>=filter.MinPrice) && (filter.MaxPrice==null || v.InstantUnitPrice<=filter.MaxPrice) &&
                   (!filter.InStockOnly || stock.Quantity>0)
               select new InstantRow { ProductId=p.Id,VariantId=v.Id,CategoryId=p.CategoryId,Name=p.Name,Description=p.Description,
                   VariantName=v.VariantName,Unit=v.UnitOfMeasure,UnitQuantity=v.UnitQuantity,SellerId=s.Id,SellerName=s.BusinessName,
                   SellerLocationId=db.Locations.Where(l=>l.SellerId==s.Id && l.IsActive && l.IsPickupEnabled && codes.Contains(l.PostalCode)).OrderBy(l=>l.Id).Select(l=>l.Id).First(),
                   UnitPrice=v.InstantUnitPrice!.Value,AvailableQuantity=stock.Quantity>0?stock.Quantity:0,InStock=stock.Quantity>0,CheckoutEnabled=checkout };
    }
}

public sealed partial class DiscoveryService
{
    private static string? CatalogFilter(DiscoveryFilter filter)
    {
        if(filter.MinPrice is < 0 or > 10000000 || filter.MaxPrice is < 0 or > 10000000 || filter.MinPrice>filter.MaxPrice ||
            filter.MinPrice is {} min && decimal.Round(min,2)!=min || filter.MaxPrice is {} max && decimal.Round(max,2)!=max)
            throw new BusinessException(400,"invalid_price_filter","Use prices between 0 and 10000000, at most two decimals, with minPrice <= maxPrice.");
        if(filter.Sort is not (null or "name" or "new" or "trending" or "near-you" or "price-asc" or "price-desc" or "ending-soon"))
            throw new BusinessException(400,"invalid_sort","Unsupported discovery sort.");
        return filter.Search==null?null:DiscoveryInput.Query(filter.Search).ToLowerInvariant();
    }
    public async Task<PageResponse<InstantProduct>> InstantProducts(DiscoveryFilter filter,PageRequest page,CancellationToken ct)
    {
        Page(page);var match=CatalogFilter(filter);var location=areas.Resolve(filter);
        if(queries.VerificationOnly) throw new BusinessException(503,"verification_feature_unavailable","Instant discovery requires schema and permissions unavailable in restricted verification.");
        var q=queries.InstantRows(location,filter,match);var total=await q.CountAsync(ct);
        var ordered=filter.Sort switch {
            "price-asc"=>q.OrderBy(r=>r.UnitPrice).ThenBy(r=>r.VariantId),
            "price-desc"=>q.OrderByDescending(r=>r.UnitPrice).ThenBy(r=>r.VariantId),
            _=>q.OrderBy(r=>r.Name).ThenBy(r=>r.VariantId) };
        var rows=await ordered.Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        var images=await queries.ProductImages(rows.Select(r=>r.ProductId).Distinct().ToArray(),ct);
        return new(rows.Select(r=>r.ToDto(images.GetValueOrDefault(r.ProductId))).ToArray(),page.Page,page.PageSize,total);
    }
    public async Task<PageResponse<LocalSeller>> LocalSellers(DiscoveryFilter filter,PageRequest page,CancellationToken ct)
    {
        Page(page);var match=CatalogFilter(filter);var location=areas.Resolve(filter);
        if(queries.VerificationOnly) throw new BusinessException(503,"verification_feature_unavailable","Local seller discovery is unavailable in restricted verification.");
        if(filter.Sort is not (null or "name")) throw new BusinessException(400,"invalid_sort","Seller discovery supports name sorting.");
        var q=queries.Sellers(location,filter.CategoryId,match).Where(s=>filter.SellerId==null || s.Id==filter.SellerId);
        var total=await q.CountAsync(ct);
        var rows=await q.OrderBy(s=>s.BusinessName).ThenBy(s=>s.Id).Skip(page.Offset).Take(page.PageSize)
            .Select(s=>new {s.Id,s.BusinessName,s.Description,s.VerificationStatus,s.TradeType,s.SellerType}).ToListAsync(ct);
        var ids=rows.Select(s=>s.Id).ToArray();var codes=areas.PostalCodes(location);
        var locations=await db.Locations.AsNoTracking().Where(l=>ids.Contains(l.SellerId) && l.IsActive && l.IsPickupEnabled && codes.Contains(l.PostalCode))
            .OrderBy(l=>l.Id).Select(l=>new {l.SellerId,Location=new PickupResponse(l.Id,l.AddressLine1,l.AddressLine2,l.Area,l.City,l.State,l.PostalCode)}).ToListAsync(ct);
        var cats=await queries.Products(location,null).Where(p=>ids.Contains(p.SellerId)).Select(p=>new {p.SellerId,p.CategoryId}).Distinct().ToListAsync(ct);
        var images=queries.ImagesEnabled ? await db.CatalogImages.AsNoTracking().Where(m=>m.IsActive && m.SellerId!=null && ids.Contains(m.SellerId.Value) && (m.Kind=="logo" || m.Kind=="banner"))
            .Select(m=>new {m.SellerId,m.Kind,m.Id}).ToListAsync(ct) : null;
        return new(rows.Select(s=>new LocalSeller(s.Id,s.BusinessName,s.Description,s.VerificationStatus,s.TradeType,$"/store/{s.Id:D}",
            locations.Where(l=>l.SellerId==s.Id).Select(l=>l.Location).ToArray(),cats.Where(c=>c.SellerId==s.Id).Select(c=>c.CategoryId).Order().ToArray(),
            images?.Where(m=>m.SellerId==s.Id && m.Kind=="logo").Select(m=>$"/api/v1/media/{m.Id:D}").FirstOrDefault(),
            images?.Where(m=>m.SellerId==s.Id && m.Kind=="banner").Select(m=>$"/api/v1/media/{m.Id:D}").FirstOrDefault(),s.SellerType)).ToArray(),page.Page,page.PageSize,total);
    }
}
