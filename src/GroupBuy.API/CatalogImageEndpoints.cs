using System.Security.Claims;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;

namespace GroupBuy.API;

public static class CatalogImageEndpoints
{
    public static void MapCatalogImages(this WebApplication app)
    {
        app.MapGet("/api/v1/media/{id:guid}",async(Guid id,CatalogImageService s,CancellationToken ct)=> {
            var bytes=await s.Read(id,ct); return bytes==null ? Results.NotFound() : Results.Bytes(bytes,"image/png");
        });
        var seller=app.MapGroup("/api/v1/seller").RequireAuthorization("Seller").RequireRateLimiting("customer-auth");
        seller.MapPut("/products/{id:guid}/images/{slot:int}",(Guid id,int slot,string? altText,HttpContext c,CatalogImageService s,CancellationToken ct)=>Upload(c,s,"product",id,slot,altText,ct)).AddEndpointFilter<CatalogUploadRequestLimit>();
        seller.MapDelete("/products/{id:guid}/images/{slot:int}",async(Guid id,int slot,HttpContext c,CatalogImageService s,CancellationToken ct)=>{await s.Change(Actor(c),"product",id,slot,null,null,ct);return Results.NoContent();});
        foreach(var kind in new[]{"logo","banner"}) {
            seller.MapPut("/profile/"+kind,(string? altText,HttpContext c,CatalogImageService s,CancellationToken ct)=>Upload(c,s,kind,Guid.Empty,0,altText,ct)).AddEndpointFilter<CatalogUploadRequestLimit>();
            seller.MapDelete("/profile/"+kind,async(HttpContext c,CatalogImageService s,CancellationToken ct)=>{await s.Change(Actor(c),kind,Guid.Empty,0,null,null,ct);return Results.NoContent();});
        }
        var admin=app.MapGroup("/api/v1/admin/categories").RequireAuthorization("Admin").RequireRateLimiting("admin");
        admin.MapPut("/{id:guid}/image",(Guid id,string? altText,HttpContext c,CatalogImageService s,CancellationToken ct)=>Upload(c,s,"category",id,0,altText,ct)).AddEndpointFilter<CatalogUploadRequestLimit>();
        admin.MapDelete("/{id:guid}/image",async(Guid id,HttpContext c,CatalogImageService s,CancellationToken ct)=>{await s.Change(Actor(c),"category",id,0,null,null,ct);return Results.NoContent();});
    }
    private static Actor Actor(HttpContext c)=>new(Guid.Parse(c.User.FindFirstValue("sub")!),c.User.IsInRole("Admin"),c.TraceIdentifier);
    private static async Task<IResult> Upload(HttpContext c,CatalogImageService s,string kind,Guid owner,int slot,string? alt,CancellationToken ct)
    {
        if(c.Request.ContentType!="image/png") throw new BusinessException(415,"unsupported_image_format","Upload a raw image/png request body.");
        if(c.Request.ContentLength>PngImage.MaximumBytes) throw new BusinessException(413,"image_too_large","Maximum image size is 2 MiB.");
        using var data=new MemoryStream();var buffer=new byte[8192];int count;
        while((count=await c.Request.Body.ReadAsync(buffer,ct))>0) { if(data.Length+count>PngImage.MaximumBytes) throw new BusinessException(413,"image_too_large","Maximum image size is 2 MiB.");await data.WriteAsync(buffer.AsMemory(0,count),ct); }
        return Results.Ok(await s.Change(Actor(c),kind,owner,slot,data.ToArray(),alt,ct));
    }
}
