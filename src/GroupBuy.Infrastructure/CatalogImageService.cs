using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GroupBuy.Infrastructure;

public sealed class CatalogImageService(MarketplaceDb db,IImageStore store,TimeProvider clock,ILogger<CatalogImageService> logger)
{
    public static ImageReference Reference(CatalogImage m) => new(m.Id,$"/api/v1/media/{m.Id:D}","image/png",m.Width,m.Height,m.ByteLength,m.SortOrder,m.AltText);
    public async Task<ImageReference?> Change(Actor actor,string kind,Guid owner,int slot,byte[]? bytes,string? alt,CancellationToken ct)
    {
        if (!store.Available) throw new BusinessException(503,"media_unconfigured","Image storage is unavailable.");
        if (slot is < 0 or > 9 || (kind!="product" && slot!=0) || alt?.Length>200 || alt?.Any(char.IsControl)==true)
            throw new BusinessException(400,"invalid_image_metadata","Use slot 0–9 and alt text up to 200 characters.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        Guid? seller=null; Guid? product=null; Guid? category=null;
        if(kind=="category") {
            if(!actor.IsAdmin) throw new BusinessException(403,"forbidden","Administrator required.");
            if(!await db.Categories.AnyAsync(c=>c.Id==owner,ct)) throw new BusinessException(404,"not_found","Category not found.");
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({owner.ToString()}, 0))",ct); category=owner;
        } else {
            if(kind is not ("product" or "logo" or "banner")) throw new BusinessException(400,"invalid_image_kind","Invalid image kind.");
            var s=await db.Sellers.FromSqlInterpolated($"SELECT * FROM sellers WHERE \"OwnerUserId\" = {actor.UserId} FOR UPDATE").SingleOrDefaultAsync(ct);
            if(s==null || s.TradeType!=SellerTradeType.Retailer || s.Status!=ResourceStatus.Active || s.VerificationStatus!=VerificationStatus.Approved ||
                !await db.UsersProfile.AnyAsync(u=>u.Id==actor.UserId && u.Status==AccountStatus.Active,ct)) throw new BusinessException(404,"not_found","Seller not found.");
            seller=s.Id;
            if(kind=="product") { if(!await db.Products.AnyAsync(p=>p.Id==owner && p.SellerId==s.Id,ct)) throw new BusinessException(404,"not_found","Product not found."); product=owner; }
        }
        var old=await db.CatalogImages.SingleOrDefaultAsync(m=>m.IsActive && m.Kind==kind && m.SellerId==seller && m.ProductId==product && m.CategoryId==category && m.SortOrder==slot,ct);
        CatalogImage? image=null;
        if(bytes!=null) {
            var size=PngImage.Validate(bytes);
            image=new() { SellerId=seller,ProductId=product,CategoryId=category,Kind=kind,SortOrder=slot,
                Width=size.Width,Height=size.Height,ByteLength=bytes.Length,AltText=alt??"",StorageKey=Guid.NewGuid().ToString("N")+".png",CreatedAt=clock.GetUtcNow(),UpdatedAt=clock.GetUtcNow() };
            await store.Write(image.StorageKey,bytes,ct);
        }
        try {
            if(old!=null) { old.IsActive=false;old.UpdatedAt=clock.GetUtcNow();await db.SaveChangesAsync(ct); }
            if(image!=null) db.CatalogImages.Add(image);
            if(old!=null || image!=null) db.AuditLogs.Add(new() { ActorUserId=actor.UserId,Action=bytes==null?"CatalogImageRemoved":"CatalogImageReplaced",EntityType=nameof(CatalogImage),EntityId=image?.Id??old!.Id,CorrelationId=actor.CorrelationId });
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        } catch { if(image!=null) await TryDelete(image.StorageKey); throw; }
        if(old!=null) await TryDelete(old.StorageKey);
        return image==null?null:Reference(image);
    }
    private async Task TryDelete(string key) { try { await store.Delete(key,CancellationToken.None); } catch(Exception ex) { logger.LogWarning("Image cleanup requires retry ({ErrorType})",ex.GetType().Name); } }
    public async Task<byte[]?> Read(Guid id,CancellationToken ct)
    {
        if(!store.Available) throw new BusinessException(503,"media_unconfigured","Image storage is unavailable.");
        var products=PublicCatalog.Products(db);
        var image=await db.CatalogImages.AsNoTracking().Where(m=>m.Id==id && m.IsActive &&
            (m.CategoryId!=null ? db.Categories.Any(c=>c.Id==m.CategoryId && c.IsActive && (c.ParentCategoryId==null || db.Categories.Any(p=>p.Id==c.ParentCategoryId && p.IsActive))) :
             db.Sellers.Any(s=>s.Id==m.SellerId && s.Status==ResourceStatus.Active && s.VerificationStatus==VerificationStatus.Approved && s.TradeType==SellerTradeType.Retailer && db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active)) &&
             db.Locations.Any(l=>l.SellerId==m.SellerId && l.IsActive && l.IsPickupEnabled) &&
             (m.ProductId==null || products.Any(p=>p.Id==m.ProductId))))
            .SingleOrDefaultAsync(ct);
        return image==null?null:await store.Read(image.StorageKey,ct);
    }
}
