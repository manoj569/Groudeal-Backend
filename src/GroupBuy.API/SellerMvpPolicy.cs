using GroupBuy.Infrastructure;

namespace GroupBuy.API;

public static class SellerMvpPolicy
{
    public static void UseSellerMvpPolicy(this WebApplication app) => app.Use(async(context,next)=>
    {
        var marketplace=context.RequestServices.GetRequiredService<Marketplace>();
        var db=context.RequestServices.GetRequiredService<MarketplaceDb>();
        if(!db.SellerMvpMode){await next();return;}
        var path=(context.Request.Path.Value??"").ToLowerInvariant();var write=!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method);
        // These owned/admin endpoints apply their own feature and authority checks.
        // Feature keys in this namespace must not be mistaken for legacy route names.
        if (path.StartsWith("/api/v1/seller-mvp/", StringComparison.Ordinal) ||
            path.StartsWith("/api/v1/admin-mvp/", StringComparison.Ordinal))
        {
            await next();
            return;
        }
        string? feature=null;
        if((path.StartsWith("/api/v1/discovery/demands",StringComparison.Ordinal) && !path.EndsWith("/withdraw",StringComparison.Ordinal) && !path.EndsWith("/mine",StringComparison.Ordinal) && !path.EndsWith("/membership",StringComparison.Ordinal)) || path.EndsWith("/demand-offer",StringComparison.Ordinal) || path.Contains("/opportunities",StringComparison.Ordinal) && !path.Contains("/commercial/",StringComparison.Ordinal))feature="Demand";
        if(path.Contains("/commercial",StringComparison.Ordinal) && write && !path.EndsWith("/cancel",StringComparison.Ordinal) && !path.EndsWith("/prepare",StringComparison.Ordinal))feature="CommercialQuotes";
        if(path.StartsWith("/api/v1/commercial/products",StringComparison.Ordinal) || path.Contains("/commercial/opportunities",StringComparison.Ordinal))feature="CommercialQuotes";
        if(path.Contains("/admin/commercial",StringComparison.Ordinal) && HttpMethods.IsGet(context.Request.Method))feature="Monitoring";
        if(path.EndsWith("/tiers",StringComparison.Ordinal) && write)feature="AdvancedTiers";
        if(path.Contains("/commercial/availability",StringComparison.Ordinal) && write)feature="Capacity";
        if(path.StartsWith("/api/v1/mvp/",StringComparison.Ordinal) && (path.EndsWith("/demand",StringComparison.Ordinal) || path.EndsWith("/interests",StringComparison.Ordinal) && write))feature="Demand";
        if(path.StartsWith("/api/v1/seller/products",StringComparison.Ordinal) && HttpMethods.IsPost(context.Request.Method))feature="Listing";
        if(path=="/api/v1/seller/profile" && HttpMethods.IsPost(context.Request.Method))feature="Registration";
        var customerPhaseOne = context.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("CustomerMvp:Enabled");
        var phaseOneRestricted = customerPhaseOne && feature is "Demand" or "Community" or "CommercialQuotes" or "AdvancedTiers";
        if(feature!=null && (phaseOneRestricted || !await marketplace.SellerMvpFeature(feature,context.RequestAborted)))
        {await Results.Problem(statusCode:503,title:"feature_disabled",detail:"This acquisition feature is disabled in Seller MVP.").ExecuteAsync(context);return;}
        await next();
    });
}
