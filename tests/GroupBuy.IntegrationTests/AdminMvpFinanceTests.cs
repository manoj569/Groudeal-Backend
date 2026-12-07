using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Net.Http.Json;
using System.Text.Json;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task AdminMvp_late_activation_capture_is_a_collection_but_not_earned_activation_revenue()
    {
        var (x, clock, _) = await CustomerMvpSetup(); try
        {
            clock.Offset = TimeSpan.FromHours(25);
            var pending = await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations", new SellerActivationRequest("admin-late-paid-activation", SellerActivationSource.Paid)));
            clock.Offset += TimeSpan.FromMinutes(11); await AdminMvpSimulateQualifiedCapture(x, clock, pending.Id, true);
            var dashboard = await Read<JsonElement>(await x.Admin.GetAsync("/api/v1/admin-mvp/dashboard")); var money = dashboard.GetProperty("financial");
            Assert.Equal(10000, money.GetProperty("verifiedActivationCollectionsMinor").GetInt64()); Assert.Equal(0, money.GetProperty("activationRevenueMinor").GetInt64());
            await using var scope = x.Factory.Services.CreateAsyncScope(); var activation = await scope.ServiceProvider.GetRequiredService<MarketplaceDb>().SellerActivations.SingleAsync(a => a.Id == pending.Id);
            Assert.Equal(SellerActivationState.RefundRequired, activation.State); Assert.Null(activation.StartsAtUtc);
            var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>(); var mapping = await db.PhonePePaymentLinks.SingleAsync(l => l.SellerActivationId == pending.Id);
            var options = Options.Create(new PhonePeOptions { Enabled = true, Environment = "PRODUCTION", ClientId = "SYNTHETIC-ADMIN-CLIENT", ClientSecret = "SYNTHETIC-ADMIN-SECRET", ClientVersion = 1 });
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PhonePe:MerchantAccountId"] = "SYNTHETIC-ADMIN-MERCHANT" }).Build();
            var links = new PhonePePaymentLinkService(db, clock, config, options);
            var refunds = new PhonePeRefundLinkService(db, clock, links, new RecoveryScanStatus(mapping.ProviderOrderId!, pending.AmountMinor, "COMPLETED"));
            var requested = await refunds.CreateForSellerActivationAsync(pending.Id); Assert.Equal(requested.Id, (await refunds.CreateForSellerActivationAsync(pending.Id)).Id);
            var refund = Assert.Single((await Read<PageResponse<AdminMvpRefundView>>(await x.Admin.GetAsync("/api/v1/admin-mvp/refunds"))).Items);
            Assert.Equal(pending.Id, refund.PaymentId); Assert.Null(refund.OrderId); Assert.Equal("SellerActivation", refund.Purpose); Assert.Null(refund.CompletedAtUtc); Assert.False(refund.ProviderVerified);
            var detail = await Read<JsonElement>(await x.Admin.GetAsync($"/api/v1/admin-mvp/payments/{refund.PaymentId}")); Assert.Equal(1, detail.GetProperty("refunds").GetProperty("total").GetInt32());
        } finally { await DisposeSellerMvp(x); }
    }
    // Isolated synthetic provider evidence exercises the PRODUCTION metadata branch.
    // No network/provider client or real merchant is used and no credentials are enabled.
    private static async Task AdminMvpSimulateQualifiedCapture(SellerMvpFixture x, CommercialClock clock, Guid id, bool activation)
    {
        await using var scope = x.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var provider = "SYNTHETIC-ADMIN-" + Guid.NewGuid().ToString("N");
        var merchant = (activation ? "GD-S-" : "GD-G-") + id.ToString("N");
        long amount;
        if (activation) amount = (await db.SellerActivations.SingleAsync(a => a.Id == id)).AmountMinor;
        else { var order = await db.PaymentOrders.SingleAsync(o => o.Id == id); order.Provider = "phonepe"; order.ProviderOrderId = provider; amount = order.MaximumAmountMinor; }
        db.PhonePePaymentLinks.Add(new() { PaymentOrderId = activation ? null : id, SellerActivationId = activation ? id : null, Environment = "PRODUCTION", MerchantAccountId = "SYNTHETIC-ADMIN-MERCHANT",
            MerchantOrderId = merchant, ProviderOrderId = provider, ProviderOrderCreatedAtUtc = clock.GetUtcNow(), ExpectedAmountMinor = amount, Currency = "INR", CreatedAtUtc = clock.GetUtcNow() }); await db.SaveChangesAsync();
        var inbox = new PhonePeWebhookInboxService(db, clock);
        await inbox.EnqueueAsync(new() { Event = PhonePeWebhookEvents.OrderCompleted, Payload = new() { MerchantOrderId = merchant, OrderId = provider, Amount = amount, State = "COMPLETED" } });
        var lease = (await new PhonePeWebhookLeaseService(db, clock).AcquireAsync())!;
        var verification = new PhonePeWebhookVerificationResult(lease.InboxId, lease.LeaseToken, false, merchant, provider, amount, PhonePeVerificationState.Completed, "COMPLETED");
        var options = Options.Create(new PhonePeOptions { Enabled = true, Environment = "PRODUCTION", ClientId = "SYNTHETIC-ADMIN-CLIENT", ClientSecret = "SYNTHETIC-ADMIN-SECRET", ClientVersion = 1 });
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PhonePe:MerchantAccountId"] = "SYNTHETIC-ADMIN-MERCHANT" }).Build();
        var links = new PhonePePaymentLinkService(db, clock, config, options); var transaction = new PhonePeReconciliationTransaction(db, clock, options); var market = scope.ServiceProvider.GetRequiredService<Marketplace>();
        Assert.True(activation ? await market.ReconcilePhonePeSellerActivation(verification, transaction, links) : await market.ReconcilePhonePeGroupPaymentAsync(verification, transaction, links));
        Assert.False(activation ? await market.ReconcilePhonePeSellerActivation(verification, transaction, links) : await market.ReconcilePhonePeGroupPaymentAsync(verification, transaction, links));
    }
    [Fact]
    public async Task AdminMvp_qualified_collections_activation_revenue_and_fulfillment_entitlement_remain_separate()
    {
        var (x, clock, offer) = await CustomerMvpSetup(); try
        {
            var order = await CustomerMvpBuy(x.Customer, offer.Id, 6, null); await AdminMvpSimulateQualifiedCapture(x, clock, order.Id, false);
            var withheld = Assert.Single((await Read<PageResponse<AdminMvpSettlementView>>(await x.Admin.GetAsync("/api/v1/admin-mvp/settlements"))).Items);
            Assert.Equal(15000, withheld.VerifiedProductCollectionsMinor); Assert.Equal(15000, withheld.UnfulfilledWithheldMinor); Assert.Equal(0, withheld.FulfilledProductEntitlementEstimateMinor);
            var detail = await Read<CustomerOrderDetail>(await x.Customer.GetAsync($"/api/v1/customer-mvp/me/orders/GroupBuy/{order.Id}")); var fulfillment = detail.Fulfillment!.Id;
            await Read<FulfillmentResponse>(await x.Customer.PostAsync($"/api/v1/mvp/customer/fulfillments/{fulfillment}/confirm-choice", null));
            foreach (var state in new[] { FulfillmentState.Preparing, FulfillmentState.ReadyForCollection }) await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/status", new FulfillmentAction(state, null)));
            var pass = await Read<FulfillmentPass>(await x.Customer.PostAsync($"/api/v1/mvp/customer/fulfillments/{fulfillment}/pass", null));
            await Read<FulfillmentResponse>(await x.Seller.PostAsJsonAsync($"/api/v1/mvp/seller/fulfillments/{fulfillment}/handover", new SecretRequest(pass.BackupCode)));
            var safeMonitoring = await x.Admin.GetStringAsync("/api/v1/admin-mvp/pickups"); Assert.DoesNotContain(pass.BackupCode, safeMonitoring); Assert.DoesNotContain(pass.OpaqueToken, safeMonitoring);
            clock.Offset = TimeSpan.FromHours(25);
            var activation = await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations", new SellerActivationRequest("admin-revenue-paid-activation", SellerActivationSource.Paid)));
            await AdminMvpSimulateQualifiedCapture(x, clock, activation.Id, true);
            var query = "?fromUtc=" + Uri.EscapeDataString(clock.GetUtcNow().AddDays(-2).ToString("O")) + "&untilUtc=" + Uri.EscapeDataString(clock.GetUtcNow().AddDays(1).ToString("O"));
            var dashboard = await Read<JsonElement>(await x.Admin.GetAsync("/api/v1/admin-mvp/dashboard" + query)); var money = dashboard.GetProperty("financial");
            Assert.Equal(15000, money.GetProperty("verifiedCustomerCollectionsMinor").GetInt64()); Assert.Equal(15000, money.GetProperty("recordedProductGmvMinor").GetInt64());
            Assert.Equal(10000, money.GetProperty("activationRevenueMinor").GetInt64()); Assert.Equal(0, money.GetProperty("syntheticProductCollectionsMinor").GetInt64()); Assert.Equal(0, dashboard.GetProperty("commissionMinor").GetInt64());
            var settlement = Assert.Single((await Read<PageResponse<AdminMvpSettlementView>>(await x.Admin.GetAsync("/api/v1/admin-mvp/settlements"))).Items);
            Assert.Equal(15000, settlement.FulfilledProductEntitlementEstimateMinor); Assert.Equal(0, settlement.UnfulfilledWithheldMinor); Assert.False(settlement.PayoutExecutionEnabled);
        } finally { await DisposeSellerMvp(x); }
    }
}
