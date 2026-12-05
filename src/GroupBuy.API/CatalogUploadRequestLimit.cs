using GroupBuy.Infrastructure;
using Microsoft.AspNetCore.Http.Features;

namespace GroupBuy.API;

/// <summary>Raises the transport budget only for authenticated raw PNG upload endpoints.</summary>
public sealed class CatalogUploadRequestLimit : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var feature = context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (feature is not null)
        {
            if (feature.IsReadOnly)
                throw new InvalidOperationException("Catalog upload limit must be set before reading the request body.");
            feature.MaxRequestBodySize = PngImage.MaximumBytes;
        }
        // TestServer has no transport feature. Upload still enforces its streaming bound.
        return next(context);
    }
}
