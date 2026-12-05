using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task Sprint1_paid_MinimumReached_remains_active_for_seller_and_admin_and_accepts_checkout()
    {
        var x = await Setup(4, true); using var f = x.Factory; using var seller = x.Seller; using var admin = x.Admin; using var customer = x.Customer;
        var before = await Read<AdminSummaryResponse>(await admin.GetAsync("/api/v1/admin/dashboard/summary"));
        var order = await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync("/api/v1/mvp/customer/orders", Checkout(x.Campaign, 2)));
        await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync($"/api/v1/mvp/customer/orders/{order.Id}/sandbox?success=true", new { }));
        Assert.Equal(CampaignStatus.MinimumReached, (await StoredCampaign(f, x.Campaign)).Status);
        var campaignBefore = await StoredCampaign(f, x.Campaign);
        var summary = await Read<SellerSummaryResponse>(await seller.GetAsync("/api/v1/seller/dashboard/summary"));
        Assert.Equal(1, summary.ActiveCampaigns);
        Assert.Equal(before.ActiveCampaigns, (await Read<AdminSummaryResponse>(await admin.GetAsync("/api/v1/admin/dashboard/summary"))).ActiveCampaigns);
        var campaignAfter = await StoredCampaign(f, x.Campaign);
        Assert.Equal(campaignBefore.ReservedQuantity, campaignAfter.ReservedQuantity);
        Assert.Equal(campaignBefore.Status, campaignAfter.Status);
        using var other = f.CreateClient(); var user = await Register(other, "sprint1-other"); await Login(other, user);
        var profile = await Read<SellerResponse>(await other.PostAsJsonAsync("/api/v1/seller/profile", SellerRequest("Other owner")));
        await Read<SellerReviewResponse>(await admin.PostAsJsonAsync($"/api/v1/admin/sellers/{profile.Id}/approve", new ReviewRequest(null)));
        await Login(other, user);
        Assert.Equal(0, (await Read<SellerSummaryResponse>(await other.GetAsync("/api/v1/seller/dashboard/summary"))).ActiveCampaigns);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/v1/admin/dashboard/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/v1/seller/dashboard/summary")).StatusCode);
        await Read<PaymentOrderResponse>(await customer.PostAsJsonAsync("/api/v1/mvp/customer/orders", Checkout(x.Campaign, 1)));
        await using var scope = f.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var paid = await db.PaymentOrders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(PaymentState.Captured, paid.State); Assert.Equal(0, paid.RefundedMinor);
    }
}
