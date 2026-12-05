using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sprint1_real_Kestrel_and_Nginx_scope_upload_limits_and_preserve_guards(bool throughNginx)
    {
        var x = await Setup(); using var f = x.Factory; using var seller = x.Seller; using var admin = x.Admin; using var customer = x.Customer;
        var original = f.Services.GetRequiredService<IConfiguration>();
        var root = f.Services.GetRequiredService<IHostEnvironment>().ContentRootPath;
        var media = Path.Combine(root, ".local", "sprint1-media-" + Guid.NewGuid().ToString("N"));
        Assert.StartsWith(Path.GetFullPath(Path.Combine(root, ".local")) + Path.DirectorySeparatorChar, Path.GetFullPath(media), StringComparison.OrdinalIgnoreCase);
        var settings = new Dictionary<string, string?> { ["Media:Enabled"] = "true", ["Media:DevelopmentRoot"] = media };
        foreach (var name in new[] { "Jwt:SigningKey", "Jwt:Issuer", "Jwt:Audience" }) settings[name] = original[name];
        using var real = new ApiFactory(fixture.Connection, overrides: settings); real.UseKestrel(0);
        using var direct = real.CreateClient();
        var repository = Path.GetFullPath(Path.Combine(root, "../.."));
        using var proxy = throughNginx ? new Sprint1TestSupport.NginxProxy(repository, direct.BaseAddress!) : null;
        var client = proxy?.Client ?? direct;
        client.DefaultRequestHeaders.Host = "localhost";
        client.DefaultRequestHeaders.ExpectContinue = true;
        var bytes = Sprint1TestSupport.MaximumPng(); Assert.Equal(PngImage.MaximumBytes, bytes.Length); PngImage.Validate(bytes);
        var smallPng = Convert.FromHexString("89504e470d0a1a0a0000000d49484452000000010000000108060000001f15c4890000000d49444154789c63f8cfc0f01f00050001ff89993d1d0000000049454e44ae426082");
        Guid product;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            product = await (from c in db.Campaigns join v in db.Variants on c.ProductVariantId equals v.Id where c.Id == x.Campaign select v.ProductId).SingleAsync();
        }
        var routes = new[] { $"/api/v1/seller/products/{product:D}/images/0", "/api/v1/seller/profile/logo", "/api/v1/seller/profile/banner", $"/api/v1/admin/categories/{CategorySeed.All[2].Id:D}/image" };
        static HttpContent Body(byte[] data, bool chunked = false, string mime = "image/png")
        {
            HttpContent body = chunked ? new Sprint1TestSupport.ChunkedBody(data) : new ByteArrayContent(data);
            body.Headers.ContentType = new(mime); return body;
        }
        try
        {
            // Authentication runs before the endpoint raises its body budget. Use a normal-sized
            // body for role assertions; oversized unauthorized bodies may be closed by Kestrel.
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync(routes[0], Body(smallPng))).StatusCode);
            client.DefaultRequestHeaders.Authorization = customer.DefaultRequestHeaders.Authorization;
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync(routes[0], Body(smallPng))).StatusCode);
            client.DefaultRequestHeaders.Authorization = seller.DefaultRequestHeaders.Authorization;
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await client.PutAsync(routes[0], Body([1], mime: "image/svg+xml"))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync(routes[0], Body([1, 2, 3]))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsync($"/api/v1/seller/products/{Guid.NewGuid():D}/images/0", Body(bytes))).StatusCode);
            foreach (var route in routes)
            {
                client.DefaultRequestHeaders.Authorization = route.Contains("/admin/") ? admin.DefaultRequestHeaders.Authorization : seller.DefaultRequestHeaders.Authorization;
                // Exercise query handling and both known-length and chunked requests at the exact limit.
                var result = await client.PutAsync(route + "?altText=Boundary", Body(bytes, chunked: route.Contains("banner")));
                var image = await Read<ImageReference>(result);
                Assert.Equal(bytes, await client.GetByteArrayAsync(image.Url));
                Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.PutAsync(route, Body(new byte[PngImage.MaximumBytes + 1]))).StatusCode);
                Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(route)).StatusCode);
            }
            client.DefaultRequestHeaders.Authorization = seller.DefaultRequestHeaders.Authorization;
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.PutAsync(routes[0], Body(new byte[PngImage.MaximumBytes + 1], chunked: true))).StatusCode);
            // Ordinary JSON and unmatched upload-like paths retain the 64 KiB transport limit.
            client.DefaultRequestHeaders.Authorization = null;
            var json = new StringContent("{\"email\":\"" + new string('a', 66 * 1024) + "\"}", System.Text.Encoding.UTF8, "application/json");
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.PostAsync("/api/v1/auth/login", json)).StatusCode);
            if (throughNginx)
                Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.PutAsync("/api/v1/seller/profile/not-an-upload", Body(bytes))).StatusCode);
        }
        finally
        {
            // This unique directory is created by this test and cannot contain another run's media.
            if (Directory.Exists(media)) Directory.Delete(media, true);
        }
    }
}
