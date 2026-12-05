using System.Security.Claims;
using GroupBuy.Application;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.Extensions.Options;

namespace GroupBuy.API;

public static class SellerMvpEndpoints
{
    private static Actor A(HttpContext c)=>new(Guid.Parse(c.User.FindFirstValue("sub")!),c.User.IsInRole("Admin"),c.TraceIdentifier);
    private static PageRequest P(int? page,int? pageSize)=>new(page??1,pageSize??20);
    private static async Task<IResult> SellerActivationCheckout(Guid id,HttpContext c,Marketplace marketplace,
        IConfiguration configuration,IOptions<PhonePeOptions> options,PhonePeCheckoutInitiationService checkout,CancellationToken ct)
    {
        var actor=A(c);
        // Preserve active-account and seller ownership checks even when checkout is disabled.
        _=await marketplace.SellerActivationDetail(actor,id,ct);
        if(!configuration.GetValue<bool>("SellerMvp:Enabled") || !options.Value.Enabled ||
            !configuration.GetValue<bool>("PhonePe:CheckoutEnabled") ||
            !configuration.GetValue<bool>("PhonePe:SellerActivationCheckoutEnabled"))
            return Results.Problem(statusCode:503,title:"Checkout unavailable",detail:"Online checkout is currently unavailable.");
        return Results.Ok(await checkout.InitiateSellerActivationAsync(actor.UserId,id,ct));
    }
    public static void MapSellerMvp(this WebApplication app)
    {
        var root=app.MapGroup("/api/v1/seller-mvp");
        root.AddEndpointFilter(async(context,next)=>{context.HttpContext.Response.Headers.CacheControl="no-store";context.HttpContext.Response.Headers["Referrer-Policy"]="no-referrer";var result=await next(context);var replay=context.HttpContext.RequestServices.GetRequiredService<Marketplace>().CommercialCommandReplayed;if(replay.HasValue)context.HttpContext.Response.Headers["Idempotency-Replayed"]=replay.Value?"true":"false";return result;});
        root.MapGet("/capabilities",(Marketplace s,CancellationToken ct)=>s.SellerMvpCapabilities(ct));
        root.MapGet("/delivery-contract",(Marketplace s)=>s.SellerMvpDeliveryContract());
        root.MapGet("/shops/{id:guid}",(Guid id,Marketplace s,CancellationToken ct)=>s.PublicSellerMvpShop(id,ct)).RequireRateLimiting("customer-auth");
        root.MapGet("/shops/{sellerId:guid}/groups/{id:guid}",(Guid sellerId,Guid id,Marketplace s,CancellationToken ct)=>s.PublicSellerFixedGroup(sellerId,id,ct)).RequireRateLimiting("customer-auth");
        root.MapGet("/guest-receipts/{id:guid}",(Guid id,HttpContext c,Marketplace s,CancellationToken ct)=>s.GuestCounterReceipt(id,c.Request.Headers["X-Receipt-Token"].ToString(),ct)).RequireRateLimiting("customer-auth");
        root.MapPost("/guest-receipts/{id:guid}/pickup-pass",(Guid id,SecretRequest r,Marketplace s,CancellationToken ct)=>s.GuestCounterPass(id,r,ct)).RequireRateLimiting("customer-auth");
        // Draft registration precedes the Seller role; approved review grants that role.
        var me=root.MapGroup("/me").RequireAuthorization().RequireRateLimiting("customer-auth");
        me.MapGet("/shop",(HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpShop(A(c),ct));
        me.MapGet("/shop/qr.png",async(HttpContext c,Marketplace s,CancellationToken ct)=>Results.File(await s.SellerMvpShopQr(A(c),ct),"image/png","groudeal-shop-qr.png"));
        me.MapPut("/shop",(SellerShopDraftRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.SaveSellerMvpShop(A(c),r,ct));
        me.MapPut("/shop/contact",(SellerShopContactRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.SaveSellerMvpContact(A(c),r,ct));
        me.MapGet("/shop/contact",(HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpContact(A(c),ct));
        me.MapPost("/shop/submit",(SellerShopSubmitRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.SubmitSellerMvpShop(A(c),r,ct));
        me.MapPut("/shop/open",(SellerShopOpenRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.OpenSellerMvpShop(A(c),r,ct));
        me.MapPut("/shop/location",(SellerShopLocationRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.MoveSellerMvpShop(A(c),r,ct));
        me.MapPost("/activations",(SellerActivationRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.CreateSellerActivation(A(c),r,ct));
        me.MapGet("/activations",(int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerActivationHistory(A(c),P(page,pageSize),null,ct));
        me.MapGet("/activations/{id:guid}",(Guid id,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerActivationDetail(A(c),id,ct));
        me.MapPost("/activations/{id:guid}/phonepe-checkout",SellerActivationCheckout)
            .Produces<PhonePeCheckoutResult>().ProducesProblem(503);
        me.MapGet("/variants/{id:guid}/policy",(Guid id,HttpContext c,Marketplace s,CancellationToken ct)=>s.GetSellerVariantPolicy(A(c),id,ct));
        me.MapPut("/variants/{id:guid}/policy",(Guid id,SellerVariantPolicyRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.SaveSellerVariantPolicy(A(c),id,r,ct));
        me.MapPost("/variants/{id:guid}/stock-movements",(Guid id,SellerStockChangeRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpStockChange(A(c),id,r,ct));
        me.MapGet("/stock-movements",(int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpMovements(A(c),P(page,pageSize),ct));
        me.MapGet("/variants/{id:guid}/stock-balances",(Guid id,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpStockBalances(A(c),id,ct));
        me.MapPost("/groups",(SellerFixedGroupRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.CreateSellerFixedGroup(A(c),r,ct));
        me.MapGet("/groups",(int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerFixedGroups(A(c),P(page,pageSize),ct));
        me.MapGet("/orders",(int? page,int? pageSize,string? status,SellerMvpOrderSource? source,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpOrders(A(c),P(page,pageSize),status,source,ct));
        me.MapGet("/orders/{source}/{id:guid}",(SellerMvpOrderSource source,Guid id,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpOrder(A(c),source,id,ct));
        me.MapPost("/counter-purchases",(SellerCounterRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.RecordSellerCounterPurchase(A(c),r,ct));
        me.MapGet("/counter-purchases/{id:guid}",(Guid id,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerCounterReceipt(A(c),id,ct));
        me.MapGet("/counter-purchases",(int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerCounterReceipts(A(c),P(page,pageSize),ct));
        me.MapPost("/refunds/{id:guid}/record-return",(Guid id,SellerManualRefundRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.RecordSellerManualRefund(A(c),id,r,ct));
        me.MapGet("/share",(Guid? groupId,Guid? variantId,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpShare(A(c),groupId,ct,variantId));
        me.MapGet("/summary",(DateTimeOffset? fromUtc,DateTimeOffset? untilUtc,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpSummary(A(c),ct,fromUtc,untilUtc));
        me.MapPost("/support-issues",(SellerIssueRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.CreateSellerMvpIssue(A(c),r,ct));
        me.MapGet("/support-issues",(int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpIssues(A(c),null,P(page,pageSize),ct));
        var admin=root.MapGroup("/admin").RequireAuthorization("Admin").RequireRateLimiting("admin");
        admin.MapGet("/configuration",(HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpConfiguration(A(c),ct));
        admin.MapPut("/configuration",(SellerActivationSettingsRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.SetSellerMvpConfiguration(A(c),r,ct));
        admin.MapPut("/features/{key}",(string key,SellerFeatureRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.SetSellerMvpFeature(A(c),key,r,ct));
        admin.MapPost("/shops/{id:guid}/review",(Guid id,SellerShopReviewRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.ReviewSellerMvpShop(A(c),id,r,ct));
        admin.MapGet("/shops/{id:guid}/verification",(Guid id,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpVerificationPackage(A(c),id,ct));
        admin.MapGet("/shops/{id:guid}/support-issues",(Guid id,int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerMvpIssues(A(c),id,P(page,pageSize),ct));
        admin.MapPost("/support-issues/{id:guid}/review",(Guid id,SellerIssueStateRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.ReviewSellerMvpIssue(A(c),id,r,ct));
        admin.MapGet("/shops/{id:guid}/stock-movements",(Guid id,int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.AdminSellerMvpMovements(A(c),id,P(page,pageSize),ct));
        admin.MapPost("/shops/{id:guid}/activations",(Guid id,SellerActivationGrantRequest r,HttpContext c,Marketplace s,CancellationToken ct)=>s.GrantSellerActivation(A(c),id,r,ct));
        admin.MapGet("/shops/{id:guid}/activations",(Guid id,int? page,int? pageSize,HttpContext c,Marketplace s,CancellationToken ct)=>s.SellerActivationHistory(A(c),P(page,pageSize),id,ct));
    }
}
