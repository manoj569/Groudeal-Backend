using GroupBuy.Domain;
using GroupBuy.Application;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

// Financial callbacks retain access with acquisition disabled. The original immutable binding,
// seller activation and preparation capacity remain authoritative at capture.
internal static class CommercialOrderIntegrity
{
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web) {Converters={new JsonStringEnumConverter()}};
    internal static string LocationDigest(SellerLocation l) => CommercialRules.Digest(JsonSerializer.Serialize(new { l.Id,l.SellerId,l.AddressLine1,l.AddressLine2,l.Area,l.City,l.State,l.PostalCode,l.Latitude,l.Longitude },Json));
    internal static string WindowDigest(CommercialAvailabilityWindow w) => CommercialRules.Digest(JsonSerializer.Serialize(new {w.Id,w.LocationId,w.VariantId,w.AcceptFromUtc,w.AcceptUntilUtc,w.FulfillFromUtc,w.FulfillUntilUtc,w.PreparationMinutes},Json));
    internal static async Task<bool> Eligible(MarketplaceDb db, InstantOrder order, DateTimeOffset now, CancellationToken ct)
    {
        if (order.SourceKind == DirectOrderSource.InstantBuy) return order.CommercialDemandId == null && order.QuotationRevisionId == null && order.AvailabilityWindowId == null;
        if (order.SourceKind != DirectOrderSource.Demand) return false;
        var binding = await (from s in db.CommercialSelections.AsNoTracking()
            join r in db.CommercialQuoteRevisions on s.QuotationRevisionId equals r.Id
            join q in db.CommercialQuotes on r.QuotationId equals q.Id
            join d in db.CommercialDemands on s.DemandId equals d.Id
            join w in db.CommercialWindows on r.AvailabilityWindowId equals w.Id
            join seller in db.Sellers on s.SellerId equals seller.Id
            join location in db.Locations on q.LocationId equals location.Id
            where s.InstantOrderId == order.Id && s.CustomerId == order.CustomerId && s.SellerId == order.SellerId &&
                s.DemandId == order.CommercialDemandId && s.QuotationRevisionId == order.QuotationRevisionId &&
                s.DemandRevisionId == r.DemandRevisionId && d.CurrentRevisionId == s.DemandRevisionId && d.State == CommercialDemandState.Converted &&
                db.CommercialDemandRevisions.Any(dr=>dr.Id==s.DemandRevisionId && (dr.DefinitionId==null || db.CommercialProducts.Any(p=>p.Id==dr.DefinitionId && p.IsActive))) &&
                q.CurrentRevisionId == r.Id && q.State == CommercialQuoteState.ConvertedToOrder && q.SellerId == order.SellerId &&
                q.VariantId == order.ProductVariantId && q.LocationId == order.SellerLocationId &&
                r.AvailabilityWindowId == order.AvailabilityWindowId && r.Quantity == order.Quantity &&
                r.TotalMinor == order.TotalAmount * 100 && r.UnitPriceGrossMinor == order.UnitPriceSnapshot * 100 &&
                seller.CommercialEnabled && w.IsActive && w.AcceptUntilUtc > now && w.ValidUntilUtc > now &&
                w.AttestedAtUtc <= now && w.AttestedAtUtc >= now.AddHours(-24) &&
                order.RequiredAtUtc >= w.FulfillFromUtc && order.RequiredAtUtc <= w.FulfillUntilUtc &&
                order.RequiredAtUtc > now.AddMinutes(w.PreparationMinutes)
            select new { w.Id, w.CapacityQuantity, Window=w, Location=location,r.TermsJson,r.TermsDigest }).SingleOrDefaultAsync(ct);
        if (binding == null) return false;
        var terms=JsonSerializer.Deserialize<CommercialTerms>(binding.TermsJson,Json);
        if(terms==null || CommercialRules.Digest(CommercialRules.Canonical(JsonSerializer.Deserialize<JsonElement>(binding.TermsJson)))!=binding.TermsDigest ||
            binding.Location.CoordinatesVerifiedAtUtc==null || binding.Location.CoordinatesReviewedByUserId==null ||
            binding.Location.CoordinatesVerificationDigest!=LocationDigest(binding.Location) ||
            terms.LocationDigest!=LocationDigest(binding.Location) || terms.AvailabilityDigest!=WindowDigest(binding.Window)) return false;
        var committed = await db.InstantOrders.Where(x => x.AvailabilityWindowId == binding.Id &&
            (x.Status == InstantOrderStatus.PendingPayment && x.ExpiresAtUtc > now ||
             x.Status == InstantOrderStatus.Paid || x.Status == InstantOrderStatus.ReadyForPickup ||
             x.CompletedAtUtc != null || x.PreparationStartedAtUtc != null && (x.Status == InstantOrderStatus.RefundPending || x.Status == InstantOrderStatus.Refunded)))
            .SumAsync(x => x.Quantity, ct);
        return committed <= binding.CapacityQuantity;
    }
}
