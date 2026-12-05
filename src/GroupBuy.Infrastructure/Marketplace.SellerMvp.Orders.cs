using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private IQueryable<SellerMvpOrderView> MvpOrderRows(Guid? sellerId,DateTimeOffset now,Guid? customerId=null)
    {
        var groups=from o in db.PaymentOrders.AsNoTracking()
            join c in db.Campaigns on o.CampaignId equals c.Id
            join v in db.Variants on c.ProductVariantId equals v.Id
            join p in db.Products on v.ProductId equals p.Id
            join fulfillment in db.OrderFulfillments on o.Id equals fulfillment.PaymentOrderId into fulfillmentRows
            from f in fulfillmentRows.DefaultIfEmpty()
            where (sellerId==null || c.SellerId==sellerId) && (customerId==null || o.CustomerId==customerId)
            select new SellerMvpOrderView{
                Id=o.Id,Source=SellerMvpOrderSource.GroupBuy,VariantId=v.Id,GroupId=c.Id,PaymentOrderId=o.Id,ReservationId=o.ReservationId,InstantOrderId=null,
                CounterReceiptId=db.CounterReceipts.Where(r=>r.PaymentOrderId==o.Id).Select(r=>(Guid?)r.Id).SingleOrDefault(),FulfillmentId=f==null?null:f.Id,PickupId=f==null?null:f.PickupId,
                ProductName=p.Name,VariantName=v.VariantName,Unit=v.UnitOfMeasure,UnitQuantity=v.UnitQuantity,Quantity=o.Quantity,UnitPriceMinor=(long)(o.MaximumUnitPrice*100),AmountMinor=o.FinalAmountMinor??o.MaximumAmountMinor,
                DeliveryFeeMinor=o.DeliveryFeeMinor,RefundedMinor=o.RefundedMinor,Currency="INR",
                Status=o.State==PaymentState.RefundPending || o.State==PaymentState.Refunded?"RefundRelated":o.FinalAmountMinor==0 || o.State==PaymentState.Failed || o.State==PaymentState.Expired || o.CapturedAtUtc==null && o.ExpiresAtUtc<=now?"Cancelled":
                    f==null?"GroupForming":f.State==FulfillmentState.Delivered?"Completed":f.State==FulfillmentState.Preparing?"Preparing":f.State==FulfillmentState.ReadyForCollection?"Ready":f.State==FulfillmentState.CollectedFromSeller?"CollectedFromSeller":f.State==FulfillmentState.OutForDelivery?"OutForDelivery":f.State==FulfillmentState.DeliveryFailed?"DeliveryFailed":f.State==FulfillmentState.RescheduleRequired?"RescheduleRequired":f.State==FulfillmentState.Cancelled || f.State==FulfillmentState.RefundRequired?"RefundRelated":"Confirmed",
                PaymentStatus=o.State==PaymentState.Refunded?"Refunded":o.State==PaymentState.RefundPending?"RefundPending":o.State==PaymentState.Captured?"Captured":o.State==PaymentState.Failed?"Failed":o.State==PaymentState.Expired || o.ExpiresAtUtc<=now && o.CapturedAtUtc==null?"Expired":o.State==PaymentState.Authorized?"Authorized":o.State==PaymentState.Creating?"Creating":"Pending",
                PaymentEvidence=o.Provider=="seller_cash"?"SellerRecordedCash":o.Provider=="seller_upi"?"SellerRecordedUpi":o.Provider=="Sandbox"?"Sandbox":o.CapturedAtUtc!=null?"GatewayVerified":"GatewayUnverified",
                FulfillmentKind=p.ProductType!=ProductType.Physical?"seller_redemption":o.FulfillmentMode==OrderFulfillmentMode.FounderDelivery?"founder_delivery":"seller_pickup",
                IsGuest=o.CustomerId==null,IsGatewayVerified=o.CapturedAtUtc!=null && o.Provider!="seller_cash" && o.Provider!="seller_upi" && o.Provider!="Sandbox",
                IsSandbox=o.Provider=="Sandbox" || db.PhonePePaymentLinks.Any(link=>link.PaymentOrderId==o.Id && link.Environment=="UAT"),
                IsCancelled=o.FinalAmountMinor==0 || o.State==PaymentState.Failed || o.State==PaymentState.Expired || o.CapturedAtUtc==null && o.ExpiresAtUtc<=now,
                CountsAsCommitted=o.CapturedAtUtc!=null && db.Reservations.Any(r=>r.Id==o.ReservationId && (r.Status==ReservationStatus.Active || r.Status==ReservationStatus.Completed)),IsBulkBuy=c.SellerMvpFixedPrice && o.Quantity>=c.TargetQuantity,CreatedAtUtc=o.CreatedAt};
        var instant=from o in db.InstantOrders.AsNoTracking()
            join v in db.Variants on o.ProductVariantId equals v.Id join p in db.Products on v.ProductId equals p.Id
            where (sellerId==null || o.SellerId==sellerId) && (customerId==null || o.CustomerId==customerId)
            select new SellerMvpOrderView{
                Id=o.Id,Source=o.SourceKind==DirectOrderSource.Demand?SellerMvpOrderSource.Demand:SellerMvpOrderSource.InstantBuy,VariantId=v.Id,GroupId=null,PaymentOrderId=null,ReservationId=null,InstantOrderId=o.Id,CounterReceiptId=null,FulfillmentId=null,PickupId=null,
                ProductName=p.Name,VariantName=v.VariantName,Unit=v.UnitOfMeasure,UnitQuantity=v.UnitQuantity,Quantity=o.Quantity,UnitPriceMinor=(long)(o.UnitPriceSnapshot*100),AmountMinor=(long)(o.TotalAmount*100),DeliveryFeeMinor=0,
                RefundedMinor=db.PhonePeRefundLinks.Where(r=>r.Status==PhonePeRefundLinkStatus.Completed && db.PhonePePaymentLinks.Any(link=>link.Id==r.PhonePePaymentLinkId && link.InstantOrderId==o.Id)).Sum(r=>(long?)r.AmountMinor)??0,Currency=o.Currency,
                Status=o.Status==InstantOrderStatus.RefundPending || o.Status==InstantOrderStatus.Refunded?"RefundRelated":o.Status==InstantOrderStatus.Cancelled || o.Status==InstantOrderStatus.Expired || o.Status==InstantOrderStatus.PendingPayment && o.ExpiresAtUtc<=now?"Cancelled":o.Status==InstantOrderStatus.Completed?"Completed":o.Status==InstantOrderStatus.ReadyForPickup?"Ready":o.Status==InstantOrderStatus.PendingPayment?"PendingPayment":o.PreparationStartedAtUtc!=null?"Preparing":"Confirmed",
                PaymentStatus=o.Status==InstantOrderStatus.Refunded?"Refunded":o.Status==InstantOrderStatus.RefundPending?"RefundPending":o.PaidAtUtc!=null?"Captured":o.Status==InstantOrderStatus.Cancelled?"Cancelled":o.Status==InstantOrderStatus.Expired || o.ExpiresAtUtc<=now?"Expired":"Pending",
                PaymentEvidence=o.PaidAtUtc!=null && db.PhonePePaymentLinks.Any(link=>link.InstantOrderId==o.Id && link.ProviderOrderId!=null)?"GatewayVerified":o.PaidAtUtc!=null?"RecordedPaid":"GatewayUnverified",
                FulfillmentKind=p.ProductType!=ProductType.Physical?"seller_redemption":"seller_pickup",IsGuest=false,
                IsGatewayVerified=o.PaidAtUtc!=null && db.PhonePePaymentLinks.Any(link=>link.InstantOrderId==o.Id && link.ProviderOrderId!=null),IsSandbox=db.PhonePePaymentLinks.Any(link=>link.InstantOrderId==o.Id && link.Environment=="UAT"),
                IsCancelled=o.Status==InstantOrderStatus.Cancelled || o.Status==InstantOrderStatus.Expired || o.Status==InstantOrderStatus.PendingPayment && o.ExpiresAtUtc<=now,
                CountsAsCommitted=o.PaidAtUtc!=null && (o.Status==InstantOrderStatus.Paid || o.Status==InstantOrderStatus.ReadyForPickup || o.Status==InstantOrderStatus.Completed),IsBulkBuy=false,CreatedAtUtc=o.CreatedAt};
        // Linked group receipts are represented by their existing PaymentOrder above exactly once.
        var counter=from r in db.CounterReceipts.AsNoTracking()
            join v in db.Variants on r.VariantId equals v.Id join p in db.Products on v.ProductId equals p.Id
            where customerId==null && (sellerId==null || r.SellerId==sellerId) && r.PaymentOrderId==null && r.InstantOrderId==null
            select new SellerMvpOrderView{
                Id=r.Id,Source=r.CampaignId==null?SellerMvpOrderSource.OfflineSale:SellerMvpOrderSource.TentativeWalkIn,VariantId=v.Id,GroupId=r.CampaignId,PaymentOrderId=null,ReservationId=null,InstantOrderId=null,CounterReceiptId=r.Id,FulfillmentId=null,PickupId=null,
                ProductName=p.Name,VariantName=v.VariantName,Unit=v.UnitOfMeasure,UnitQuantity=v.UnitQuantity,Quantity=r.Quantity,UnitPriceMinor=r.UnitPriceMinor,AmountMinor=r.AmountMinor,DeliveryFeeMinor=0,RefundedMinor=0,Currency="INR",
                Status=r.Evidence==CounterEvidence.Tentative?"Tentative":"Completed",PaymentStatus=r.Evidence==CounterEvidence.Tentative?"Uncollected":"SellerRecordedCollection",
                PaymentEvidence=r.Evidence==CounterEvidence.SellerRecordedCash?"SellerRecordedCash":r.Evidence==CounterEvidence.SellerRecordedUpi?"SellerRecordedUpi":"Tentative",
                FulfillmentKind="seller_pickup",IsGuest=true,IsGatewayVerified=false,IsSandbox=false,IsCancelled=false,CountsAsCommitted=r.Evidence!=CounterEvidence.Tentative,IsBulkBuy=false,CreatedAtUtc=r.CreatedAt};
        var legacy=from r in db.Reservations.AsNoTracking() join c in db.Campaigns on r.CampaignId equals c.Id
            join v in db.Variants on c.ProductVariantId equals v.Id join p in db.Products on v.ProductId equals p.Id
            join pickup in db.Pickups on r.Id equals pickup.ReservationId into pickupRows from pickup in pickupRows.DefaultIfEmpty()
            where (sellerId==null || c.SellerId==sellerId) && (customerId==null || r.CustomerUserId==customerId) && !db.PaymentOrders.Any(o=>o.ReservationId==r.Id)
            select new SellerMvpOrderView{
                Id=r.Id,Source=SellerMvpOrderSource.LegacyReservation,VariantId=v.Id,GroupId=c.Id,PaymentOrderId=null,ReservationId=r.Id,InstantOrderId=null,CounterReceiptId=null,FulfillmentId=null,PickupId=pickup==null?null:pickup.Id,
                ProductName=p.Name,VariantName=v.VariantName,Unit=v.UnitOfMeasure,UnitQuantity=v.UnitQuantity,Quantity=r.Quantity,UnitPriceMinor=(long)(r.UnitPriceSnapshot*100),AmountMinor=(long)(r.TotalPriceSnapshot*100),DeliveryFeeMinor=0,RefundedMinor=0,Currency="INR",
                Status=r.Status==ReservationStatus.Cancelled || r.Status==ReservationStatus.Expired?"Cancelled":r.Status==ReservationStatus.Completed || pickup!=null && pickup.Status==PickupStatus.Collected?"Completed":pickup!=null && pickup.Status==PickupStatus.ReadyForPickup?"Ready":c.Status==CampaignStatus.FulfillmentInProgress?"Preparing":c.Status==CampaignStatus.Confirmed?"Confirmed":"GroupForming",
                PaymentStatus="NotTracked",PaymentEvidence="NotTracked",FulfillmentKind=p.ProductType!=ProductType.Physical?"seller_redemption":"seller_pickup",IsGuest=r.CustomerUserId==null,IsGatewayVerified=false,IsSandbox=false,
                IsCancelled=r.Status==ReservationStatus.Cancelled || r.Status==ReservationStatus.Expired,CountsAsCommitted=r.Status==ReservationStatus.Active || r.Status==ReservationStatus.Completed,IsBulkBuy=false,CreatedAtUtc=r.CreatedAt};
        return groups.Concat(instant).Concat(counter).Concat(legacy);
    }
    public async Task<PageResponse<SellerMvpOrderView>> SellerMvpOrders(Actor actor,PageRequest page,string? status,SellerMvpOrderSource? source,CancellationToken ct)
    {
        Page(page);CC(status==null || new[]{"GroupForming","Confirmed","Preparing","Ready","Pickup","Delivery","Completed","Cancelled","RefundRelated","PendingPayment","Tentative","CollectedFromSeller","OutForDelivery","DeliveryFailed","RescheduleRequired"}.Contains(status),"invalid_status","Choose a supported order status.");
        CC(source==null || Enum.IsDefined(source.Value),"invalid_source","Choose a supported order source.");var seller=await MvpSeller(actor,false,false,ct);
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);var query=MvpOrderRows(seller.Id,clock.GetUtcNow());
        if(source is {} kind)query=query.Where(o=>o.Source==kind);
        if(status=="Pickup")query=query.Where(o=>o.FulfillmentKind=="seller_pickup");else if(status=="Delivery")query=query.Where(o=>o.FulfillmentKind=="founder_delivery");else if(status=="Cancelled")query=query.Where(o=>o.IsCancelled);else if(status!=null)query=query.Where(o=>o.Status==status);
        var total=await query.CountAsync(ct);var rows=await query.OrderByDescending(o=>o.CreatedAtUtc).ThenBy(o=>o.Source).ThenBy(o=>o.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);await tx.CommitAsync(ct);return new(rows,page.Page,page.PageSize,total);
    }
    public async Task<SellerMvpOrderView> SellerMvpOrder(Actor actor,SellerMvpOrderSource source,Guid id,CancellationToken ct)
    {
        CC(Enum.IsDefined(source),"invalid_source","Choose a supported order source.");var seller=await MvpSeller(actor,false,false,ct);
        return await MvpOrderRows(seller.Id,clock.GetUtcNow()).SingleOrDefaultAsync(o=>o.Source==source && o.Id==id,ct)??throw Missing();
    }
}
