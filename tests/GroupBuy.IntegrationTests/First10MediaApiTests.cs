using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task First10_authenticated_image_API_validates_mime_size_content_ownership_and_admin_policy()
    {
        var x=await Setup(disableWorker:true);using var f=x.Factory;using var seller=x.Seller;using var admin=x.Admin;using var customer=x.Customer;
        f.Services.GetRequiredService<IConfiguration>()["Media:Enabled"]="true";
        Guid product;
        await using(var scope=f.Services.CreateAsyncScope()) {
            var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            product=await (from c in db.Campaigns join v in db.Variants on c.ProductVariantId equals v.Id where c.Id==x.Campaign select v.ProductId).SingleAsync();
        }
        var bytes=Convert.FromHexString("89504e470d0a1a0a0000000d49484452000000010000000108060000001f15c4890000000d49444154789c63f8cfc0f01f00050001ff89993d1d0000000049454e44ae426082");
        static ByteArrayContent Body(byte[] value,string mime="image/png") {var body=new ByteArrayContent(value);body.Headers.ContentType=new(mime);return body;}
        var route=$"/api/v1/seller/products/{product}/images/0";
        Assert.Equal(HttpStatusCode.UnsupportedMediaType,(await seller.PutAsync(route,Body(bytes,"image/svg+xml"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await seller.PutAsync(route,Body([1,2,3]))).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge,(await seller.PutAsync(route,Body(new byte[PngImage.MaximumBytes+1]))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await customer.PutAsync(route,Body(bytes))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await seller.PutAsync($"/api/v1/seller/products/{Guid.NewGuid()}/images/0",Body(bytes))).StatusCode);
        var response=await seller.PutAsync(route+"?altText=Rice",Body(bytes));Assert.Equal(HttpStatusCode.OK,response.StatusCode);var image=(await response.Content.ReadFromJsonAsync<ImageReference>())!;
        Assert.Equal(bytes,await customer.GetByteArrayAsync(image.Url));
        Assert.Equal(HttpStatusCode.NoContent,(await seller.DeleteAsync(route)).StatusCode);Assert.Equal(HttpStatusCode.NoContent,(await seller.DeleteAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await customer.GetAsync(image.Url)).StatusCode);
        var category=$"/api/v1/admin/categories/{CategorySeed.All[2].Id}/image";
        Assert.Equal(HttpStatusCode.Forbidden,(await seller.PutAsync(category,Body(bytes))).StatusCode);
        var categoryUpload=await admin.PutAsync(category,Body(bytes));Assert.Equal(HttpStatusCode.OK,categoryUpload.StatusCode);
        var categoryImage=(await categoryUpload.Content.ReadFromJsonAsync<ImageReference>())!;
        var catalogue=await customer.GetFromJsonAsync<PageResponse<CategoryResponse>>("/api/v1/categories");
        Assert.Equal(categoryImage.Url,Assert.Single(catalogue!.Items,c=>c.Id==CategorySeed.All[2].Id).ImageUrl);
        Assert.Equal(HttpStatusCode.NoContent,(await admin.DeleteAsync(category)).StatusCode);
    }
}
