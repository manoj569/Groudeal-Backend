using System.Security.Cryptography;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private async Task<SellerFixedGroupView> MvpGroupDto(GroupBuyCampaign c,CancellationToken ct)
    {
        var now=clock.GetUtcNow();
        return new(c.Id,c.ProductVariantId,c.SellerLocationId,c.Status==CampaignStatus.Open && c.ExpiresAtUtc<=now?"ExpiredAwaitingFinalization":c.Status.ToString(),c.TargetQuantity,c.ReservedQuantity,
            Math.Max(0,c.TargetQuantity-c.ReservedQuantity),TierPricing.Minor(c.GroupUnitPrice),c.ExpiresAtUtc,
            db.SellerMvpMode && c.Status==CampaignStatus.Open && c.ExpiresAtUtc>now && await SellerMvpFeature("Groups",ct) && await SellerMvpFeature("Pickup",ct) && await SellerMvpVisibility.AcquirableSellers(db).AnyAsync(s=>s.Id==c.SellerId,ct)
                && await db.Locations.AnyAsync(l=>l.Id==c.SellerLocationId && l.IsActive && l.IsPickupEnabled,ct)
                && await SellerMvpVisibility.AcquirableProducts(db).AnyAsync(p=>db.Variants.Any(v=>v.Id==c.ProductVariantId && v.ProductId==p.Id),ct)
                && await db.SellerVariantPolicies.AnyAsync(p=>p.VariantId==c.ProductVariantId && p.MinimumQuantity<=db.SellerSettings.Select(s=>s.MaximumPurchaseQuantity).Single() && p.Publication==SellerProductPublication.Published && (p.ExpiresAtUtc==null || p.ExpiresAtUtc>now),ct) && await FreeInventory(c.ProductVariantId,ct)>=c.MinimumReservationQuantity,
            await db.PaymentOrders.CountAsync(o=>o.CampaignId==c.Id && o.ReservationId!=null && o.CustomerId!=null,ct),
            await db.CounterReceipts.CountAsync(r=>r.CampaignId==c.Id && r.PaymentOrderId!=null,ct),now){StartsAtUtc=c.StartsAtUtc};
    }
    public async Task<SellerFixedGroupView> CreateSellerFixedGroup(Actor actor,SellerFixedGroupRequest input,CancellationToken ct)
    {
        MvpMode();var result=await CommercialCommand(actor,"mvp_group_create",input.IdempotencyKey,input,async()=>{
            var seller=await MvpSeller(actor,true,true,ct);await MvpNewSales(seller,"Groups",ct);
            await MvpRequireFeature("Pickup",ct);
            var variant=await db.Variants.SingleOrDefaultAsync(v=>v.Id==input.VariantId && v.SellerId==seller.Id && v.IsActive,ct)??throw Missing();
            CC(await PhysicalVariant(variant.Id,ct),"physical_group_required","Seller fixed-price groups require a physical product.");
            await MvpQuantity(variant.Id,input.MinimumGroupQuantity,ct,false);
            CC(await SellerMvpVisibility.AcquirableProducts(db).AnyAsync(p=>p.Id==variant.ProductId,ct),"product_unavailable","Product is unavailable.",409);
            CC(await db.Locations.AnyAsync(l=>l.Id==input.LocationId && l.SellerId==seller.Id && l.IsActive && l.IsPickupEnabled,ct),"pickup_unavailable","Choose the current pickup location.",409);
            var now=clock.GetUtcNow();var end=await MvpEntitlementEnd(seller.Id,ct);
            var start=input.StartsAtUtc?.ToUniversalTime()??now;
            var limits=await db.SellerSettings.AsNoTracking().SingleAsync(ct);
            CC(start>=now.AddMinutes(-5),"invalid_start","Choose now or a future group start.");if(start<now)start=now;
            CC(input.EndsAtUtc>start && input.EndsAtUtc<=end && input.EndsAtUtc<=start.AddMinutes(limits.MaximumGroupMinutes) && input.FulfillByUtc>input.EndsAtUtc && input.FulfillByUtc<=input.EndsAtUtc.AddHours(limits.MaximumFulfillmentHours),"invalid_deadline","Group must close within activation and the configured group and fulfillment limits.");
            CC(input.GroupUnitPriceMinor is >0 and <=CommercialRules.MaximumMinor && variant.InstantUnitPrice!=null && input.GroupUnitPriceMinor<=TierPricing.Minor(variant.InstantUnitPrice.Value),"invalid_price","Declare a positive group price no higher than the listed instant price.");
            CC(await FreeInventory(variant.Id,ct)>=input.MinimumGroupQuantity,"insufficient_stock","Threshold exceeds available inventory.",409);
            var policy=await db.SellerVariantPolicies.SingleAsync(p=>p.VariantId==variant.Id,ct);
            CC(policy.PickupEnabled,"pickup_required","Free pickup is mandatory for a seller group.");
            var area=(input.ServiceArea??"").Trim();if(area.Length>0)_=SupportedDealArea(area);
            var campaign=new GroupBuyCampaign{SellerId=seller.Id,ProductVariantId=variant.Id,SellerLocationId=input.LocationId,
                Title=variant.VariantName,Description="Seller-authorized fixed-price group",ReferenceUnitPrice=variant.InstantUnitPrice!.Value,
                GroupUnitPrice=input.GroupUnitPriceMinor/100m,TargetQuantity=input.MinimumGroupQuantity,MinimumReservationQuantity=policy.MinimumQuantity,
                MaximumReservationQuantity=1000000,StartsAtUtc=start,ExpiresAtUtc=input.EndsAtUtc.ToUniversalTime(),Status=start>now?CampaignStatus.Scheduled:CampaignStatus.Open,
                UsesTierPricing=true,SellerMvpFixedPrice=true,SellerMvpFulfillByUtc=input.FulfillByUtc.ToUniversalTime(),ServiceArea=area,CreatedAt=now,UpdatedAt=now};
            db.Campaigns.Add(campaign);db.PriceTiers.Add(new(){CampaignId=campaign.Id,Quantity=campaign.TargetQuantity,UnitPrice=campaign.GroupUnitPrice});Audit(actor,"SellerFixedGroupOpened",campaign);return campaign.Id;
        },ct);return await MvpGroupDto(await db.Campaigns.SingleAsync(c=>c.Id==result.Id,ct),ct);
    }
    public async Task<PageResponse<SellerFixedGroupView>> SellerFixedGroups(Actor actor,PageRequest page,CancellationToken ct)
    {
        var seller=await MvpSeller(actor,false,false,ct);Page(page);var q=db.Campaigns.AsNoTracking().Where(c=>c.SellerId==seller.Id && c.SellerMvpFixedPrice);
        var result=new List<SellerFixedGroupView>();foreach(var row in await q.OrderByDescending(c=>c.CreatedAt).ThenBy(c=>c.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct))result.Add(await MvpGroupDto(row,ct));
        return new(result,page.Page,page.PageSize,await q.CountAsync(ct));
    }
    public async Task<SellerFixedGroupView> PublicSellerFixedGroup(Guid sellerId,Guid id,CancellationToken ct)
    {
        MvpMode();CC(await db.Sellers.AnyAsync(s=>s.Id==sellerId && s.Status==ResourceStatus.Active && s.VerificationStatus==VerificationStatus.Approved && db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active),ct)
            && await db.SellerShops.AnyAsync(s=>s.SellerId==sellerId && s.Publication==ShopPublication.Approved,ct),"not_found","Resource not found.",404);
        return await MvpGroupDto(await db.Campaigns.AsNoTracking().SingleOrDefaultAsync(c=>c.Id==id && c.SellerId==sellerId && c.SellerMvpFixedPrice,ct)??throw Missing(),ct);
    }
    private async Task<SellerCounterReceiptView> MvpCounterDto(SellerCounterReceipt row,bool includeToken,CancellationToken ct)
    {
        var pickup=JsonSerializer.Deserialize<PickupResponse>(row.PickupSnapshotJson)!;
        var status=row.Evidence==CounterEvidence.Tentative?"Tentative":row.CampaignId==null?"Collected":(await db.PaymentOrders.Where(o=>o.Id==row.PaymentOrderId).Select(o=>(PaymentState?)o.State).SingleOrDefaultAsync(ct))?.ToString()??"Unavailable";
        var now=clock.GetUtcNow();var campaign=await db.Campaigns.AsNoTracking().Where(c=>c.Id==row.CampaignId).Select(c=>new{c.Status,c.ExpiresAtUtc}).SingleOrDefaultAsync(ct);
        var fulfillment=await (from f in db.OrderFulfillments.AsNoTracking() join p in db.Pickups on f.PickupId equals p.Id where f.PaymentOrderId==row.PaymentOrderId
            select new{f.Id,f.State,f.ChoiceConfirmed,f.RedeemedAtUtc,f.LockedUntilUtc,f.SecretIssuedAtUtc,p.DeadlineUtc}).SingleOrDefaultAsync(ct);
        var canIssue=fulfillment!=null && fulfillment.ChoiceConfirmed && fulfillment.RedeemedAtUtc==null && fulfillment.DeadlineUtc>now &&
            FulfillmentRules.PassReady(fulfillment.State,OrderFulfillmentMode.SellerPickup) && (fulfillment.LockedUntilUtc==null || fulfillment.LockedUntilUtc<=now) && (fulfillment.SecretIssuedAtUtc==null || fulfillment.SecretIssuedAtUtc<=now.AddMinutes(-1)) && status==PaymentState.Captured.ToString() && campaign?.Status is CampaignStatus.Successful or CampaignStatus.Preparing or CampaignStatus.ReadyForFulfillment &&
            !await db.PaymentRefunds.AnyAsync(r=>r.PaymentOrderId==row.PaymentOrderId && r.State!=RefundState.Completed,ct) && await db.Sellers.AnyAsync(s=>s.Id==row.SellerId && s.Status==ResourceStatus.Active && s.VerificationStatus==VerificationStatus.Approved && db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active),ct);
        return new(row.Id,row.Version,row.SellerId,row.CampaignId,row.PaymentOrderId,row.InstantOrderId,row.VariantId,row.Quantity,row.UnitPriceMinor,row.AmountMinor,"INR",row.Evidence,status,false,
            includeToken?protection.CreateProtector("Groudeal.CounterReceipt.v1",row.Id.ToString("N")).Unprotect(row.AccessTokenCiphertext):null,pickup,row.CreatedAt)
            {GroupStatus=campaign==null?null:campaign.Status==CampaignStatus.Open && campaign.ExpiresAtUtc<=now?"ExpiredAwaitingFinalization":campaign.Status.ToString(),FulfillmentId=fulfillment?.Id,FulfillmentState=fulfillment?.State,CanRequestPickupPass=canIssue,
                PrivateCustomerReference=includeToken && row.PrivateReferenceCiphertext!=null?protection.CreateProtector("Groudeal.CounterPrivateReference.v1",row.SellerId.ToString("N")).Unprotect(row.PrivateReferenceCiphertext):null};
    }
    public async Task<SellerCounterReceiptView> RecordSellerCounterPurchase(Actor actor,SellerCounterRequest input,CancellationToken ct)
    {
        MvpMode();CC(input.CustomerId==null,"customer_consent_required","Registered customers must use their own authenticated checkout.",400);
        CC(input.ExistingFulfillmentId==null,"use_existing_fulfillment","Use the existing secure pickup workflow for reserved purchases; do not record another sale.",409);
        CC(input.Evidence is CounterEvidence.Tentative or CounterEvidence.SellerRecordedCash or CounterEvidence.SellerRecordedUpi,"invalid_evidence","Only provider reconciliation can assert gateway verification.");
        CC(input.Evidence==CounterEvidence.Tentative || input.AttestActualCollection,"collection_attestation_required","Confirm actual collection before recording payment.");
        var result=await CommercialCommand(actor,"mvp_counter_purchase",input.IdempotencyKey,input,async()=>{
            var seller=await MvpSeller(actor,true,true,ct);await MvpNewSales(seller,input.GroupId==null?"OfflineSales":"WalkIn",ct);
            var variant=await db.Variants.SingleOrDefaultAsync(v=>v.Id==input.VariantId && v.SellerId==seller.Id && v.IsActive,ct)??throw Missing();
            await MvpQuantity(input.VariantId,input.Quantity,ct);
            CC(await PhysicalVariant(variant.Id,ct) && await SellerMvpVisibility.AcquirableProducts(db).AnyAsync(p=>p.Id==variant.ProductId,ct),"product_unavailable","Available physical product required.",409);
            GroupBuyCampaign? group=null;
            if(input.GroupId is {} gid){await MvpRequireFeature("Groups",ct);await MvpRequireFeature("Pickup",ct);group=await LockCampaign(gid,ct);CC(group.SellerId==seller.Id && group.ProductVariantId==variant.Id && group.SellerMvpFixedPrice,"not_found","Resource not found.",404);CC(group.Status==CampaignStatus.Open && group.ExpiresAtUtc>clock.GetUtcNow(),"group_closed","Group no longer accepts participants.",409);if(group.ReservedQuantity==0 && input.Quantity>=group.TargetQuantity)await MvpRequireFeature("Bulk",ct);}
            var price=group==null?input.OfflineUnitPriceMinor:TierPricing.Minor(group.GroupUnitPrice);
            CC(price is >0 and <=CommercialRules.MaximumMinor,"invalid_price","A positive explicit offline price is required.");
            CC(input.OfflineUnitPriceMinor==null || group==null || input.OfflineUnitPriceMinor==price,"price_mismatch","Group price is fixed.");
            var amountValue=decimal.Round(price!.Value*input.Quantity,0,MidpointRounding.AwayFromZero);CC(amountValue>0 && amountValue<=CommercialRules.MaximumMinor,"invalid_amount","Amount must be positive and fit supported money limits.");var amount=(long)amountValue;
            var reference=input.PaymentReference==null?null:CT(input.PaymentReference,100);
            if(input.Evidence==CounterEvidence.SellerRecordedUpi){CC(reference!=null,"payment_reference_required","Record the actual UPI reference.");await Advisory("seller-upi:"+seller.Id+":"+reference,ct);CC(!await db.CounterReceipts.AnyAsync(r=>r.SellerId==seller.Id && r.Evidence==CounterEvidence.SellerRecordedUpi && r.PaymentReference==reference,ct),"duplicate_payment_reference","This collection was already recorded.",409);}
            CC(group==null || input.LocationId==null || input.LocationId==group.SellerLocationId,"pickup_location_mismatch","A group retains its declared pickup location.");
            var choices=await db.Locations.Where(l=>l.SellerId==seller.Id && (group==null?l.IsActive && l.IsPickupEnabled && (input.LocationId==null || l.Id==input.LocationId):l.Id==group.SellerLocationId)).Take(2).ToArrayAsync(ct);
            if(choices.Length==0)throw Missing();CC(choices.Length==1,"pickup_location_required","Choose one current owned pickup location.",409);var location=choices[0];
            CC(location.IsActive && location.IsPickupEnabled,"pickup_unavailable","The group pickup location is no longer accepting new commitments.",409);
            var now=clock.GetUtcNow();var receipt=new SellerCounterReceipt{SellerId=seller.Id,CampaignId=group?.Id,VariantId=variant.Id,Quantity=input.Quantity,UnitPriceMinor=price.Value,AmountMinor=amount,Evidence=input.Evidence,PaymentReference=reference,
                PickupSnapshotJson=JsonSerializer.Serialize(new PickupResponse(location.Id,location.AddressLine1,location.AddressLine2,location.Area,location.City,location.State,location.PostalCode)),CreatedAt=now,UpdatedAt=now};
            var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));receipt.AccessTokenHash=Digest(token);receipt.AccessTokenCiphertext=protection.CreateProtector("Groudeal.CounterReceipt.v1",receipt.Id.ToString("N")).Protect(token);
            if(input.PrivateCustomerReference!=null)receipt.PrivateReferenceCiphertext=protection.CreateProtector("Groudeal.CounterPrivateReference.v1",seller.Id.ToString("N")).Protect(CT(input.PrivateCustomerReference,200));
            db.CounterReceipts.Add(receipt);
            if(input.Evidence!=CounterEvidence.Tentative){
                CC(await FreeInventory(variant.Id,ct)>=input.Quantity,"insufficient_stock","Quantity exceeds shared available inventory.",409);
                if(group==null){var stock=await db.Inventories.SingleAsync(i=>i.ProductVariantId==variant.Id,ct);stock.AvailableQuantity-=input.Quantity;stock.Version++;stock.UpdatedAt=now;await MvpInventoryContext(actor,"OfflineSale",receipt.Id,ct);}
                else{
                    var reservation=new GroupBuyReservation{CampaignId=group.Id,CustomerUserId=null,Quantity=input.Quantity,UnitPriceSnapshot=group.GroupUnitPrice,TotalPriceSnapshot=amount/100m,IdempotencyKey="counter-"+receipt.Id.ToString("N"),Status=ReservationStatus.Active,CreatedAt=now};db.Reservations.Add(reservation);
                    var payment=new PaymentOrder{CampaignId=group.Id,CustomerId=null,ReservationId=reservation.Id,Quantity=input.Quantity,MaximumUnitPrice=group.GroupUnitPrice,MaximumAmountMinor=amount,State=PaymentState.Captured,
                        Provider=input.Evidence==CounterEvidence.SellerRecordedCash?"seller_cash":"seller_upi",ProviderPaymentId=receipt.Id.ToString("N"),IdempotencyKey="counter-"+receipt.Id.ToString("N"),ExpiresAtUtc=group.ExpiresAtUtc,CapturedAtUtc=now,ReconciledAtUtc=now,FulfillmentMode=OrderFulfillmentMode.SellerPickup,CreatedAt=now};
                    db.PaymentOrders.Add(payment);receipt.PaymentOrderId=payment.Id;group.ReservedQuantity+=input.Quantity;group.CommittedQuantity+=input.Quantity;group.UpdatedAt=now;
                    if(group.ReservedQuantity>=group.TargetQuantity){group.TransitionTo(CampaignStatus.MinimumReached);await db.SaveChangesAsync(ct);await FinalizeLocked(actor,seller,group,now,ct);}
                }
            }
            Audit(actor,input.Evidence==CounterEvidence.Tentative?"SellerCounterTentativeRecorded":"SellerCounterCollectionRecorded",receipt);return receipt.Id;
        },ct);return await SellerCounterReceipt(actor,result.Id,ct);
    }
    public async Task<SellerCounterReceiptView> SellerCounterReceipt(Actor actor,Guid id,CancellationToken ct)
    {var seller=await MvpSeller(actor,false,false,ct);return await MvpCounterDto(await db.CounterReceipts.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id && r.SellerId==seller.Id,ct)??throw Missing(),true,ct);}
    public async Task<PageResponse<SellerCounterReceiptView>> SellerCounterReceipts(Actor actor,PageRequest page,CancellationToken ct)
    {
        var seller=await MvpSeller(actor,false,false,ct);Page(page);var query=db.CounterReceipts.AsNoTracking().Where(r=>r.SellerId==seller.Id);var rows=await query.OrderByDescending(r=>r.CreatedAt).ThenBy(r=>r.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        var results=new List<SellerCounterReceiptView>();foreach(var row in rows)results.Add(await MvpCounterDto(row,false,ct));return new(results,page.Page,page.PageSize,await query.CountAsync(ct));
    }
    public async Task<SellerCounterReceiptView> GuestCounterReceipt(Guid id,string token,CancellationToken ct)
    {CC(token is {Length:64} && token.All(Uri.IsHexDigit),"not_found","Resource not found.",404);var hash=Digest(token);return await MvpCounterDto(await db.CounterReceipts.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id && r.AccessTokenHash==hash,ct)??throw Missing(),false,ct);}
    public async Task<FulfillmentPass> GuestCounterPass(Guid id,SecretRequest input,CancellationToken ct)
    {
        CC(input.Secret is {Length:64} && input.Secret.All(Uri.IsHexDigit),"not_found","Resource not found.",404);var hash=Digest(input.Secret);
        var receipt=await db.CounterReceipts.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id && r.AccessTokenHash==hash && r.PaymentOrderId!=null,ct)??throw Missing();
        await using var tx=await db.Database.BeginTransactionAsync(ct);var(s,c)=await LockFinancialCampaign(receipt.CampaignId!.Value,ct);
        var order=await db.PaymentOrders.SingleAsync(o=>o.Id==receipt.PaymentOrderId && o.CustomerId==null,ct);
        var fulfillment=await db.OrderFulfillments.SingleOrDefaultAsync(f=>f.PaymentOrderId==order.Id,ct)??throw Missing();var pickup=await db.Pickups.SingleAsync(p=>p.Id==fulfillment.PickupId,ct);
        await RequireFulfillable(fulfillment,order,pickup,c,s,ct);var result=await IssueFinancialPass(null,fulfillment,order,pickup,clock.GetUtcNow(),ct);await tx.CommitAsync(ct);return result;
    }
    public async Task<object> RecordSellerManualRefund(Actor actor,Guid id,SellerManualRefundRequest input,CancellationToken ct)
    {
        CC(input.AttestMoneyReturned,"refund_attestation_required","Confirm actual return of funds.");var reference=CT(input.PaymentReference,100);
        await CommercialCommand(actor,"mvp_manual_refund",input.IdempotencyKey,new{id,input},async()=>{
            var seller=await MvpSeller(actor,true,false,ct);var refund=await db.PaymentRefunds.SingleOrDefaultAsync(r=>r.Id==id,ct)??throw Missing();
            var order=await db.PaymentOrders.SingleAsync(o=>o.Id==refund.PaymentOrderId,ct);var campaign=await LockCampaign(order.CampaignId,ct);
            CC(campaign.SellerId==seller.Id && order.Provider is "seller_cash" or "seller_upi","not_found","Resource not found.",404);
            CC(refund.State==RefundState.ManualRequired,"refund_unavailable","Refund is not awaiting seller-recorded return.",409);
            refund.State=RefundState.Completed;refund.ProviderRefundId="seller-recorded:"+reference;refund.UpdatedAt=clock.GetUtcNow();order.RefundedMinor+=refund.AmountMinor;
            order.State=order.RefundedMinor>=order.MaximumAmountMinor?PaymentState.Refunded:PaymentState.Captured;Audit(actor,"SellerManualRefundAttested",refund);return refund.Id;
        },ct);return new{Id=id,State="Completed",Evidence="SellerRecordedReturn",GatewayVerified=false};
    }
}
