using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private sealed record CommercialOffer(Seller Seller, SellerLocation Location, ProductVariant Variant, Product Product,
        CommercialAvailabilityWindow Window, decimal Available, double Distance);
    private async Task<CommercialOffer> CommercialOfferFacts(CommercialDemand d, CommercialDemandRevision r, Guid sellerId,
        Guid variantId, Guid locationId, Guid? windowId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        CC(await db.UsersProfile.AnyAsync(x => x.Id == d.CustomerId && x.Status == AccountStatus.Active, ct), "customer_unavailable", "Customer is unavailable.", 409);
        CC(r.FulfillmentPreference == OrderFulfillmentMode.SellerPickup, "delivery_unavailable", "Direct commercial delivery is not available.", 409);
        var seller = await db.Sellers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sellerId, ct) ?? throw Missing();
        CC(Eligible(seller) && seller.CommercialEnabled && await db.UsersProfile.AnyAsync(x => x.Id == seller.OwnerUserId && x.Status == AccountStatus.Active, ct),
            "commercial_activation_required", "Commercial seller is unavailable.", 409);
        var variant = await CommercialVariant(seller.Id, variantId, locationId, ct);
        var product = await db.Products.AsNoTracking().SingleAsync(x => x.Id == variant.ProductId, ct);
        CC(product.CategoryId == r.CategoryId && variant.UnitOfMeasure == r.Unit && variant.UnitQuantity == r.UnitQuantity, "invalid_package", "Exact category/unit/package is required.", 409);
        if (r.DefinitionId is { } definition)
            CC(await db.CommercialProducts.AnyAsync(x => x.Id == definition && x.IsActive && x.CategoryId == r.CategoryId && x.Unit == r.Unit && x.UnitQuantity == r.UnitQuantity, ct),
                "invalid_definition", "Definition is unavailable.", 409);
        var location = await db.Locations.AsNoTracking().SingleAsync(x => x.Id == locationId && x.SellerId == sellerId, ct);
        CC(CommercialCoordinates(location), "coordinates_required", "Verified seller coordinates are required.", 409);
        await CommercialArea(r, location, ct);
        var point = CommercialPrivateData(d, r).Location;
        CC(point != null && r.RadiusKm != null, "coordinates_required", "Actual customer point is required.", 409);
        var distance = CommercialRules.Distance(point!.Latitude, point.Longitude, location.Latitude!.Value, location.Longitude!.Value);
        CC(distance <= r.RadiusKm!.Value * 1000, "outside_radius", "Seller is outside the requested radius.", 409);
        var windows = await db.CommercialWindows.AsNoTracking().Where(x => x.SellerId == sellerId && x.VariantId == variantId && x.LocationId == locationId && (windowId == null || x.Id == windowId)).OrderBy(x => x.Id).Take(101).ToListAsync(ct);
        CC(windows.Count <= 100, "matching_capacity_exceeded", "Availability configuration exceeds the safe matching bound.", 409);
        CC(windows.Any(x => x.IsActive), "availability_unconfigured", "Seller availability is unconfigured.", 409);
        CC(windows.Any(x => x.IsActive && x.AttestedAtUtc <= now && x.AttestedAtUtc >= now.AddHours(-24) && x.ValidUntilUtc > now), "availability_stale", "Seller availability requires a fresh attestation.", 409);
        CC(windows.Any(x => x.IsActive && x.AcceptFromUtc <= now && x.AcceptUntilUtc > now), "seller_closed", "Seller is not accepting this request now.", 409);
        var window = windows.FirstOrDefault(x => r.RequiredAtUtc != null && CommercialWindowFits(x, r.RequiredAtUtc.Value, now));
        CC(window != null, "fulfillment_deadline_unavailable", "Seller cannot meet the requested deadline.", 409);
        var used = await CommercialCapacity(window!.Id, ct);
        var free = await FreeInventory(variantId, ct);
        CC(free >= r.Quantity, "stock_unavailable", "Insufficient available stock.", 409);
        var capacity = window.CapacityQuantity - used.Active - used.Consumed;
        CC(capacity >= r.Quantity, "capacity_unavailable", "Insufficient preparation capacity.", 409);
        return new(seller, location, variant, product, window, Math.Min(free, capacity), distance);
    }
    private static string CommercialReason(string code) => code switch {
        "stock_unavailable" => "InsufficientStock", "capacity_unavailable" => "InsufficientCapacity",
        "outside_radius" or "outside_approved_area" => "NoEligibleNearbySeller", "coordinates_required" => "CoordinatesRequired",
        "commercial_activation_required" => "CommercialActivationRequired", "availability_unconfigured" => "AvailabilityUnconfigured",
        "availability_stale" => "AvailabilityStale", "seller_closed" => "SellerClosed", "fulfillment_deadline_unavailable" => "FulfillmentDeadlineUnavailable",
        "delivery_unavailable" => "DeliveryUnavailable", "no_authorized_pricing_slab" => "NoAuthorizedPricingSlab",
        "checkout_window_too_short" => "CheckoutWindowTooShort", "invalid_amount" => "AmountBelowCheckoutMinimum",
        "matching_capacity_exceeded" => "MatchingCapacityExceeded", "service_area_unconfigured" => "ServiceAreaUnconfigured",
        "invalid_package" or "invalid_definition" or "not_found" => "NoMatchingProduct", _ => "SellerUnavailable" };
    private async Task<CommercialQuotationRevision> CommercialNewQuote(Actor? actor, CommercialDemand d, CommercialDemandRevision r,
        CommercialQuotation q, CommercialOffer offer, long unitMinor, int ttl, CommercialQuoteSource source,
        Guid? pricingRevision, DateTimeOffset? authorizationEnd, decimal available, string offeredSpec,
        string? notes, CancellationToken ct)
    {
        CC(ttl is >= 10 and <= 60, "invalid_validity", "Use 10–60 minute seller validity.");
        var now = clock.GetUtcNow();
        var until = new[] { now.AddMinutes(ttl), d.ExpiresAtUtc, r.RequiredAtUtc!.Value.AddMinutes(-offer.Window.PreparationMinutes),
            offer.Window.AcceptUntilUtc, offer.Window.ValidUntilUtc, authorizationEnd ?? DateTimeOffset.MaxValue }.Min();
        CC(until >= now.AddSeconds(360), "checkout_window_too_short", "Insufficient safe checkout time.", 409);
        var total = CommercialRules.Total(unitMinor, r.Quantity);
        var price = new CommercialPrice(unitMinor, total, null, total, 0, null, MvpCommercialPolicy.CommissionPercent == 0 ? 0 : throw new InvalidOperationException("Commercial commission policy conflict."), MvpCommercialPolicy.CustomerPlatformFeeMinor, total);
        var terms = new CommercialTerms(new(offer.Seller.Id, offer.Seller.BusinessName, true), Pickup(offer.Location),
            new(offer.Product.Id, offer.Variant.Id, offer.Product.Name, offer.Variant.VariantName, JE(offeredSpec), CommercialRules.Digest(CommercialRules.Canonical(JE(offeredSpec)))),
            r.Quantity, r.Unit, r.UnitQuantity, price, checked((int)Math.Round(offer.Distance, MidpointRounding.AwayFromZero)),
            offer.Window.PreparationMinutes, r.RequiredAtUtc.Value, available, CommercialLocationDigest(offer.Location), CommercialWindowDigest(offer.Window), notes);
        var json = CJ(terms);
        var revision = new CommercialQuotationRevision { QuotationId = q.Id, DemandRevisionId = r.Id, SellerId = offer.Seller.Id,
            Number = q.RevisionNumber + 1, Source = source, PricingRevisionId = pricingRevision, AvailabilityWindowId = offer.Window.Id,
            Quantity = r.Quantity, UnitPriceGrossMinor = unitMinor, TotalMinor = total, TermsJson = json, TermsDigest = CommercialRules.Digest(CommercialRules.Canonical(JE(json))),
            AuthorizedByUserId = actor?.UserId ?? offer.Seller.OwnerUserId, CreatedAtUtc = now, ExpiresAtUtc = until };
        q.CurrentRevisionId = revision.Id; q.RevisionNumber++; q.Version++; q.UpdatedAt = now;
        db.CommercialQuoteRevisions.Add(revision);
        if (r.NotifyWhenAvailable) Notify(d.CustomerId, source == CommercialQuoteSource.Automatic ? NotificationType.CommercialQuotesAvailable : q.RevisionNumber == 1 ? NotificationType.CommercialQuoteReceived : NotificationType.CommercialQuoteRevised, revision.Id);
        Notify(offer.Seller.OwnerUserId, NotificationType.CommercialQuoteReceived, revision.Id);
        CommercialJob("commercial_quote_expiry", revision.Id, until);
        if (r.NotifyBeforeExpiry) CommercialJob("commercial_quote_reminder", revision.Id, until.AddMinutes(-2));
        Audit(actor, source == CommercialQuoteSource.Automatic ? "CommercialAutomaticQuotationCreated" : "CommercialManualQuotationCreated", revision);
        await Task.CompletedTask;
        return revision;
    }
    private async Task<IReadOnlyList<string>> CommercialQuoteEligibility(CommercialDemand d, CommercialDemandRevision r,
        CommercialQuotation q, CommercialQuotationRevision revision, CommercialTerms terms, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        if (q.CurrentRevisionId != revision.Id) return ["QuoteSuperseded"];
        if (q.State != CommercialQuoteState.Available) return [q.State.ToString()];
        if (d.State != CommercialDemandState.Open || d.ExpiresAtUtc <= now || d.CurrentRevisionId != q.DemandRevisionId) return ["DemandUnavailable"];
        if (revision.ExpiresAtUtc <= now) return ["QuoteExpired"];
        if (revision.ExpiresAtUtc < now.AddSeconds(360)) return ["CheckoutWindowTooShort"];
        try
        {
            var offer = await CommercialOfferFacts(d, r, q.SellerId, q.VariantId, q.LocationId, revision.AvailabilityWindowId, ct);
            if (CommercialLocationDigest(offer.Location) != terms.LocationDigest || CommercialWindowDigest(offer.Window) != terms.AvailabilityDigest) return ["QuoteInvalidated"];
            if (CommercialRules.Digest(CommercialRules.Canonical(JE(revision.TermsJson))) != revision.TermsDigest || terms.Quantity != r.Quantity || terms.Price.TotalMinor != revision.TotalMinor || CommercialRules.Total(revision.UnitPriceGrossMinor, r.Quantity) != revision.TotalMinor)
                return ["QuoteInvalidated"];
            return [];
        }
        catch (BusinessException error) { return [CommercialReason(error.Code)]; }
    }
    private async Task<CommercialQuoteView> CommercialQuoteDto(CommercialQuotation q, CommercialQuotationRevision revision, CancellationToken ct)
    {
        var r = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == q.DemandRevisionId, ct);
        var d = await db.CommercialDemands.AsNoTracking().SingleAsync(x => x.Id == r.DemandId, ct);
        var t = CR<CommercialTerms>(revision.TermsJson); var reasons = await CommercialQuoteEligibility(d, r, q, revision, t, ct);
        var now = clock.GetUtcNow();
        var state = q.CurrentRevisionId != revision.Id ? "Superseded" : q.State != CommercialQuoteState.Available ? q.State.ToString() :
            d.CurrentRevisionId != r.Id || d.State != CommercialDemandState.Open ? "Invalidated" : revision.ExpiresAtUtc <= now ? "Expired" : "Available";
        return new(q.Id, q.Version, revision.Id, revision.Number, d.Id, d.Version, revision.Source, state,
            t.Seller, t.SellerLocation, t.Product, t.Quantity, t.Unit, t.UnitQuantity, t.Price, t.DistanceMetres,
            "CustomerSelectedAndSellerVerifiedCoordinates", OrderFulfillmentMode.SellerPickup, t.PreparationMinutes,
            revision.CreatedAtUtc, revision.ExpiresAtUtc, now, revision.TermsDigest, new(reasons.Count == 0, reasons, now),
            new(!reasons.Contains("InsufficientStock"), t.QuantityAvailableSnapshot, revision.CreatedAtUtc), t.SellerNotes);
    }
    public async Task<CommercialComparison> CommercialQuotations(Actor actor, Guid demand, PageRequest page, CommercialQuoteSource? source,
        bool? eligibleOnly, string? sort, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct); Page(page);
        CC(source == null || Enum.IsDefined(source.Value), "invalid_source", "Invalid quote source.");
        CC(sort == null || new[] { "seller", "totalAsc", "expiryAsc", "distanceAsc", "source" }.Contains(sort), "invalid_sort", "Unsupported sort.");
        var d = await db.CommercialDemands.AsNoTracking().SingleOrDefaultAsync(x => x.Id == demand && x.CustomerId == actor.UserId, ct) ?? throw Missing();
        var requirements=await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x=>x.Id==d.CurrentRevisionId,ct);
        var budget=CommercialPrivateData(d,requirements).ExpectedBudgetMinor;
        var rows = await db.CommercialQuotes.AsNoTracking().Where(x => x.DemandRevisionId == d.CurrentRevisionId).OrderBy(x => x.Id).Take(51).ToListAsync(ct);
        var views = new List<CommercialQuoteView>();
        foreach (var q in rows.Take(50))
        {
            var revision = await db.CommercialQuoteRevisions.AsNoTracking().SingleAsync(x => x.Id == q.CurrentRevisionId, ct);
            views.Add((await CommercialQuoteDto(q, revision, ct)) with { AboveExpectedBudget=budget==null?null:revision.TotalMinor>budget });
        }
        var filtered=views.Where(x => (source == null || x.Source == source) && (eligibleOnly != true || x.SelectionEligibility.CanSelect)).ToArray();
        IEnumerable<CommercialQuoteView> sorted = sort switch { "totalAsc" => filtered.OrderBy(x => x.Price.TotalMinor), "expiryAsc" => filtered.OrderBy(x => x.ExpiresAtUtc),
            "distanceAsc" => filtered.OrderBy(x => x.DistanceMetres), "source" => filtered.OrderBy(x => x.Source), _ => filtered.OrderBy(x => x.Seller.DisplayName, StringComparer.Ordinal) };
        sorted = ((IOrderedEnumerable<CommercialQuoteView>)sorted).ThenBy(x => x.SellerLocation.Id).ThenBy(x => x.QuotationId);
        var now = clock.GetUtcNow(); var reasons = CR<string[]>(d.OutcomeJson).ToList();
        if (d.ManualDeadlineUtc != null && d.ManualDeadlineUtc <= now && !views.Any(x=>x.Source==CommercialQuoteSource.Manual)) { reasons.Add("ManualDeadlineExpired"); reasons.Add("NoSellerResponse"); }
        var outcome = d.State == CommercialDemandState.Converted ? "Converted" : CommercialDemandEffectiveState(d, now) == CommercialDemandState.Expired ? "Expired" :
            views.Any(x => x.SelectionEligibility.CanSelect) ? "HasOffers" : d.ManualDeadlineUtc > now ? "ManualPending" :
            d.MatchingState is CommercialMatchingState.Pending or CommercialMatchingState.Running ? "MatchingPending" : d.MatchingState == CommercialMatchingState.Incomplete || rows.Count > 50 ? "Incomplete" :
            d.MatchingState == CommercialMatchingState.Failed ? "Failed" : "NoAvailableOffers";
        return new(d.Id, d.Version, new(sorted.Skip(page.Offset).Take(page.PageSize).ToArray(), page.Page, page.PageSize, filtered.Length), d.MatchingState, outcome,
            reasons.Distinct().ToArray(), d.State == CommercialDemandState.Open && d.ExpiresAtUtc > now ? ["EditRadius", "EditQuantity", "EditSpecification", "EditRequiredTime", "RequestManual", "RefreshAutomatic", "ExploreInstantBuy", "ExploreGroupBuy"] : [],
            d.ManualDeadlineUtc, d.LastMatchedAtUtc, now, d.MatchingState == CommercialMatchingState.Complete && rows.Count <= 50);
    }
    public async Task<CommercialQuoteView> CommercialQuotationRevision(Actor actor, Guid id, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct);
        var rev = await db.CommercialQuoteRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && db.CommercialDemandRevisions.Any(r => r.Id == x.DemandRevisionId && db.CommercialDemands.Any(d => d.Id == r.DemandId && d.CustomerId == actor.UserId)), ct) ?? throw Missing();
        var r=await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x=>x.Id==rev.DemandRevisionId,ct);
        var d=await db.CommercialDemands.AsNoTracking().SingleAsync(x=>x.Id==r.DemandId && x.CustomerId==actor.UserId,ct);
        var budget=CommercialPrivateData(d,r).ExpectedBudgetMinor;
        return (await CommercialQuoteDto(await db.CommercialQuotes.AsNoTracking().SingleAsync(x => x.Id == rev.QuotationId, ct), rev, ct)) with {AboveExpectedBudget=budget==null?null:rev.TotalMinor>budget};
    }
    public async Task<CommercialQuoteView> SellerCommercialQuotation(Actor actor, Guid id, CancellationToken ct)
    {
        var seller = await CommercialSeller(actor, false, false, ct);
        var q = await db.CommercialQuotes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.SellerId == seller.Id, ct) ?? throw Missing();
        return await CommercialQuoteDto(q, await db.CommercialQuoteRevisions.AsNoTracking().SingleAsync(x => x.Id == q.CurrentRevisionId, ct), ct);
    }
    public async Task<PageResponse<CommercialQuoteView>> SellerCommercialQuotations(Actor actor, PageRequest page, CommercialQuoteSource? source, CancellationToken ct)
    {
        var seller = await CommercialSeller(actor, false, false, ct); Page(page); CC(source == null || Enum.IsDefined(source.Value), "invalid_source", "Invalid source.");
        var query = db.CommercialQuotes.AsNoTracking().Where(x => x.SellerId == seller.Id && (source == null || db.CommercialQuoteRevisions.Any(r => r.Id == x.CurrentRevisionId && r.Source == source)));
        var views = new List<CommercialQuoteView>();
        foreach (var q in await query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct)) views.Add(await CommercialQuoteDto(q, await db.CommercialQuoteRevisions.AsNoTracking().SingleAsync(x => x.Id == q.CurrentRevisionId, ct), ct));
        return new(views, page.Page, page.PageSize, await query.CountAsync(ct));
    }
    public async Task<CommercialQuoteView> SaveManualCommercialQuote(Actor actor, Guid demandId, Guid? quoteId, CommercialManualRequest input, CancellationToken ct)
    {
        CommercialWrites();
        var result = await CommercialCommand(actor, quoteId == null ? "manual_quote" : "revise_quote", input.IdempotencyKey, new { demandId, quoteId, input }, async () => {
            var seller = await CommercialSeller(actor, true, true, ct);
            var d = await LockCommercialDemand(demandId, null, ct);
            var r = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == d.CurrentRevisionId, ct);
            // Eligibility precedes private version/state errors for a forged opportunity ID.
            CommercialOffer facts;
            try { facts = await CommercialOfferFacts(d, r, seller.Id, input.VariantId, input.LocationId, input.WindowId, ct); }
            catch (BusinessException) { throw Missing(); }
            CV(d.Version, input.ExpectedDemandVersion); CommercialOpen(d, clock.GetUtcNow());
            CC(d.ManualDeadlineUtc > clock.GetUtcNow(), "manual_deadline_expired", "No live manual request window.", 409);
            await CommercialVersionQuota(actor, quoteId == null ? "manual_quote" : "revise_quote", demandId, ct);
            CC(input.Quantity == r.Quantity && input.Unit == r.Unit && input.UnitQuantity == r.UnitQuantity && input.AvailableQuantity >= r.Quantity && input.AvailableQuantity <= facts.Available,
                "invalid_quantity", "Full exact requested quantity and actual available quantity are required.");
            CC(input.PricesIncludeApplicableTaxes && input.UnitPriceGrossMinor > 0 && input.UnitPriceGrossMinor <= CommercialRules.MaximumMinor,
                "invalid_amount", "Authorize a tax-inclusive gross unit price.");
            CC(input.PreparationMinutes == facts.Window.PreparationMinutes, "invalid_availability", "Use the authorized preparation window.");
            var spec = CommercialSpec(input.OfferedSpecification);
            if (r.DefinitionId != null) CC(spec == CommercialRules.Canonical(JE(r.SpecificationJson)), "invalid_specification", "Exact definition specification required.");
            CommercialQuotation q;
            if (quoteId == null)
            {
                CC(!await db.CommercialQuotes.AnyAsync(x => x.DemandRevisionId == r.Id && x.SellerId == seller.Id && x.LocationId == input.LocationId && x.VariantId == input.VariantId, ct), "quotation_already_exists", "Revise the existing owned quotation.", 409);
                q = new() { DemandRevisionId = r.Id, SellerId = seller.Id, LocationId = input.LocationId, VariantId = input.VariantId, State = CommercialQuoteState.Available, CreatedAt = clock.GetUtcNow() }; db.CommercialQuotes.Add(q);
            }
            else
            {
                q = await LockCommercialQuote(quoteId.Value, seller.Id, ct); CV(q.Version, input.ExpectedQuotationVersion ?? -1);
                CC(q.DemandRevisionId == r.Id && q.LocationId == input.LocationId && q.VariantId == input.VariantId && q.State == CommercialQuoteState.Available,
                    "quote_invalidated", "Only the current unconverted offer can be revised.", 409);
                CC((await db.CommercialQuoteRevisions.SingleAsync(x => x.Id == q.CurrentRevisionId, ct)).ExpiresAtUtc > clock.GetUtcNow(), "quote_expired", "Expired quotations require a fresh request.", 409);
            }
            var applied = await CommercialNewQuote(actor, d, r, q, facts, input.UnitPriceGrossMinor, input.RequestedTtlMinutes, CommercialQuoteSource.Manual, null,
                null, input.AvailableQuantity, spec, input.SellerNotes == null ? null : PublicCommercialText(input.SellerNotes, 500), ct);
            return applied.Id;
        }, ct);
        var owner = await CommercialSeller(actor, false, false, ct);
        var appliedRevision = await db.CommercialQuoteRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == result.Id && x.SellerId == owner.Id, ct) ?? throw Missing();
        var header = await db.CommercialQuotes.AsNoTracking().SingleAsync(x => x.Id == appliedRevision.QuotationId && x.SellerId == owner.Id, ct);
        return await CommercialQuoteDto(header, appliedRevision, ct);
    }
    public async Task<CommercialQuoteView> WithdrawCommercialQuote(Actor actor, Guid id, CommercialCommand input, CancellationToken ct)
    {
        CommercialWrites();
        var result = await CommercialCommand(actor, "withdraw_quote", input.IdempotencyKey, new { id, input }, async () => {
            var seller = await CommercialSeller(actor, true, true, ct);
            var snapshot = await db.CommercialQuotes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.SellerId == seller.Id, ct) ?? throw Missing();
            var revision = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == snapshot.DemandRevisionId, ct);
            var d = await LockCommercialDemand(revision.DemandId, null, ct);
            var q = await LockCommercialQuote(id, seller.Id, ct); CV(q.Version, input.ExpectedVersion);
            CC(q.State == CommercialQuoteState.Available && d.State != CommercialDemandState.Converted, "quote_invalidated", "Converted offers cannot be withdrawn.", 409);
            q.State = CommercialQuoteState.Withdrawn; q.Version++; q.UpdatedAt = clock.GetUtcNow(); Audit(actor, "CommercialQuotationWithdrawn", q); return q.Id;
        }, ct);
        return await SellerCommercialQuotation(actor, result.Id, ct);
    }
}
