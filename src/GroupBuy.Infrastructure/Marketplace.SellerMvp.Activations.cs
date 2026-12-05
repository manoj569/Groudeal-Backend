using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private SellerActivationView MvpActivationDto(SellerActivation a)
    {
        var now=clock.GetUtcNow();return new(a.Id,a.SellerId,a.Source,a.State,a.AmountMinor,"INR",a.DurationMinutes,a.PaymentExpiresAtUtc,a.VerifiedAtUtc,a.StartsAtUtc,a.EndsAtUtc,
            a.State==SellerActivationState.Active && a.StartsAtUtc<=now && a.EndsAtUtc>now)
            {EffectiveStatus=a.State==SellerActivationState.PendingPayment && a.PaymentExpiresAtUtc<=now?"PaymentExpired":a.State==SellerActivationState.Active && a.EndsAtUtc<=now?"Expired":a.State.ToString(),ServerTimeUtc=now};
    }
    private async Task MvpActivationSeller(Seller seller,CancellationToken ct)
    {CC(Eligible(seller) && await db.UsersProfile.AnyAsync(u=>u.Id==seller.OwnerUserId && u.Status==AccountStatus.Active,ct) && await db.SellerShops.AnyAsync(s=>s.SellerId==seller.Id && s.Publication==ShopPublication.Approved,ct),"verification_required","Approved reviewed shop required for activation.",409);}
    private void MvpGrantActivation(SellerActivation activation,DateTimeOffset now)
    {activation.State=SellerActivationState.Active;activation.VerifiedAtUtc=now;activation.StartsAtUtc=now;activation.EndsAtUtc=now.AddMinutes(activation.DurationMinutes);activation.UpdatedAt=now;}
    public async Task<SellerActivationView> CreateSellerActivation(Actor actor,SellerActivationRequest input,CancellationToken ct)
    {
        MvpMode();await MvpRequireFeature("Activation",ct);
        CC(input.Source is SellerActivationSource.Paid or SellerActivationSource.Trial,"invalid_activation","Promotions require authorized administration.");
        var result=await CommercialCommand(actor,"mvp_activation_create",input.IdempotencyKey,input,async()=>{
            var seller=await MvpSeller(actor,true,true,ct);await MvpActivationSeller(seller,ct);
            CC(await MvpEntitlementEnd(seller.Id,ct)==null,"activation_already_active","Current activation remains valid. Manual renewal is available after expiry.",409);
            var now=clock.GetUtcNow();CC(!await db.SellerActivations.AnyAsync(a=>a.SellerId==seller.Id && a.State==SellerActivationState.PendingPayment && a.PaymentExpiresAtUtc>now,ct),"activation_payment_pending","Recover the existing activation payment instead of creating another.",409);
            var settings=await db.SellerSettings.AsNoTracking().SingleAsync(x=>x.Id==SellerMvpSettings.Singleton,ct);
            if(input.Source==SellerActivationSource.Trial){await MvpRequireFeature("Trials",ct);CC(!await db.SellerActivations.AnyAsync(a=>a.SellerId==seller.Id && a.Source==SellerActivationSource.Trial,ct),"trial_already_used","The shop has already received its trial.",409);}
            var row=new SellerActivation{SellerId=seller.Id,RequestedByUserId=actor.UserId,Source=input.Source,
                AmountMinor=input.Source==SellerActivationSource.Paid?settings.DailyFeeMinor:0,DurationMinutes=input.Source==SellerActivationSource.Trial?settings.TrialMinutes:settings.DurationMinutes,
                State=SellerActivationState.PendingPayment,PaymentExpiresAtUtc=now.AddMinutes(10),CreatedAt=now,UpdatedAt=now};
            if(row.AmountMinor==0){if(row.Source==SellerActivationSource.Paid){row.Source=SellerActivationSource.Promotion;row.ReviewReference="authorized-zero-fee-policy";}MvpGrantActivation(row,now);}
            db.SellerActivations.Add(row);Audit(actor,row.AmountMinor==0?"SellerActivationGranted":"SellerActivationPaymentRequested",row);return row.Id;
        },ct);return MvpActivationDto(await db.SellerActivations.AsNoTracking().SingleAsync(a=>a.Id==result.Id && db.Sellers.Any(s=>s.Id==a.SellerId && s.OwnerUserId==actor.UserId),ct));
    }
    public async Task<SellerActivationView> GrantSellerActivation(Actor actor,Guid sellerId,SellerActivationGrantRequest input,CancellationToken ct)
    {
        Admin(actor);MvpMode();await MvpRequireFeature("Activation",ct);
        CC(input.Source is SellerActivationSource.Trial or SellerActivationSource.Promotion && input.DurationMinutes is >=1 and <=44640,"invalid_activation","Only explicit bounded free grants are allowed.");
        var result=await CommercialCommand(actor,"mvp_activation_grant",input.IdempotencyKey,new{sellerId,input},async()=>{
            var seller=await LockSeller(sellerId,ct);await MvpActivationSeller(seller,ct);
            CC(await MvpEntitlementEnd(seller.Id,ct)==null,"activation_already_active","Grant after the existing entitlement expires.",409);
            CC(!await db.SellerActivations.AnyAsync(a=>a.SellerId==sellerId && a.State==SellerActivationState.PendingPayment && a.PaymentExpiresAtUtc>clock.GetUtcNow(),ct),"activation_payment_pending","Resolve the existing pending activation payment first.",409);
            if(input.Source==SellerActivationSource.Trial){await MvpRequireFeature("Trials",ct);CC(!await db.SellerActivations.AnyAsync(a=>a.SellerId==sellerId && a.Source==SellerActivationSource.Trial,ct),"trial_already_used","Trial was already granted.",409);}
            var now=clock.GetUtcNow();var row=new SellerActivation{SellerId=sellerId,RequestedByUserId=actor.UserId,Source=input.Source,AmountMinor=0,DurationMinutes=input.DurationMinutes,PaymentExpiresAtUtc=now,CreatedAt=now,ReviewReference=CT(input.ReviewReference,200)};
            MvpGrantActivation(row,now);db.SellerActivations.Add(row);Audit(actor,"SellerActivationAdminGranted",row,CT(input.Reason,300));return row.Id;
        },ct);return MvpActivationDto(await db.SellerActivations.AsNoTracking().SingleAsync(a=>a.Id==result.Id,ct));
    }
    public async Task<PageResponse<SellerActivationView>> SellerActivationHistory(Actor actor,PageRequest page,Guid? adminSellerId,CancellationToken ct)
    {
        Page(page);Guid id;if(adminSellerId is {} requested){Admin(actor);id=requested;}else id=(await MvpSeller(actor,false,false,ct)).Id;
        var q=db.SellerActivations.AsNoTracking().Where(a=>a.SellerId==id);var rows=await q.OrderByDescending(a=>a.CreatedAt).ThenBy(a=>a.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new(rows.Select(MvpActivationDto).ToArray(),page.Page,page.PageSize,await q.CountAsync(ct));
    }
    public async Task<SellerActivationView> SellerActivationDetail(Actor actor,Guid id,CancellationToken ct)
    {
        var seller=await MvpSeller(actor,false,false,ct);return MvpActivationDto(await db.SellerActivations.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==id && a.SellerId==seller.Id,ct)??throw Missing());
    }
    public Task<bool> ReconcilePhonePeSellerActivation(PhonePeWebhookVerificationResult verification,IPhonePeReconciliationTransaction reconciliation,IPhonePePaymentLinkService links,CancellationToken ct=default)
    {
        if(verification.IsRefund)throw new InvalidOperationException("Expected activation payment verification.");
        return reconciliation.ExecuteAsync(verification,async token=>{
            var link=await links.FindAsync(verification.MerchantReferenceId,token)??throw Missing();
            CC(link.SellerActivationId!=null && link.PaymentOrderId==null && link.InstantOrderId==null && link.ExpectedAmountMinor==verification.AmountInPaise && link.Currency=="INR" && link.ProviderOrderId==verification.ProviderReferenceId,"invalid_payment_mapping","Activation payment does not match.");
            var snapshot=await db.SellerActivations.AsNoTracking().SingleAsync(a=>a.Id==link.SellerActivationId,token);var seller=await LockSeller(snapshot.SellerId,token);
            var activation=await db.SellerActivations.SingleAsync(a=>a.Id==snapshot.Id,token);await db.Entry(activation).ReloadAsync(token);
            CC(activation.Source==SellerActivationSource.Paid && activation.AmountMinor==link.ExpectedAmountMinor,"invalid_payment_mapping","Activation amount mismatch.");
            if(activation.VerifiedAtUtc!=null)return;
            var now=clock.GetUtcNow();
            if(verification.State==PhonePeVerificationState.Completed){
                await Advisory("seller-mvp-policy",token);
                var eligible=db.SellerMvpMode && await SellerMvpFeature("Activation",token) && activation.State==SellerActivationState.PendingPayment && activation.PaymentExpiresAtUtc>now && Eligible(seller) &&
                    await db.UsersProfile.AnyAsync(u=>u.Id==seller.OwnerUserId && u.Status==AccountStatus.Active,token) &&
                    await db.SellerShops.AnyAsync(s=>s.SellerId==seller.Id && s.Publication==ShopPublication.Approved,token) && await MvpEntitlementEnd(seller.Id,token)==null;
                if(eligible)MvpGrantActivation(activation,now);
                else{activation.State=SellerActivationState.RefundRequired;activation.VerifiedAtUtc=now;activation.UpdatedAt=now;}
                Audit(null,eligible?"SellerActivationPaymentVerified":"SellerActivationRefundRequired",activation);
            }else if(verification.State==PhonePeVerificationState.Failed && activation.State==SellerActivationState.PendingPayment){activation.State=SellerActivationState.Failed;activation.UpdatedAt=now;Audit(null,"SellerActivationPaymentFailed",activation);}
        },ct);
    }
}
