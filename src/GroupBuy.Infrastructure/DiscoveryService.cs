using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class DiscoveryService(MarketplaceDb db, DiscoveryAreas areas, DiscoveryQueries queries, TimeProvider clock) : IDiscovery
{
    private const int Preview = 6;
    private static void Page(PageRequest page) => Validate.With(page, new PageValidator());
    public DiscoveryLocation ServiceArea(DiscoveryFilter filter) => areas.Resolve(filter);

    private async Task<PageResponse<DealCard>> Deals(string sort, DiscoveryLocation location, DiscoveryFilter filter, PageRequest page, string? query, CancellationToken ct)
    {
        Page(page); var match=CatalogFilter(filter); query ??= match;
        if (queries.VerificationOnly)
        {
            if (sort is not ("trending" or "new" or "near-you"))
                throw new BusinessException(400, "invalid_sort", "Use trending, new or near-you.");
            return new(Array.Empty<DealCard>(), page.Page, page.PageSize, 0);
        }
        var rows = queries.DealRows(location, filter.CategoryId, query).Where(r=>filter.SellerId==null || r.SellerId==filter.SellerId);
        var priced=from row in rows
            let price=db.PriceTiers.Where(t=>t.CampaignId==row.Id && t.Quantity<=row.PaidQuantity).OrderByDescending(t=>t.Quantity).Select(t=>(decimal?)t.UnitPrice).FirstOrDefault()
                ?? db.PriceTiers.Where(t=>t.CampaignId==row.Id).OrderBy(t=>t.Quantity).Select(t=>t.UnitPrice).First()
            where (filter.MinPrice==null || price>=filter.MinPrice) && (filter.MaxPrice==null || price<=filter.MaxPrice)
            select new { Row=row, Price=price };
        sort=filter.Sort??sort;
        var ordered = sort switch
        {
            "trending" => priced.OrderByDescending(r => r.Row.PaidQuantity).ThenByDescending(r => r.Row.Published).ThenBy(r => r.Row.Id),
            "new" or "near-you" => priced.OrderByDescending(r => r.Row.Published).ThenBy(r => r.Row.Id),
            "price-asc" => priced.OrderBy(r=>r.Price).ThenBy(r=>r.Row.Id),
            "price-desc" => priced.OrderByDescending(r=>r.Price).ThenBy(r=>r.Row.Id),
            "ending-soon" => priced.OrderBy(r=>r.Row.Ends).ThenBy(r=>r.Row.Id),
            "name" => priced.OrderBy(r=>r.Row.Title).ThenBy(r=>r.Row.Id),
            _ => throw new BusinessException(400, "invalid_sort", "Use trending, new or near-you.")
        };
        var total = await priced.CountAsync(ct);
        var selected = await ordered.Skip(page.Offset).Take(page.PageSize).Select(r=>r.Row).ToListAsync(ct);
        return new(await queries.Cards(selected, location, ct), page.Page, page.PageSize, total);
    }

    public Task<PageResponse<DealCard>> Deals(string sort, DiscoveryFilter filter, PageRequest page, CancellationToken ct) => Deals(sort, areas.Resolve(filter), filter, page, null, ct);

    private async Task<PageResponse<DemandCard>> Demands(DiscoveryLocation location, DiscoveryFilter filter, PageRequest page, string? query, CancellationToken ct)
    {
        Page(page); query ??= CatalogFilter(filter); var rows = queries.DemandRows(location, filter.CategoryId, query);
        var total = await rows.CountAsync(ct);
        var selected = await rows.OrderByDescending(r => r.Customers).ThenByDescending(r => r.Updated).ThenBy(r => r.Source).ThenBy(r => r.Id)
            .Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        return new(selected.Select(r => new DemandCard(r.ProductId is null ? r.Id : null, r.ProductId, r.CategoryId,
            r.Title, r.Source, r.ServiceArea, location.DisplayName!, r.Customers, r.Updated)).ToArray(), page.Page, page.PageSize, total);
    }

    public Task<PageResponse<DemandCard>> Demands(DiscoveryFilter filter, PageRequest page, CancellationToken ct) => Demands(areas.Resolve(filter), filter, page, null, ct);

    public async Task<DiscoveryHome> Home(DiscoveryFilter filter, CancellationToken ct)
    {
        var location = areas.Resolve(filter);
        var categories = await queries.Categories(location).Take(20).ToListAsync(ct);
        var newest = await Deals("new", location, filter, new(1, Preview), null, ct);
        var trending = await Deals("trending", location, filter, new(1, Preview), null, ct);
        var demands = await Demands(location, filter, new(1, Preview), null, ct);
        return new(location, await queries.CategoryImages(categories,ct), newest.Items, trending.Items, demands.Items, newest.Items);
    }

    public async Task<DiscoverySearch> Search(string query, DiscoveryFilter filter, PageRequest page, CancellationToken ct)
    {
        Page(page); var normalized = DiscoveryInput.Query(query); var match = normalized.ToLowerInvariant(); var location = areas.Resolve(filter);
        var deals = await Deals("trending", location, filter, page, match, ct);
        var demands = await Demands(location, filter, page, match, ct);
        var products = queries.Products(location, filter.CategoryId).Where(p => p.Name.ToLower().Contains(match));
        var orderedProducts = products.OrderBy(p => p.Name).ThenBy(p => p.Id).Skip(page.Offset).Take(page.PageSize);
        List<DiscoveryProduct> productRows;
        if (queries.VerificationOnly)
            productRows = await orderedProducts.Select(p => new DiscoveryProduct(p.Id, p.CategoryId, p.Name, p.Slug, false)).ToListAsync(ct);
        else
        {
            var eligible = queries.DealRows(location, filter.CategoryId);
            var instant = queries.InstantRows(location,filter,null);
            productRows = await orderedProducts.Select(p => new DiscoveryProduct(p.Id, p.CategoryId, p.Name, p.Slug, eligible.Any(d => d.ProductId == p.Id),instant.Any(i=>i.ProductId==p.Id && i.InStock),null)).ToListAsync(ct);
        }
        var cats = queries.Categories(location, query: match);
        var categoryRows = await cats.Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        var productTotal = await products.CountAsync(ct); var categoryTotal = await cats.CountAsync(ct);
        var offers=queries.VerificationOnly?null:await InstantProducts(filter with {Search=normalized},page,ct);
        var sellers=queries.VerificationOnly?null:await LocalSellers(filter with {Search=normalized,Sort=null},page,ct);
        var images=await queries.ProductImages(productRows.Select(p=>p.Id).ToArray(),ct);
        productRows=productRows.Select(p=>p with {ImageUrl=images.GetValueOrDefault(p.Id)}).ToList();
        var empty = deals.Total + demands.Total + productTotal + categoryTotal + (offers?.Total??0) + (sellers?.Total??0) == 0;
        return new(location, normalized, deals, demands, new(productRows, page.Page, page.PageSize, productTotal),
            new(await queries.CategoryImages(categoryRows,ct), page.Page, page.PageSize, categoryTotal), empty,
            deals.Total == 0 && demands.Total == 0 && (offers?.Total??0)==0 && location.Supported ? new(normalized, "POST", "/api/v1/discovery/demands", true) : null,offers,sellers);
    }

    public async Task<DiscoverySuggestions> Suggestions(string query, DiscoveryFilter filter, int limit, CancellationToken ct)
    {
        if (limit is < 1 or > 10) throw new BusinessException(400, "invalid_limit", "Use a suggestion limit between 1 and 10.");
        var normalized = DiscoveryInput.Query(query); var match = normalized.ToLowerInvariant(); var location = areas.Resolve(filter);
        // Each source is bounded in SQL. No progress aggregates or private entities are loaded for suggestions.
        var cats = await queries.Categories(location, query: match).Take(limit).Select(c => new DiscoverySuggestion("category", c.Id, c.Name)).ToListAsync(ct);
        var products = await queries.Products(location, filter.CategoryId).Where(p => p.Name.ToLower().StartsWith(match))
            .OrderBy(p => p.Name).ThenBy(p => p.Id).Take(limit).Select(p => new DiscoverySuggestion("product", p.Id, p.Name)).ToListAsync(ct);
        var deals = queries.VerificationOnly ? new List<DiscoverySuggestion>() : await queries.DealRows(location, filter.CategoryId, match).OrderBy(r => r.Title).ThenBy(r => r.Id)
            .Take(limit).Select(r => new DiscoverySuggestion("deal", r.Id, r.Title)).ToListAsync(ct);
        var demands = await queries.DemandRows(location, filter.CategoryId, match).OrderBy(r => r.Title).ThenBy(r => r.Source).ThenBy(r => r.Id)
            .Take(limit).Select(r => new DiscoverySuggestion("demand", r.Id, r.Title)).ToListAsync(ct);
        var sellers=queries.VerificationOnly?new List<DiscoverySuggestion>():await queries.Sellers(location,filter.CategoryId,match).OrderBy(s=>s.BusinessName).ThenBy(s=>s.Id).Take(limit).Select(s=>new DiscoverySuggestion("seller",s.Id,s.BusinessName)).ToListAsync(ct);
        var result = cats.Concat(products).Concat(deals).Concat(demands).Concat(sellers).OrderBy(s => s.Type, StringComparer.Ordinal)
            .ThenBy(s => s.Text, StringComparer.Ordinal).ThenBy(s => s.Id).Take(limit).ToArray();
        return new(location, normalized, result);
    }

    public async Task<CategoryDiscovery> Category(string slug, DiscoveryFilter filter, PageRequest page, CancellationToken ct)
    {
        Page(page); var location = areas.Resolve(filter);
        var category = await db.Categories.AsNoTracking().Where(c => c.IsActive && (c.Slug == slug || c.Id.ToString() == slug)
            && (c.ParentCategoryId == null || db.Categories.Any(p => p.Id == c.ParentCategoryId && p.IsActive)))
            .Select(c => new DiscoveryCategory { Id = c.Id, ParentCategoryId = c.ParentCategoryId, Name = c.Name, Slug = c.Slug, Description = c.Description, IsDiscoverable = false,SortOrder=c.SortOrder }).SingleOrDefaultAsync(ct)
            ?? throw new BusinessException(404, "not_found", "Category not found.");
        var discoverable = await queries.Categories(location).AnyAsync(c => c.Id == category.Id, ct);
        var children = await queries.Categories(location, category.Id).Take(100).ToListAsync(ct);
        var selected = filter with { CategoryId = category.Id };
        return new(location, (await queries.CategoryImages([category with { IsDiscoverable = discoverable }],ct)).Single(), await queries.CategoryImages(children,ct),
            await Deals("trending", location, selected, page, null, ct), await Demands(location, selected, page, null, ct),
            queries.VerificationOnly?null:await InstantProducts(selected,page,ct));
    }
}
