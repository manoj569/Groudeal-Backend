using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private async Task<IReadOnlyList<ProductResponse>> ProductCards(IReadOnlyList<Product> products,CancellationToken ct)
    {
        var ids=products.Select(p=>p.Id).ToArray();
        var variantQuery=db.Variants.AsNoTracking().Where(v=>ids.Contains(v.ProductId) && v.IsActive);
        if(db.SellerMvpMode){var now=clock.GetUtcNow();variantQuery=variantQuery.Where(v=>db.SellerVariantPolicies.Any(p=>p.VariantId==v.Id && p.Publication==SellerProductPublication.Published && (p.ExpiresAtUtc==null || p.ExpiresAtUtc>now)));}
        var variants=await variantQuery.OrderBy(v=>v.Id).ToListAsync(ct);
        var media=config.GetValue<bool>("Media:Enabled") ? await db.CatalogImages.AsNoTracking().Where(m=>m.IsActive && m.ProductId!=null && ids.Contains(m.ProductId.Value)).OrderBy(m=>m.SortOrder).ThenBy(m=>m.Id).ToListAsync(ct) : [];
        return products.Select(p=> {
            var gallery=media.Where(m=>m.ProductId==p.Id).Select(CatalogImageService.Reference).ToArray();
            return new ProductResponse(p.Id,p.SellerId,p.CategoryId,p.Name,p.Slug,p.Description,p.ProductType,
                variants.Where(v=>v.ProductId==p.Id).Select(v=>new VariantResponse(v.Id,v.SKU,v.VariantName,v.UnitOfMeasure,v.UnitQuantity,v.AttributesJson)).ToArray(),gallery.FirstOrDefault()?.Url,gallery);
        }).ToArray();
    }
    private async Task<IReadOnlyList<ImageReference>> ProductGallery(Guid id,CancellationToken ct) =>
        config.GetValue<bool>("Media:Enabled") && !config.GetValue<bool>("Operations:ReadOnlyVerificationMode")
            ? (await db.CatalogImages.AsNoTracking().Where(m=>m.IsActive && m.ProductId==id).OrderBy(m=>m.SortOrder).ThenBy(m=>m.Id).ToListAsync(ct)).Select(CatalogImageService.Reference).ToArray() : [];
    private async Task<IReadOnlyList<CategoryResponse>> CategoryImages(IReadOnlyList<CategoryResponse> rows,CancellationToken ct)
    {
        if(!config.GetValue<bool>("Media:Enabled"))return rows;
        var ids=rows.Select(c=>c.Id).ToArray();
        var images=await db.CatalogImages.AsNoTracking().Where(m=>m.IsActive && m.CategoryId!=null && ids.Contains(m.CategoryId.Value)).Select(m=>new {m.CategoryId,m.Id}).ToListAsync(ct);
        return rows.Select(c=>c with {ImageUrl=images.Where(m=>m.CategoryId==c.Id).Select(m=>$"/api/v1/media/{m.Id:D}").SingleOrDefault()}).ToArray();
    }
}
