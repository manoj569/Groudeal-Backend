using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private async Task<string?> GenerateCommercialOffer(Guid revisionId, Guid ruleId, CancellationToken ct)
    {
        var ruleSnapshot = await db.CommercialPricingRules.AsNoTracking().SingleOrDefaultAsync(x => x.Id == ruleId, ct);
        if (ruleSnapshot == null) return "NoAuthorizedPricingSlab";
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockSeller(ruleSnapshot.SellerId, ct);
        var r = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == revisionId, ct);
        var d = await LockCommercialDemand(r.DemandId, null, ct);
        if (d.CurrentRevisionId != revisionId || d.State != CommercialDemandState.Open || d.ExpiresAtUtc <= clock.GetUtcNow()) { await tx.CommitAsync(ct); return null; }
        try
        {
            var rule = await db.CommercialPricingRules.AsNoTracking().SingleAsync(x => x.Id == ruleId, ct);
            CC(rule.IsActive && r.DefinitionId == rule.DefinitionId, "no_authorized_pricing_slab", "No current authorized pricing rule.", 409);
            if (await db.CommercialQuotes.AnyAsync(x => x.DemandRevisionId == r.Id && x.SellerId == rule.SellerId && x.VariantId == rule.VariantId && x.LocationId == rule.LocationId, ct))
            { await tx.CommitAsync(ct); return null; }
            var price = await db.CommercialPricingRevisions.AsNoTracking().SingleAsync(x => x.Id == rule.CurrentRevisionId, ct);
            var now = clock.GetUtcNow();
            CC(price.PricesIncludeApplicableTaxes && price.EffectiveFromUtc <= now && (price.EffectiveUntilUtc == null || price.EffectiveUntilUtc > now),
                "no_authorized_pricing_slab", "Pricing is not effective now.", 409);
            var minor = CommercialRules.Price(CR<CommercialSlab[]>(price.SlabsJson), r.Quantity);
            CC(minor != null, "no_authorized_pricing_slab", "No authorized quantity slab.", 409);
            var facts = await CommercialOfferFacts(d, r, rule.SellerId, rule.VariantId, rule.LocationId, null, ct);
            var q = new CommercialQuotation { DemandRevisionId = r.Id, SellerId = rule.SellerId, LocationId = rule.LocationId,
                VariantId = rule.VariantId, State = CommercialQuoteState.Available, CreatedAt = now };
            db.CommercialQuotes.Add(q);
            await CommercialNewQuote(null, d, r, q, facts, minor!.Value, price.QuoteTtlMinutes, CommercialQuoteSource.Automatic,
                price.Id, price.EffectiveUntilUtc, facts.Available, r.SpecificationJson, null, ct);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return null;
        }
        catch (BusinessException error) { await tx.RollbackAsync(ct); return CommercialReason(error.Code); }
    }
    private async Task GenerateCommercialQuotes(Guid revisionId, CancellationToken ct)
    {
        var r = await db.CommercialDemandRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == revisionId, ct);
        if (r == null) return;
        var d = await db.CommercialDemands.AsNoTracking().SingleAsync(x => x.Id == r.DemandId, ct);
        if (d.CurrentRevisionId != revisionId || d.State != CommercialDemandState.Open || d.ExpiresAtUtc <= clock.GetUtcNow()) return;
        var reasons = new HashSet<string>(); var incomplete = false;
        if (r.FulfillmentPreference != OrderFulfillmentMode.SellerPickup) reasons.Add("DeliveryUnavailable");
        else if (r.DefinitionId == null) reasons.Add("NoMatchingProduct");
        else
        {
            var candidates = await db.CommercialPricingRules.AsNoTracking().Where(x => x.IsActive && x.DefinitionId == r.DefinitionId)
                .OrderBy(x => x.SellerId).ThenBy(x => x.LocationId).ThenBy(x => x.VariantId).Take(51).ToListAsync(ct);
            incomplete = candidates.Count > 50 || candidates.Select(x => x.SellerId).Distinct().Count() > 20;
            foreach (var rule in candidates.Take(50).Where(x => candidates.Select(c => c.SellerId).Distinct().Take(20).Contains(x.SellerId)))
            {
                await using var scope = scopes.CreateAsyncScope();
                var m = scope.ServiceProvider.GetRequiredService<Marketplace>();
                var reason = await m.GenerateCommercialOffer(revisionId, rule.Id, ct); if (reason != null) reasons.Add(reason);
            }
            if (candidates.Count == 0) reasons.Add(await PublicProducts.AnyAsync(x => x.CategoryId == r.CategoryId && x.ProductType == ProductType.Physical, ct) ? "NoAuthorizedPricingSlab" : "NoMatchingProduct");
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        d = await LockCommercialDemand(r.DemandId, null, ct);
        if (d.CurrentRevisionId == revisionId && d.State == CommercialDemandState.Open)
        {
            if (incomplete) reasons.Add("MatchingCapacityExceeded");
            d.MatchingState = incomplete ? CommercialMatchingState.Incomplete : CommercialMatchingState.Complete;
            d.LastMatchedAtUtc = clock.GetUtcNow(); d.OutcomeJson = CJ(reasons.OrderBy(x => x, StringComparer.Ordinal).ToArray()); d.UpdatedAt = clock.GetUtcNow();
            if (!incomplete && !await db.CommercialQuotes.AnyAsync(x => x.DemandRevisionId == revisionId, ct) && r.NotifyWhenAvailable &&
                !await db.Notifications.AnyAsync(x => x.RecipientUserId == d.CustomerId && x.EntityId == revisionId && x.Type == NotificationType.CommercialNoQuotes, ct))
                Notify(d.CustomerId, NotificationType.CommercialNoQuotes, revisionId);
            Audit(null, "CommercialMatchingCompleted", d); await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
    }
    private async Task<bool> CommercialOpportunityEligible(Seller seller, CommercialDemand d, CommercialDemandRevision r, CancellationToken ct)
    {
        if (d.State != CommercialDemandState.Open || d.ExpiresAtUtc <= clock.GetUtcNow() || d.ManualDeadlineUtc <= clock.GetUtcNow() || d.ManualDeadlineUtc == null || r.FulfillmentPreference != OrderFulfillmentMode.SellerPickup) return false;
        var locations = await db.Locations.AsNoTracking().Where(x => x.SellerId == seller.Id && x.IsActive && x.IsPickupEnabled).OrderBy(x => x.Id).Take(11).ToListAsync(ct);
        var variants = await db.Variants.AsNoTracking().Where(x => x.SellerId == seller.Id && x.IsActive && x.UnitOfMeasure == r.Unit && x.UnitQuantity == r.UnitQuantity &&
            PublicProducts.Any(p => p.Id == x.ProductId && p.CategoryId == r.CategoryId && p.ProductType == ProductType.Physical)).OrderBy(x => x.Id).Take(51).ToListAsync(ct);
        CC(locations.Count <= 10 && variants.Count <= 50, "matching_capacity_exceeded", "Add filters or reduce the matching configuration.", 503);
        foreach (var location in locations.Where(CommercialCoordinates)) foreach (var variant in variants)
        {
            try { await CommercialOfferFacts(d, r, seller.Id, variant.Id, location.Id, null, ct); return true; }
            catch (BusinessException) { /* No private point or competitor state is returned to an ineligible seller. */ }
        }
        return false;
    }
    private static CommercialOpportunity CommercialOpportunityDto(CommercialDemand d, CommercialDemandRevision r) =>
        new(d.Id, r.Id, d.Version, r.CategoryId, r.DefinitionId, r.Description, JE(r.SpecificationJson), r.Quantity, r.Unit, r.UnitQuantity,
            r.BrandPreference, r.RequiredAtUtc!.Value, r.ServiceArea!, r.RadiusKm!.Value, r.FulfillmentPreference!.Value, d.ManualDeadlineUtc!.Value);
    public async Task<PageResponse<CommercialOpportunity>> CommercialOpportunities(Actor actor, PageRequest page, Guid? category, CancellationToken ct)
    {
        var seller = await CommercialSeller(actor, false, true, ct); Page(page); var now = clock.GetUtcNow();
        var candidates = await db.CommercialDemands.AsNoTracking().Where(x => x.State == CommercialDemandState.Open && x.ExpiresAtUtc > now && x.ManualDeadlineUtc > now &&
            db.CommercialDemandRevisions.Any(r => r.Id == x.CurrentRevisionId && (category == null || r.CategoryId == category) &&
                db.Products.Any(p => p.SellerId == seller.Id && p.CategoryId == r.CategoryId && p.ProductType == ProductType.Physical && p.Status == ResourceStatus.Active)))
            .OrderBy(x => x.Id).Take(101).ToListAsync(ct);
        CC(candidates.Count <= 100, "matching_capacity_exceeded", "Use a category filter for this opportunity list.", 503);
        var result = new List<CommercialOpportunity>();
        foreach (var d in candidates)
        {
            var r = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == d.CurrentRevisionId, ct);
            if (await CommercialOpportunityEligible(seller, d, r, ct)) result.Add(CommercialOpportunityDto(d, r));
        }
        return new(result.OrderBy(x => x.RequiredAtUtc).ThenBy(x => x.DemandId).Skip(page.Offset).Take(page.PageSize).ToArray(), page.Page, page.PageSize, result.Count);
    }
    public async Task<CommercialOpportunity> CommercialOpportunity(Actor actor, Guid id, CancellationToken ct)
    {
        var seller = await CommercialSeller(actor, false, true, ct);
        var d = await db.CommercialDemands.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        var r = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == d.CurrentRevisionId, ct);
        if (!await CommercialOpportunityEligible(seller, d, r, ct)) throw Missing(); return CommercialOpportunityDto(d, r);
    }
    private async Task NotifyCommercialOpportunities(CommercialDemand d, CommercialDemandRevision r, CancellationToken ct)
    {
        var sellers = await db.Sellers.AsNoTracking().Where(x => x.CommercialEnabled && x.VerificationStatus == VerificationStatus.Approved && x.Status == ResourceStatus.Active && x.TradeType == SellerTradeType.Retailer).OrderBy(x => x.Id).Take(21).ToListAsync(ct);
        CC(sellers.Count <= 20, "matching_capacity_exceeded", "Manual opportunity notification batch exceeds the pilot bound.", 503);
        foreach (var seller in sellers)
            if (await CommercialOpportunityEligible(seller, d, r, ct) && !await db.Notifications.AnyAsync(x => x.RecipientUserId == seller.OwnerUserId && x.EntityId == r.Id && x.Type == NotificationType.CommercialOpportunity, ct))
                Notify(seller.OwnerUserId, NotificationType.CommercialOpportunity, r.Id);
    }
    private async Task<bool> CommercialTerminal(string stage, Guid id, DateTimeOffset now, CancellationToken ct) => stage switch {
        "commercial_quote_generation" => !await db.CommercialDemandRevisions.AnyAsync(r => r.Id == id && db.CommercialDemands.Any(d => d.Id == r.DemandId && d.CurrentRevisionId == id && d.State == CommercialDemandState.Open && d.ExpiresAtUtc > now &&
            d.MatchingState != CommercialMatchingState.Complete && d.MatchingState != CommercialMatchingState.Incomplete), ct),
        "commercial_demand_expiry" => !await db.CommercialDemands.AnyAsync(d => d.Id == id && (d.State == CommercialDemandState.Draft || d.State == CommercialDemandState.Open), ct),
        "commercial_quote_expiry" or "commercial_quote_reminder" => !await db.CommercialQuoteRevisions.AnyAsync(r => r.Id == id && db.CommercialQuotes.Any(q => q.Id == r.QuotationId && q.CurrentRevisionId == id && q.State == CommercialQuoteState.Available), ct),
        _ => false };
    private async Task ProcessCommercialExpiry(string stage, Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct); var now = clock.GetUtcNow();
        if (stage == "commercial_demand_expiry")
        {
            var d = await LockCommercialDemand(id, null, ct);
            if (d.State is CommercialDemandState.Draft or CommercialDemandState.Open && d.ExpiresAtUtc <= now)
            {
                d.State = CommercialDemandState.Expired; d.ClosedAtUtc = d.ExpiresAtUtc; d.Version++; d.UpdatedAt = now;
                Notify(d.CustomerId, NotificationType.CommercialDemandExpired, d.CurrentRevisionId); Audit(null, "CommercialDemandExpired", d); await db.SaveChangesAsync(ct);
            }
        }
        else
        {
            var revision = await db.CommercialQuoteRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (revision != null)
            {
                await LockSeller(revision.SellerId, ct);
                var request = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == revision.DemandRevisionId, ct);
                var d = await LockCommercialDemand(request.DemandId, null, ct);
                var q = await LockCommercialQuote(revision.QuotationId, revision.SellerId, ct);
                if (q.CurrentRevisionId == id && q.State == CommercialQuoteState.Available && d.State == CommercialDemandState.Open && d.CurrentRevisionId == revision.DemandRevisionId)
                {
                    if (stage == "commercial_quote_expiry" && revision.ExpiresAtUtc <= now)
                    { q.State = CommercialQuoteState.Expired; q.Version++; q.UpdatedAt = now; if (request.NotifyWhenAvailable) Notify(d.CustomerId, NotificationType.CommercialQuoteExpired, revision.Id); Audit(null, "CommercialQuotationExpired", q); }
                    if (stage == "commercial_quote_reminder" && request.NotifyBeforeExpiry && revision.ExpiresAtUtc > now && revision.ExpiresAtUtc <= now.AddMinutes(2) &&
                        !await db.Notifications.AnyAsync(n => n.EntityId == id && n.RecipientUserId == d.CustomerId && n.Type == NotificationType.CommercialQuoteExpiring, ct))
                        Notify(d.CustomerId, NotificationType.CommercialQuoteExpiring, id);
                    await db.SaveChangesAsync(ct);
                }
            }
        }
        await tx.CommitAsync(ct);
    }
    public async Task ProcessCommercialDue(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        // Claim a bounded ledger batch. Existing finite budgets/fencing and operator retry are reused.
        var jobs = await db.PilotJobs.AsNoTracking().Where(x => x.Stage.StartsWith("commercial_") &&
            (x.State == PilotJobState.Ready || x.State == PilotJobState.Failed) && (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= now))
            .OrderBy(x => x.NextAttemptAtUtc).ThenBy(x => x.Id).Take(25).Select(x => new { x.Stage, x.ItemId }).ToArrayAsync(ct);
        foreach (var item in jobs)
        {
            if (item.Stage == "commercial_quote_generation" && (!config.GetValue<bool>("CommercialDemand:Enabled") || db.SellerMvpMode && !await SellerMvpFeature("CommercialQuotes",ct))) continue;
            await using var scope = scopes.CreateAsyncScope(); var m = scope.ServiceProvider.GetRequiredService<Marketplace>();
            var lease = await m.BeginPilotJob(item.Stage, item.ItemId, ct); if (lease == null) continue;
            string? error = null;
            try
            {
                if (!await m.CommercialTerminal(item.Stage, item.ItemId, clock.GetUtcNow(), ct))
                {
                    if (item.Stage == "commercial_quote_generation") await m.GenerateCommercialQuotes(item.ItemId, ct);
                    else await m.ProcessCommercialExpiry(item.Stage, item.ItemId, ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { error = ex is BusinessException b ? b.Code : "commercial_processing_failed"; }
            await m.FinishPilotJob(item.Stage, item.ItemId, lease.Value, error, ct);
            if (error != null && item.Stage == "commercial_quote_generation")
            {
                // A partial/failed search is never presented as a definitive no-seller result.
                await using var recovery = scopes.CreateAsyncScope(); var other = recovery.ServiceProvider.GetRequiredService<MarketplaceDb>();
                await other.CommercialDemands.Where(d => d.CurrentRevisionId == item.ItemId && d.State == CommercialDemandState.Open)
                    .ExecuteUpdateAsync(s => s.SetProperty(d => d.MatchingState, CommercialMatchingState.Failed).SetProperty(d => d.OutcomeJson, "[\"MatchingFailed\"]"), ct);
            }
        }
    }
}
