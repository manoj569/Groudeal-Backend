using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Theory]
    [InlineData(false,false)] [InlineData(true,false)] [InlineData(false,true)]
    public async Task SellerMvp_paid_activation_requires_verified_amount_and_late_capture_uses_existing_refund_rail(bool late,bool failed)
    {
        var clock=new CommercialClock();var x=await SellerMvpSetup(clock:clock);try{
            clock.Offset=TimeSpan.FromHours(25);
            var activation=await Read<SellerActivationView>(await x.Seller.PostAsJsonAsync("/api/v1/seller-mvp/me/activations",new SellerActivationRequest("paid-activation-intent",SellerActivationSource.Paid)));
            Assert.Equal(10000,activation.AmountMinor);Assert.Equal(SellerActivationState.PendingPayment,activation.State);Assert.Null(activation.StartsAtUtc);
            var options=Options.Create(new PhonePeOptions{Enabled=true,Environment="UAT",ClientId="SYNTHETIC-TEST-CLIENT",ClientSecret="SYNTHETIC-TEST-SECRET",ClientVersion=1});
            var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["PhonePe:MerchantAccountId"]="SYNTHETIC-TEST-MERCHANT"}).Build();
            var provider="SYNTHETIC-"+Guid.NewGuid().ToString("N");string merchant;
            await using(var scope=x.Factory.Services.CreateAsyncScope()){
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var links=new PhonePePaymentLinkService(db,clock,config,options);
                var mapping=await links.CreateForSellerActivationAsync(activation.Id);merchant=mapping.MerchantOrderId;await links.BindProviderOrderAsync(merchant,provider);
                Assert.Null(mapping.PaymentOrderId);Assert.Null(mapping.InstantOrderId);Assert.Equal(activation.Id,mapping.SellerActivationId);
            }
            if(late)clock.Offset+=TimeSpan.FromMinutes(11);
            async Task<PhonePeWebhookVerificationResult> Verify(string reference,string providerReference,bool refund)
            {
                await using var scope=x.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var inbox=new PhonePeWebhookInboxService(db,clock);await inbox.EnqueueAsync(new(){Event=refund?PhonePeWebhookEvents.RefundCompleted:failed?PhonePeWebhookEvents.OrderFailed:PhonePeWebhookEvents.OrderCompleted,
                    Payload=new(){MerchantOrderId=merchant,OriginalMerchantOrderId=refund?merchant:null,MerchantRefundId=refund?reference:null,OrderId=refund?null:providerReference,RefundId=refund?providerReference:null,Amount=10000,State=failed?"FAILED":"COMPLETED"}});
                var lease=await new PhonePeWebhookLeaseService(db,clock).AcquireAsync();Assert.NotNull(lease);
                return new(lease.InboxId,lease.LeaseToken,refund,reference,providerReference,10000,failed?PhonePeVerificationState.Failed:PhonePeVerificationState.Completed,failed?"FAILED":"COMPLETED");
            }
            var verification=await Verify(merchant,provider,false);
            await using(var scope=x.Factory.Services.CreateAsyncScope()){
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var service=scope.ServiceProvider.GetRequiredService<Marketplace>();var links=new PhonePePaymentLinkService(db,clock,config,options);var transaction=new PhonePeReconciliationTransaction(db,clock,options);
                var error=await Assert.ThrowsAsync<BusinessException>(()=>service.ReconcilePhonePeSellerActivation(verification with{AmountInPaise=9999},transaction,links));Assert.Equal("invalid_payment_mapping",error.Code);
            }
            await using(var scope=x.Factory.Services.CreateAsyncScope()){
                var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var service=scope.ServiceProvider.GetRequiredService<Marketplace>();var links=new PhonePePaymentLinkService(db,clock,config,options);var transaction=new PhonePeReconciliationTransaction(db,clock,options);
                Assert.True(await service.ReconcilePhonePeSellerActivation(verification,transaction,links));Assert.False(await service.ReconcilePhonePeSellerActivation(verification,transaction,links));
                var saved=await db.SellerActivations.AsNoTracking().SingleAsync(a=>a.Id==activation.Id);Assert.Equal(failed?SellerActivationState.Failed:late?SellerActivationState.RefundRequired:SellerActivationState.Active,saved.State);
                if(!late && !failed){Assert.Equal(TimeSpan.FromHours(24),saved.EndsAtUtc-saved.StartsAtUtc);Assert.Equal(saved.VerifiedAtUtc,saved.StartsAtUtc);}
                else Assert.Null(saved.StartsAtUtc);
            }
            if(late){
                PhonePeRefundLink refund;
                await using(var scope=x.Factory.Services.CreateAsyncScope()){
                    var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var links=new PhonePePaymentLinkService(db,clock,config,options);
                    var refunds=new PhonePeRefundLinkService(db,clock,links,new RecoveryScanStatus(provider,10000,"COMPLETED"));refund=await refunds.CreateForSellerActivationAsync(activation.Id);
                    Assert.Equal(refund.Id,(await refunds.CreateForSellerActivationAsync(activation.Id)).Id);Assert.Equal(10000,refund.AmountMinor);
                }
                var verifiedRefund=await Verify(refund.MerchantRefundId,"SYNTHETIC-REFUND-"+Guid.NewGuid().ToString("N"),true);
                await using var check=x.Factory.Services.CreateAsyncScope();var checkDb=check.ServiceProvider.GetRequiredService<MarketplaceDb>();
                var refundLinks=new PhonePeRefundLinkService(checkDb,clock,new PhonePePaymentLinkService(checkDb,clock,config,options),new RecoveryScanStatus(provider,10000,"COMPLETED"));
                Assert.True(await check.ServiceProvider.GetRequiredService<Marketplace>().ReconcilePhonePeRefundAsync(verifiedRefund,new PhonePeReconciliationTransaction(checkDb,clock,options),refundLinks));
                Assert.Equal(SellerActivationState.Refunded,(await checkDb.SellerActivations.AsNoTracking().SingleAsync(a=>a.Id==activation.Id)).State);
            }
        }finally{await DisposeSellerMvp(x);}
    }
}
