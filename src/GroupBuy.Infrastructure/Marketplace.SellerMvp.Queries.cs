using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public async Task<object> SellerMvpStockBalances(Actor actor,Guid id,CancellationToken ct)
    {
        var seller=await MvpSeller(actor,false,false,ct);CC(await db.Variants.AnyAsync(v=>v.Id==id && v.SellerId==seller.Id,ct),"not_found","Resource not found.",404);
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);var now=clock.GetUtcNow();
        var stock=await db.Inventories.AsNoTracking().SingleOrDefaultAsync(i=>i.ProductVariantId==id,ct);var moves=db.InventoryMovements.Where(m=>m.VariantId==id);
        var pendingInstant=await db.InstantOrders.Where(o=>o.ProductVariantId==id && o.Status==InstantOrderStatus.PendingPayment && o.ExpiresAtUtc>now).SumAsync(o=>(decimal?)o.Quantity,ct)??0;
        var pendingGroup=await db.PaymentOrders.Where(o=>o.CapturedAtUtc==null && o.ExpiresAtUtc>now && (o.State==PaymentState.Creating || o.State==PaymentState.Pending || o.State==PaymentState.Authorized) && db.Campaigns.Any(c=>c.Id==o.CampaignId && c.ProductVariantId==id && c.SellerMvpFixedPrice)).SumAsync(o=>(decimal?)o.Quantity,ct)??0;
        var free=await FreeInventory(id,ct);
        var legacyAllocated=await db.Campaigns.Where(c=>c.ProductVariantId==id && !c.SellerMvpFixedPrice).SumAsync(c=>(decimal?)c.CommittedQuantity,ct)??0;
        var result=new{VariantId=id,Version=stock?.Version??0,PhysicalOnHand=stock?.AvailableQuantity??0,AvailableStock=free,PendingReservedStock=pendingInstant+pendingGroup,
            ConfirmedAllocatedStock=(stock?.AvailableQuantity??0)-free-pendingInstant-pendingGroup-legacyAllocated,LegacyCampaignAllocatedStock=legacyAllocated,
            OpeningStock=await moves.Where(m=>m.Kind=="OpeningBalance" || m.Kind=="MigrationOpeningBalance").SumAsync(m=>(decimal?)m.Delta,ct)??0,
            RestockedQuantity=await moves.Where(m=>m.Kind=="Restock").SumAsync(m=>(decimal?)m.Delta,ct)??0,
            DamagedQuantity=-(await moves.Where(m=>m.Kind=="Damage").SumAsync(m=>(decimal?)m.Delta,ct)??0),
            AdjustedQuantity=await moves.Where(m=>m.Kind=="Adjustment").SumAsync(m=>(decimal?)m.Delta,ct)??0,
            FulfilledQuantity=-(await moves.Where(m=>m.Kind=="InstantFulfillment" || m.Kind=="GroupFulfillment" || m.Kind=="OfflineSale").SumAsync(m=>(decimal?)m.Delta,ct)??0),
            UnclassifiedLegacyNetMovement=await moves.Where(m=>m.Kind=="LegacyAdjustmentOrFulfillment").SumAsync(m=>(decimal?)m.Delta,ct)??0,ServerTimeUtc=now};
        await tx.CommitAsync(ct);return result;
    }
    public async Task<object> SellerMvpVerificationPackage(Actor actor,Guid sellerId,CancellationToken ct)
    {
        Admin(actor);var seller=await db.Sellers.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==sellerId,ct)??throw Missing();var shop=await db.SellerShops.AsNoTracking().SingleOrDefaultAsync(s=>s.SellerId==sellerId,ct)??throw Missing();
        Audit(actor,"SellerVerificationPackageRead",shop);await db.SaveChangesAsync(ct);
        return new{Shop=await MvpShopDto(seller,shop,ct),seller.SellerType,seller.ContactPhone,seller.ContactEmail,seller.FssaiRegistrationNumber,shop.TermsVersion,shop.TermsAcceptedAtUtc,shop.ReviewedEvidenceReference,
            VerificationReferences=shop.VerificationCiphertext.Length==0?(System.Text.Json.JsonElement?)null:System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(protection.CreateProtector("Groudeal.SellerVerification.v1",sellerId.ToString("N")).Unprotect(shop.VerificationCiphertext))};
    }
    public async Task<object> SellerMvpIssues(Actor actor,Guid? adminSellerId,PageRequest page,CancellationToken ct)
    {
        Page(page);Guid id;if(adminSellerId is {} adminId){Admin(actor);id=adminId;}else id=(await MvpSeller(actor,false,false,ct)).Id;
        var query=db.SellerIssues.AsNoTracking().Where(i=>i.SellerId==id);var rows=await query.OrderByDescending(i=>i.CreatedAt).ThenBy(i=>i.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new{Items=rows.Select(i=>new{i.Id,i.OrderId,i.Type,i.State,i.CreatedAt,Description=protection.CreateProtector("Groudeal.SellerIssue.v1",id.ToString("N")).Unprotect(i.DescriptionCiphertext)}),page.Page,page.PageSize,Total=await query.CountAsync(ct)};
    }
    public async Task<object> ReviewSellerMvpIssue(Actor actor,Guid id,SellerIssueStateRequest input,CancellationToken ct)
    {
        Admin(actor);await CommercialCommand(actor,"mvp_issue_review",input.IdempotencyKey,new{id,input},async()=>{
            var row=await db.SellerIssues.SingleOrDefaultAsync(i=>i.Id==id,ct)??throw Missing();await LockSeller(row.SellerId,ct);await db.Entry(row).ReloadAsync(ct);
            CC(row.State==input.ExpectedState,"version_conflict","Issue state changed.",409);
            CC(row.State=="Open" && input.State is "Reviewed" or "Closed" || row.State=="Reviewed" && input.State=="Closed","invalid_transition","Choose a valid issue review transition.");
            row.State=input.State;row.UpdatedAt=clock.GetUtcNow();Audit(actor,"SellerIssueReviewed",row,CT(input.Reason,300));return row.Id;
        },ct);var issue=await db.SellerIssues.AsNoTracking().SingleAsync(i=>i.Id==id,ct);return new{issue.Id,issue.State,issue.UpdatedAt};
    }
    public async Task<PageResponse<InventoryMovement>> AdminSellerMvpMovements(Actor actor,Guid sellerId,PageRequest page,CancellationToken ct)
    {
        Admin(actor);Page(page);var query=db.InventoryMovements.AsNoTracking().Where(m=>m.SellerId==sellerId);return new(await query.OrderByDescending(m=>m.CreatedAtUtc).ThenBy(m=>m.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct),page.Page,page.PageSize,await query.CountAsync(ct));
    }
    public async Task<object> PublicSellerMvpShop(Guid id,CancellationToken ct)
    {
        MvpMode();var seller=await db.Sellers.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==id && s.Status==ResourceStatus.Active && s.VerificationStatus==VerificationStatus.Approved && db.UsersProfile.Any(u=>u.Id==s.OwnerUserId && u.Status==AccountStatus.Active),ct)??throw Missing();
        var shop=await db.SellerShops.AsNoTracking().SingleOrDefaultAsync(s=>s.SellerId==id && s.Publication==ShopPublication.Approved,ct)??throw Missing();var view=await MvpShopDto(seller,shop,ct);
        var now=clock.GetUtcNow();var eligible=SellerMvpVisibility.AcquirableProducts(db).Where(p=>p.SellerId==id);
        var products=await (from p in eligible join v in db.Variants.AsNoTracking() on p.Id equals v.ProductId join policy in db.SellerVariantPolicies.AsNoTracking() on v.Id equals policy.VariantId
            where v.IsActive && policy.Publication==SellerProductPublication.Published && (policy.ExpiresAtUtc==null || policy.ExpiresAtUtc>now)
            && InventoryAvailability.Rows(db,now).Any(a=>a.VariantId==v.Id && a.Quantity>=policy.MinimumQuantity)
            select new{ProductId=p.Id,VariantId=v.Id,p.Name,v.VariantName,v.UnitOfMeasure,v.UnitQuantity,v.InstantUnitPrice,policy.MinimumQuantity,policy.QuantityIncrement,policy.Grade,policy.Quality,policy.Storage,policy.ManufacturedAtUtc,policy.ExpiresAtUtc,policy.PickupEnabled}).OrderBy(p=>p.Name).ThenBy(p=>p.VariantId).Take(100).ToArrayAsync(ct);
        var groups=new List<SellerFixedGroupView>();if(view.CanReceiveNewPurchases)foreach(var group in await db.Campaigns.AsNoTracking().Where(c=>c.SellerId==id && c.SellerMvpFixedPrice && c.Status==CampaignStatus.Open && c.ExpiresAtUtc>now).OrderBy(c=>c.ExpiresAtUtc).ThenBy(c=>c.Id).Take(100).ToArrayAsync(ct))groups.Add(await MvpGroupDto(group,ct));
        return new{Shop=view,Products=products,Groups=groups,DeliveryOperational=false,PickupFeeMinor=0,ServerTimeUtc=now};
    }
    public async Task<object> SellerMvpSummary(Actor actor,CancellationToken ct,DateTimeOffset? fromUtc=null,DateTimeOffset? untilUtc=null)
    {
        var seller=await MvpSeller(actor,false,false,ct);var now=clock.GetUtcNow();
        CC(fromUtc.HasValue==untilUtc.HasValue,"invalid_range","Supply both range boundaries or neither.");
        var local=now.ToOffset(TimeSpan.FromMinutes(330));var from=fromUtc?.ToUniversalTime()??new DateTimeOffset(local.Year,local.Month,local.Day,0,0,0,TimeSpan.FromMinutes(330)).ToUniversalTime();var until=untilUtc?.ToUniversalTime()??from.AddDays(1);
        CC(until>from && until-from<=TimeSpan.FromDays(93),"invalid_range","Choose a positive range of at most 93 days.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);
        var instant=db.InstantOrders.AsNoTracking().Where(o=>o.SellerId==seller.Id && o.CreatedAt>=from && o.CreatedAt<until);var counter=db.CounterReceipts.AsNoTracking().Where(r=>r.SellerId==seller.Id && r.CreatedAt>=from && r.CreatedAt<until);
        var group=db.PaymentOrders.AsNoTracking().Where(o=>o.CreatedAt>=from && o.CreatedAt<until && db.Campaigns.Any(c=>c.Id==o.CampaignId && c.SellerId==seller.Id));
        var instantGross=TierPricing.Minor(await instant.Where(o=>o.PaidAtUtc!=null).SumAsync(o=>(decimal?)o.TotalAmount,ct)??0);
        var groupReceived=await group.Where(o=>o.CapturedAtUtc!=null).SumAsync(o=>(long?)o.MaximumAmountMinor,ct)??0;
        var groupSales=await group.Where(o=>o.FinalAmountMinor>0).SumAsync(o=>o.FinalAmountMinor-o.DeliveryFeeMinor,ct)??0;
        var offline=counter.Where(r=>r.CampaignId==null && r.Evidence!=CounterEvidence.Tentative);var offlineGross=await offline.SumAsync(r=>(long?)r.AmountMinor,ct)??0;
        var pendingGroup=await group.Where(o=>o.CapturedAtUtc==null && o.ExpiresAtUtc>now && (o.State==PaymentState.Creating || o.State==PaymentState.Pending || o.State==PaymentState.Authorized)).SumAsync(o=>(long?)o.MaximumAmountMinor,ct)??0;
        var pendingInstant=TierPricing.Minor(await instant.Where(o=>o.Status==InstantOrderStatus.PendingPayment && o.ExpiresAtUtc>now).SumAsync(o=>(decimal?)o.TotalAmount,ct)??0);
        CC((decimal)groupSales+instantGross+offlineGross<=CommercialRules.MaximumMinor && (decimal)groupReceived+instantGross+offlineGross<=CommercialRules.MaximumMinor && (decimal)pendingGroup+pendingInstant<=CommercialRules.MaximumMinor,"summary_range_too_large","Use a narrower period to keep summary money within supported exact numeric limits.");
        var quantities=await db.Variants.AsNoTracking().Where(v=>v.SellerId==seller.Id).OrderBy(v=>v.Id).Select(v=>new{VariantId=v.Id,v.UnitOfMeasure,v.UnitQuantity,
            ConfirmedQuantity=(group.Where(o=>o.FinalAmountMinor>0 && o.State==PaymentState.Captured && db.Campaigns.Any(c=>c.Id==o.CampaignId && c.ProductVariantId==v.Id)).Sum(o=>(decimal?)o.Quantity)??0)+(instant.Where(o=>o.ProductVariantId==v.Id && (o.Status==InstantOrderStatus.Paid || o.Status==InstantOrderStatus.ReadyForPickup || o.Status==InstantOrderStatus.Completed)).Sum(o=>(decimal?)o.Quantity)??0),
            FulfilledQuantity=-(db.InventoryMovements.Where(m=>m.VariantId==v.Id && m.CreatedAtUtc>=from && m.CreatedAtUtc<until && (m.Kind=="OfflineSale" || m.Kind=="GroupFulfillment" || m.Kind=="InstantFulfillment")).Sum(m=>(decimal?)m.Delta)??0)}).ToArrayAsync(ct);
        var result=new{SellerId=seller.Id,ServerTimeUtc=now,FromUtc=from,UntilUtc=until,DefaultDayOffset="+05:30",PeriodBasis="OrderCreatedAt; current order monetary state. Fulfilled quantities use movement time. Not settlement accounting.",ActivationEndsAtUtc=await MvpEntitlementEnd(seller.Id,ct),
            OnlineOrders=await group.CountAsync(o=>o.CustomerId!=null,ct)+await instant.CountAsync(ct),OfflineSales=await offline.CountAsync(ct),WalkInCollections=await counter.CountAsync(r=>r.CampaignId!=null && r.Evidence!=CounterEvidence.Tentative,ct),
            GatewayGroupCapturedMinor=await group.Where(o=>o.CapturedAtUtc!=null && o.Provider!="seller_cash" && o.Provider!="seller_upi").SumAsync(o=>(long?)o.MaximumAmountMinor,ct)??0,
            SellerRecordedCollectedMinor=await counter.Where(r=>r.Evidence==CounterEvidence.SellerRecordedCash || r.Evidence==CounterEvidence.SellerRecordedUpi).SumAsync(r=>(long?)r.AmountMinor,ct)??0,
            InstantCapturedGrossMinor=instantGross,GrossProductSalesMinor=checked(groupSales+instantGross+offlineGross),ReceivedPaymentsMinor=checked(groupReceived+instantGross+offlineGross),PendingPaymentsMinor=checked(pendingGroup+pendingInstant),
            GroupRefundedMinor=await group.SumAsync(o=>(long?)o.RefundedMinor,ct)??0,
            InstantRefundedMinor=await db.PhonePeRefundLinks.Where(r=>r.Status==PhonePeRefundLinkStatus.Completed && db.PhonePePaymentLinks.Any(p=>p.Id==r.PhonePePaymentLinkId && instant.Any(o=>o.Id==p.InstantOrderId))).SumAsync(r=>(long?)r.AmountMinor,ct)??0,
            CancelledOrders=await instant.CountAsync(o=>o.CancelledAtUtc!=null,ct)+await group.CountAsync(o=>db.AuditLogs.Any(a=>a.EntityId==o.Id && a.EntityType==nameof(PaymentOrder) && a.Action=="PaymentOrderCancelled"),ct),
            DailyActivationFeeMinor=await db.SellerSettings.Select(s=>s.DailyFeeMinor).SingleAsync(ct),
            ActivationChargesMinor=await db.SellerActivations.Where(a=>a.SellerId==seller.Id && a.CreatedAt>=from && a.CreatedAt<until && a.Source==SellerActivationSource.Paid && a.VerifiedAtUtc!=null).SumAsync(a=>(long?)a.AmountMinor,ct)??0,
            DeliveryChargedMinor=await group.Where(o=>o.FinalAmountMinor>0).SumAsync(o=>(long?)o.DeliveryFeeMinor,ct)??0,Quantities=quantities,TentativeCounterEntries=await counter.CountAsync(r=>r.Evidence==CounterEvidence.Tentative,ct),
            PendingPickups=await db.Pickups.CountAsync(p=>p.SellerId==seller.Id && (p.Status==PickupStatus.Pending || p.Status==PickupStatus.ReadyForPickup),ct),
            SettlementEligibility="Successful fulfillment only; totals are not payout balances",CommissionMinor=0,PlatformFeeMinor=0};
        await tx.CommitAsync(ct);return result;
    }
    public async Task<object> CreateSellerMvpIssue(Actor actor,SellerIssueRequest input,CancellationToken ct)
    {
        var result=await CommercialCommand(actor,"mvp_support_issue",input.IdempotencyKey,input,async()=>{
            var seller=await MvpSeller(actor,true,false,ct);var type=CT(input.Type,50);var description=CT(input.Description,3000);
            if(input.OrderId is {} id)CC(await db.InstantOrders.AnyAsync(o=>o.Id==id && o.SellerId==seller.Id,ct) || await db.PaymentOrders.AnyAsync(o=>o.Id==id && db.Campaigns.Any(c=>c.Id==o.CampaignId && c.SellerId==seller.Id),ct) || await db.CounterReceipts.AnyAsync(r=>r.Id==id && r.SellerId==seller.Id,ct),"not_found","Resource not found.",404);
            var row=new SellerSupportIssue{SellerId=seller.Id,OrderId=input.OrderId,Type=type,DescriptionCiphertext=protection.CreateProtector("Groudeal.SellerIssue.v1",seller.Id.ToString("N")).Protect(description),CreatedAt=clock.GetUtcNow()};db.SellerIssues.Add(row);Audit(actor,"SellerSupportIssueCreated",row);return row.Id;
        },ct);return new{Id=result.Id,State="Open"};
    }
}
