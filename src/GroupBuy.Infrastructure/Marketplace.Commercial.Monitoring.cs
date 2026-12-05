using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public async Task<object> AdminCommercialDemands(Actor actor, PageRequest page, Guid? category, string? area, CancellationToken ct)
    {
        Admin(actor); Page(page);
        CC(area==null || System.Text.RegularExpressions.Regex.IsMatch(area,"^[a-z0-9-]{1,80}$"),"invalid_service_area","Invalid area filter.");
        var query=from d in db.CommercialDemands.AsNoTracking() join r in db.CommercialDemandRevisions on d.CurrentRevisionId equals r.Id
            where (category==null || r.CategoryId==category) && (area==null || r.ServiceArea==area)
            select new { d.Id,d.Version,d.State,d.MatchingState,d.CreatedAt,d.ExpiresAtUtc,d.CurrentRevisionId,d.OutcomeJson,
                r.CategoryId,r.ServiceArea,r.Quantity,r.Unit,r.UnitQuantity,r.RequiredAtUtc };
        var rows=await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new { Items=rows.Select(x=>new {x.Id,x.Version,State=x.State.ToString(),MatchingState=x.MatchingState.ToString(),
                x.CurrentRevisionId,x.CategoryId,x.ServiceArea,x.Quantity,x.Unit,x.UnitQuantity,x.RequiredAtUtc,x.CreatedAt,x.ExpiresAtUtc,
                EffectiveExpired=x.ExpiresAtUtc<=clock.GetUtcNow() && (x.State==CommercialDemandState.Draft || x.State==CommercialDemandState.Open),
                LastMatchingReasonCodes=CR<string[]>(x.OutcomeJson)}).ToArray(),page.Page,page.PageSize,Total=await query.CountAsync(ct),ServerTimeUtc=clock.GetUtcNow() };
    }
    public async Task<object> AdminCommercialActivity(Actor actor, Guid demandId, PageRequest page, CancellationToken ct)
    {
        Admin(actor); Page(page);
        var d=await db.CommercialDemands.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==demandId,ct)??throw Missing();
        var q=from h in db.CommercialQuotes.AsNoTracking() join r in db.CommercialQuoteRevisions on h.CurrentRevisionId equals r.Id
            where h.DemandRevisionId==d.CurrentRevisionId
            select new {h.Id,h.SellerId,h.Version,h.State,QuotationRevisionId=r.Id,r.Source,r.Quantity,r.UnitPriceGrossMinor,r.TotalMinor,r.CreatedAtUtc,r.ExpiresAtUtc};
        return new {DemandId=d.Id,DemandVersion=d.Version,Items=await q.OrderBy(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct),
            page.Page,page.PageSize,Total=await q.CountAsync(ct),ServerTimeUtc=clock.GetUtcNow(),AuditResource="/api/v1/admin/audit-logs"};
    }
    public async Task<object> AdminCommercialReasons(Actor actor, CancellationToken ct)
    {
        Admin(actor);var now=clock.GetUtcNow();
        var rows=await (from d in db.CommercialDemands.AsNoTracking() join r in db.CommercialDemandRevisions on d.CurrentRevisionId equals r.Id
            where d.State==CommercialDemandState.Open && d.ExpiresAtUtc>now
            select new {d.Id,d.OutcomeJson,r.CategoryId,r.ServiceArea}).OrderBy(x=>x.Id).Take(1001).ToArrayAsync(ct);
        var buckets=rows.Take(1000).SelectMany(x=>CR<string[]>(x.OutcomeJson).Distinct().Select(reason=>new {x.Id,x.CategoryId,x.ServiceArea,Reason=reason}))
            .GroupBy(x=>new {x.CategoryId,x.ServiceArea,x.Reason}).Select(g=>new {g.Key.CategoryId,g.Key.ServiceArea,g.Key.Reason,Demands=g.Select(x=>x.Id).Distinct().Count()}).ToArray();
        return new {ServerTimeUtc=now,Complete=rows.Length<=1000,SampledCurrentDemands=Math.Min(rows.Length,1000),Basis="LastMatchingSnapshotForCurrentOpenRevision",BucketsOverlap=true,Buckets=buckets};
    }
    public async Task<object> CommercialMonitoring(Actor actor, CancellationToken ct)
    {
        Admin(actor); var now=clock.GetUtcNow();
        return new { ServerTimeUtc=now,
            ActiveDemands=await db.CommercialDemands.CountAsync(d=>d.State==CommercialDemandState.Open && d.ExpiresAtUtc>now,ct),
            FailedMatching=await db.CommercialDemands.CountAsync(d=>d.State==CommercialDemandState.Open && (d.MatchingState==CommercialMatchingState.Failed || d.MatchingState==CommercialMatchingState.Incomplete),ct),
            ConvertedDemands=await db.CommercialSelections.CountAsync(ct),
            PendingPayment=await db.InstantOrders.CountAsync(o=>o.SourceKind==DirectOrderSource.Demand && o.Status==InstantOrderStatus.PendingPayment && o.ExpiresAtUtc>now,ct),
            Paid=await db.InstantOrders.CountAsync(o=>o.SourceKind==DirectOrderSource.Demand && (o.Status==InstantOrderStatus.Paid || o.Status==InstantOrderStatus.ReadyForPickup),ct),
            Completed=await db.InstantOrders.CountAsync(o=>o.SourceKind==DirectOrderSource.Demand && o.Status==InstantOrderStatus.Completed,ct),
            RefundReview=await db.InstantOrders.CountAsync(o=>o.SourceKind==DirectOrderSource.Demand && o.Status==InstantOrderStatus.RefundPending,ct),
            ExhaustedJobs=await db.PilotJobs.CountAsync(j=>j.Stage.StartsWith("commercial_") && j.State==PilotJobState.Exhausted,ct) };
    }
}
