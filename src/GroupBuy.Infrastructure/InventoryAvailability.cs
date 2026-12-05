using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

internal static class InventoryAvailability
{
    internal sealed class Row { public Guid VariantId { get; init; } public decimal Quantity { get; init; } }
    // Shared by discovery and the authoritative, seller-locked checkout checks.
    public static IQueryable<decimal> Free(MarketplaceDb db, Guid variant, DateTimeOffset now) => Rows(db,now).Where(r=>r.VariantId==variant).Select(r=>r.Quantity);
    public static IQueryable<Row> Rows(MarketplaceDb db, DateTimeOffset now) =>
        db.Variants.Select(v => new Row { VariantId=v.Id, Quantity=
            (db.Inventories.Where(i=>i.ProductVariantId==v.Id).Select(i=>(decimal?)i.AvailableQuantity).SingleOrDefault() ?? 0)
            - (db.Campaigns.Where(c => c.ProductVariantId == v.Id).Sum(c => (decimal?)c.CommittedQuantity) ?? 0)
            - (db.InstantOrders.Where(o => o.ProductVariantId == v.Id &&
                (o.Status == InstantOrderStatus.PendingPayment && o.ExpiresAtUtc > now ||
                 o.Status == InstantOrderStatus.Paid || o.Status == InstantOrderStatus.ReadyForPickup))
                .Sum(o => (decimal?)o.Quantity) ?? 0)
            - (db.PaymentOrders.Where(o=>o.CapturedAtUtc==null && o.ExpiresAtUtc>now &&
                (o.State==PaymentState.Creating || o.State==PaymentState.Pending || o.State==PaymentState.Authorized) &&
                db.Campaigns.Any(c=>c.Id==o.CampaignId && c.ProductVariantId==v.Id && c.SellerMvpFixedPrice))
                .Sum(o=>(decimal?)o.Quantity)??0) });
}
