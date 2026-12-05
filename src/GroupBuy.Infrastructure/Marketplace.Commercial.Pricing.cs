using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public async Task<object> CommercialConfiguration(Actor actor, Guid? sellerId, bool admin, CancellationToken ct)
    {
        Seller? seller;
        if (admin) { Admin(actor); seller = sellerId == null ? null : await db.Sellers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sellerId, ct) ?? throw Missing(); }
        else seller = await CommercialSeller(actor, false, false, ct);
        var locations = seller == null ? [] : await db.Locations.AsNoTracking().Where(x => x.SellerId == seller.Id).OrderBy(x => x.Id).Take(100).ToListAsync(ct);
        var products = admin ? await db.CommercialProducts.AsNoTracking().OrderBy(x => x.Id).Take(100).ToListAsync(ct) : [];
        return new { Seller = seller == null ? null : new { seller.Id, Version = seller.CommercialVersion, Active = seller.CommercialEnabled,
                seller.VerificationStatus, seller.Status, seller.CommercialReviewedAtUtc },
            Locations = locations.Select(x => new { x.Id, x.SellerId, Version = x.CommercialVersion, x.IsActive, x.IsPickupEnabled,
                HasCoordinates = x.Latitude != null && x.Longitude != null, CoordinatesVerified = CommercialCoordinates(x),
                CurrentLocationDigest = CommercialLocationDigest(x), x.CoordinatesVerifiedAtUtc }).ToArray(),
            Definitions = products.Select(CommercialProductDto).ToArray(), ServerTimeUtc = clock.GetUtcNow() };
    }
    public async Task<CommercialProductView> CreateCommercialProduct(Actor actor, Guid id, CommercialDefinitionRequest request, CancellationToken ct)
    {
        Admin(actor); CommercialWrites();
        var result = await CommercialCommand(actor, "create_definition", request.IdempotencyKey, new { id, request }, async () => {
            CC(id != Guid.Empty && request.ExpectedVersion == 0 && !await db.CommercialProducts.AnyAsync(x => x.Id == id, ct), "stale_version", "Definition already exists; material changes require a new identity.", 409);
            CC(await db.Categories.AnyAsync(x => x.Id == request.CategoryId && x.IsActive, ct), "invalid_category", "Choose an active category.");
            CommercialRules.Quantity(request.UnitQuantity, request.Unit);
            var spec = CommercialSpec(request.Specification);
            var row = new CommercialProductDefinition { Id = id, CategoryId = request.CategoryId, Title = PublicCommercialText(request.Title, 100),
                Brand = request.Brand == null ? null : PublicCommercialText(request.Brand, 100), Unit = request.Unit, UnitQuantity = request.UnitQuantity,
                SpecificationJson = spec, SpecificationDigest = CommercialRules.Digest(CJ(new { request.CategoryId, request.Unit, request.UnitQuantity, request.Brand, Specification = spec })),
                IsActive = true, Version = 1, CreatedByUserId = actor.UserId, CreatedAt = clock.GetUtcNow(), UpdatedAt = clock.GetUtcNow() };
            db.CommercialProducts.Add(row); Audit(actor, "CommercialDefinitionCreated", row); return row.Id;
        }, ct);
        return CommercialProductDto(await db.CommercialProducts.AsNoTracking().SingleAsync(x => x.Id == result.Id, ct));
    }
    public async Task<CommercialProductView> SetCommercialProductState(Actor actor, Guid id, CommercialStateRequest request, CancellationToken ct)
    {
        Admin(actor); CommercialWrites();
        var result = await CommercialCommand(actor, "definition_state", request.IdempotencyKey, new { id, request }, async () => {
            var row = await db.CommercialProducts.FromSqlInterpolated($"SELECT * FROM commercial_products WHERE \"Id\" = {id} FOR UPDATE").SingleOrDefaultAsync(ct) ?? throw Missing();
            await db.Entry(row).ReloadAsync(ct); CV(row.Version, request.ExpectedVersion);
            row.IsActive = request.Active; row.Version++; row.UpdatedAt = clock.GetUtcNow(); Audit(actor, "CommercialDefinitionStateChanged", row, CT(request.Reason, 200)); return row.Id;
        }, ct);
        return CommercialProductDto(await db.CommercialProducts.AsNoTracking().SingleAsync(x => x.Id == result.Id, ct));
    }
    public async Task<object> ActivateCommercialSeller(Actor actor, Guid id, CommercialActivationRequest request, CancellationToken ct)
    {
        Admin(actor); CommercialWrites(); CT(request.Reason, 200); CT(request.ReviewedEvidenceReference, 200);
        await CommercialCommand(actor, "seller_activation", request.IdempotencyKey, new { id, request }, async () => {
            CC(await db.Sellers.AnyAsync(x => x.Id == id, ct), "not_found", "Seller not found.", 404);
            var seller = await LockSeller(id, ct); CV(seller.CommercialVersion, request.ExpectedVersion);
            CC(!request.DesiredEnabled || Eligible(seller) && await db.UsersProfile.AnyAsync(x => x.Id == seller.OwnerUserId && x.Status == AccountStatus.Active, ct), "seller_ineligible", "Approved active seller/account required.", 409);
            seller.CommercialEnabled = request.DesiredEnabled; seller.CommercialVersion++; seller.CommercialReviewedAtUtc = clock.GetUtcNow();
            seller.CommercialReviewedByUserId = actor.UserId; seller.CommercialEvidenceReference = request.ReviewedEvidenceReference;
            Audit(actor, "CommercialSellerActivationReviewed", seller, request.Reason); return seller.Id;
        }, ct);
        return await CommercialConfiguration(actor, id, true, ct);
    }
    public async Task<object> VerifyCommercialLocation(Actor actor, Guid id, CommercialVerificationRequest request, CancellationToken ct)
    {
        Admin(actor); CommercialWrites(); CT(request.Reason, 200); CT(request.ReviewedEvidenceReference, 200);
        var sellerId = await db.Locations.Where(x => x.Id == id).Select(x => (Guid?)x.SellerId).SingleOrDefaultAsync(ct) ?? throw Missing();
        await CommercialCommand(actor, "verify_location", request.IdempotencyKey, new { id, request }, async () => {
            await LockSeller(sellerId, ct); var location = await db.Locations.SingleAsync(x => x.Id == id, ct); await db.Entry(location).ReloadAsync(ct);
            CV(location.CommercialVersion, request.ExpectedVersion);
            CC(location.Latitude != null && location.Longitude != null && location.IsActive && request.CurrentLocationDigest == CommercialLocationDigest(location),
                "invalid_location_verification", "Review actual current coordinates/address first.", 409);
            CommercialRules.Point(location.Latitude!.Value, location.Longitude!.Value);
            location.CoordinatesVerificationDigest = request.CurrentLocationDigest; location.CoordinatesVerifiedAtUtc = clock.GetUtcNow();
            location.CoordinatesReviewedByUserId = actor.UserId; location.CommercialVersion++;
            Audit(actor, "CommercialCoordinatesVerified", location, request.Reason); return location.Id;
        }, ct);
        return await CommercialConfiguration(actor, sellerId, true, ct);
    }
    private async Task<ProductVariant> CommercialVariant(Guid seller, Guid variant, Guid location, CancellationToken ct)
    {
        var row = await db.Variants.AsNoTracking().SingleOrDefaultAsync(x => x.Id == variant && x.SellerId == seller && x.IsActive && PublicProducts.Any(p => p.Id == x.ProductId && p.ProductType == ProductType.Physical), ct) ?? throw Missing();
        CC(await db.Locations.AnyAsync(x => x.Id == location && x.SellerId == seller && x.IsActive && x.IsPickupEnabled, ct), "not_found", "Pickup location unavailable.", 404);
        return row;
    }
    private async Task<CommercialPricingRevision> CommercialPricingTerms(Actor actor, CommercialPricingRule rule, int number, CommercialPricingRevisionRequest input, CancellationToken ct)
    {
        if (input == null) throw CE("invalid_request", "Pricing revision is required.", 400);
        var variant = await CommercialVariant(rule.SellerId, rule.VariantId, rule.LocationId, ct);
        var definition = await db.CommercialProducts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == rule.DefinitionId && x.IsActive, ct) ?? throw Missing();
        CC(definition.Unit == variant.UnitOfMeasure && definition.UnitQuantity == variant.UnitQuantity &&
            await db.Products.AnyAsync(x => x.Id == variant.ProductId && x.CategoryId == definition.CategoryId, ct), "invalid_definition", "Exact definition/category/package mapping is required.");
        CommercialRules.Slabs(input.Slabs, variant.UnitOfMeasure);
        CC(input.PricesIncludeApplicableTaxes, "invalid_tax_configuration", "Seller prices must include applicable product taxes; no tax rate is inferred.");
        CC(input.QuoteTtlMinutes is >= 10 and <= 60 && (input.EffectiveUntilUtc == null || input.EffectiveUntilUtc > input.EffectiveFromUtc), "invalid_pricing", "Invalid effective dates or 10–60-minute validity.");
        return new() { RuleId = rule.Id, Number = number, SlabsJson = CJ(input.Slabs.OrderBy(x => x.MinimumInclusive).ToArray()),
            EffectiveFromUtc = input.EffectiveFromUtc.ToUniversalTime(), EffectiveUntilUtc = input.EffectiveUntilUtc?.ToUniversalTime(), QuoteTtlMinutes = input.QuoteTtlMinutes,
            PricesIncludeApplicableTaxes = true, AuthorizedByUserId = actor.UserId, CreatedAtUtc = clock.GetUtcNow() };
    }
    private async Task<CommercialPricingView> CommercialRuleDto(CommercialPricingRule row, CancellationToken ct)
    {
        var rev = await db.CommercialPricingRevisions.AsNoTracking().SingleAsync(x => x.Id == row.CurrentRevisionId, ct);
        return new(row.Id, row.Version, row.SellerId, row.VariantId, row.LocationId, row.DefinitionId, row.IsActive, rev.Id, rev.Number,
            new(row.Version, "", CR<CommercialSlab[]>(rev.SlabsJson), rev.EffectiveFromUtc, rev.EffectiveUntilUtc, rev.PricesIncludeApplicableTaxes, rev.QuoteTtlMinutes), clock.GetUtcNow());
    }
    public async Task<CommercialPricingView> SaveCommercialPricing(Actor actor, Guid id, CommercialPricingRequest input, CancellationToken ct)
    {
        CommercialWrites();
        var result = await CommercialCommand(actor, "create_pricing", input.IdempotencyKey, new { id, input }, async () => {
            var seller = await CommercialSeller(actor, true, true, ct);
            var existing=await db.CommercialPricingRules.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
            CC(existing==null || existing.SellerId==seller.Id,"not_found","Rule not found.",404);
            CC(input.ExpectedVersion == 0 && id != Guid.Empty && existing==null, "stale_version", "Rule already exists.", 409);
            CC(!await db.CommercialPricingRules.AnyAsync(x => x.SellerId == seller.Id && x.VariantId == input.VariantId && x.LocationId == input.LocationId && x.DefinitionId == input.DefinitionId, ct), "pricing_overlap", "A rule identity already exists.", 409);
            var row = new CommercialPricingRule { Id = id, SellerId = seller.Id, VariantId = input.VariantId, LocationId = input.LocationId, DefinitionId = input.DefinitionId, Version = 1, RevisionNumber = 1, IsActive = true, CreatedAt = clock.GetUtcNow(), UpdatedAt = clock.GetUtcNow() };
            var revision = await CommercialPricingTerms(actor, row, 1, input.InitialRevision, ct); row.CurrentRevisionId = revision.Id;
            db.CommercialPricingRules.Add(row); db.CommercialPricingRevisions.Add(revision); Audit(actor, "CommercialPricingAuthorized", row); return row.Id;
        }, ct);
        return await GetCommercialPricing(actor, result.Id, ct);
    }
    public async Task<CommercialPricingView> ReviseCommercialPricing(Actor actor, Guid id, CommercialPricingRevisionRequest input, CancellationToken ct)
    {
        CommercialWrites();
        var result = await CommercialCommand(actor, "revise_pricing", input.IdempotencyKey, new { id, input }, async () => {
            var seller = await CommercialSeller(actor, true, true, ct);
            var row = await db.CommercialPricingRules.SingleOrDefaultAsync(x => x.Id == id && x.SellerId == seller.Id, ct) ?? throw Missing(); await db.Entry(row).ReloadAsync(ct); CV(row.Version, input.ExpectedVersion);
            var revision = await CommercialPricingTerms(actor, row, row.RevisionNumber + 1, input, ct); db.CommercialPricingRevisions.Add(revision);
            row.CurrentRevisionId = revision.Id; row.RevisionNumber++; row.Version++; row.UpdatedAt = clock.GetUtcNow(); Audit(actor, "CommercialPricingRevised", row); return row.Id;
        }, ct);
        return await GetCommercialPricing(actor, result.Id, ct);
    }
    public async Task<CommercialPricingView> SetCommercialPricingState(Actor actor, Guid id, CommercialStateRequest input, CancellationToken ct)
    {
        CommercialWrites();
        var result = await CommercialCommand(actor, "pricing_state", input.IdempotencyKey, new { id, input }, async () => {
            var seller = await CommercialSeller(actor, true, true, ct); var row = await db.CommercialPricingRules.SingleOrDefaultAsync(x => x.Id == id && x.SellerId == seller.Id, ct) ?? throw Missing();
            await db.Entry(row).ReloadAsync(ct); CV(row.Version, input.ExpectedVersion); row.IsActive = input.Active; row.Version++; row.UpdatedAt = clock.GetUtcNow(); Audit(actor, "CommercialPricingStateChanged", row); return row.Id;
        }, ct);
        return await GetCommercialPricing(actor, result.Id, ct);
    }
    public async Task<CommercialPricingView> GetCommercialPricing(Actor actor, Guid id, CancellationToken ct)
    {
        var seller = await CommercialSeller(actor, false, false, ct);
        return await CommercialRuleDto(await db.CommercialPricingRules.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.SellerId == seller.Id, ct) ?? throw Missing(), ct);
    }
    public async Task<PageResponse<CommercialPricingView>> MyCommercialPricing(Actor actor, PageRequest page, Guid? variant, bool? active, CancellationToken ct)
    {
        var seller = await CommercialSeller(actor, false, false, ct); Page(page);
        var q = db.CommercialPricingRules.AsNoTracking().Where(x => x.SellerId == seller.Id && (variant == null || x.VariantId == variant) && (active == null || x.IsActive == active));
        var items = new List<CommercialPricingView>(); foreach (var row in await q.OrderBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct)) items.Add(await CommercialRuleDto(row, ct));
        return new(items, page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<PageResponse<CommercialPricingRevisionView>> CommercialPricingHistory(Actor actor, Guid id, PageRequest page, CancellationToken ct)
    {
        var seller=await CommercialSeller(actor,false,false,ct); Page(page);
        var rule=await db.CommercialPricingRules.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && x.SellerId==seller.Id,ct)??throw Missing();
        var query=db.CommercialPricingRevisions.AsNoTracking().Where(x=>x.RuleId==rule.Id);
        var rows=await query.OrderByDescending(x=>x.Number).ThenBy(x=>x.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        var now=clock.GetUtcNow();
        return new(rows.Select(x=>new CommercialPricingRevisionView(x.Id,x.RuleId,x.Number,x.Id==rule.CurrentRevisionId,
            CR<CommercialSlab[]>(x.SlabsJson),x.EffectiveFromUtc,x.EffectiveUntilUtc,x.PricesIncludeApplicableTaxes,x.QuoteTtlMinutes,x.CreatedAtUtc,now)).ToArray(),
            page.Page,page.PageSize,await query.CountAsync(ct));
    }
    private async Task<CommercialWindowView> CommercialWindowDto(CommercialAvailabilityWindow w, CancellationToken ct)
    {
        var used = await CommercialCapacity(w.Id, ct);
        return new(w.Id, w.Version, new(w.Version, "", w.LocationId, w.VariantId, w.AcceptFromUtc, w.AcceptUntilUtc, w.FulfillFromUtc, w.FulfillUntilUtc,
            w.PreparationMinutes, w.CapacityQuantity, w.AttestedAtUtc, w.ValidUntilUtc, w.IsActive), used.Active, used.Consumed, w.CapacityQuantity - used.Active - used.Consumed, clock.GetUtcNow());
    }
    public async Task<CommercialWindowView> SaveCommercialWindow(Actor actor, Guid id, CommercialWindowRequest input, CancellationToken ct)
    {
        input=input with { AcceptFromUtc=input.AcceptFromUtc.ToUniversalTime(),AcceptUntilUtc=input.AcceptUntilUtc.ToUniversalTime(),
            FulfillFromUtc=input.FulfillFromUtc.ToUniversalTime(),FulfillUntilUtc=input.FulfillUntilUtc.ToUniversalTime(),
            AttestedAtUtc=input.AttestedAtUtc.ToUniversalTime(),ValidUntilUtc=input.ValidUntilUtc.ToUniversalTime() };
        CommercialWrites();
        var result = await CommercialCommand(actor, "save_window", input.IdempotencyKey, new { id, input }, async () => {
            var seller = await CommercialSeller(actor, true, true, ct); var variant = await CommercialVariant(seller.Id, input.VariantId, input.LocationId, ct);
            CC(id != Guid.Empty && input.AcceptUntilUtc > input.AcceptFromUtc && input.FulfillUntilUtc > input.FulfillFromUtc && input.ValidUntilUtc >= input.AcceptUntilUtc &&
                input.AttestedAtUtc <= clock.GetUtcNow() && input.PreparationMinutes is >= 0 and <= 1440, "invalid_availability", "Use actual valid acceptance, fulfillment and freshness windows.");
            CC(input.CapacityQuantity >= 0 && input.CapacityQuantity <= 1_000_000 && decimal.Round(input.CapacityQuantity, 3) == input.CapacityQuantity &&
                (variant.UnitOfMeasure is not (UnitOfMeasure.Piece or UnitOfMeasure.Pack) || input.CapacityQuantity == decimal.Truncate(input.CapacityQuantity)), "invalid_quantity", "Invalid capacity quantity.");
            var row = await db.CommercialWindows.SingleOrDefaultAsync(x => x.Id == id, ct);
            CC(row == null || row.SellerId == seller.Id, "not_found", "Window not found.", 404);
            if (row == null) { CV(0, input.ExpectedVersion); row = new() { Id = id, SellerId = seller.Id, CreatedAt = clock.GetUtcNow() }; db.CommercialWindows.Add(row); }
            else { await db.Entry(row).ReloadAsync(ct); CV(row.Version, input.ExpectedVersion); CC(row.LocationId == input.LocationId && row.VariantId == input.VariantId, "invalid_availability", "Window identity is immutable.", 409); }
            var used = await CommercialCapacity(id, ct);
            CC(input.CapacityQuantity >= used.Active + used.Consumed, "capacity_unavailable", "Window must cover committed and consumed work.", 409);
            if (used.Active + used.Consumed > 0)
                CC(row.AcceptFromUtc == input.AcceptFromUtc && row.AcceptUntilUtc == input.AcceptUntilUtc && row.FulfillFromUtc == input.FulfillFromUtc && row.FulfillUntilUtc == input.FulfillUntilUtc && row.PreparationMinutes == input.PreparationMinutes,
                    "capacity_unavailable", "Committed fulfillment terms cannot change.", 409);
            CC(!input.Active || !await db.CommercialWindows.AnyAsync(x => x.Id != id && x.SellerId == seller.Id && x.VariantId == input.VariantId && x.LocationId == input.LocationId && x.IsActive && x.FulfillFromUtc < input.FulfillUntilUtc && x.FulfillUntilUtc > input.FulfillFromUtc, ct),
                "pricing_overlap", "Active capacity windows must not overlap.", 409);
            row.LocationId = input.LocationId; row.VariantId = input.VariantId; row.AcceptFromUtc = input.AcceptFromUtc.ToUniversalTime(); row.AcceptUntilUtc = input.AcceptUntilUtc.ToUniversalTime();
            row.FulfillFromUtc = input.FulfillFromUtc.ToUniversalTime(); row.FulfillUntilUtc = input.FulfillUntilUtc.ToUniversalTime(); row.PreparationMinutes = input.PreparationMinutes; row.CapacityQuantity = input.CapacityQuantity;
            row.AttestedAtUtc = input.AttestedAtUtc.ToUniversalTime(); row.ValidUntilUtc = input.ValidUntilUtc.ToUniversalTime(); row.IsActive = input.Active; row.Version++; row.UpdatedAt = clock.GetUtcNow();
            Audit(actor, "CommercialAvailabilityAuthorized", row); return row.Id;
        }, ct);
        return await CommercialWindowDto(await db.CommercialWindows.AsNoTracking().SingleAsync(x => x.Id == result.Id, ct), ct);
    }
    public async Task<PageResponse<CommercialWindowView>> MyCommercialWindows(Actor actor, PageRequest page, Guid? variant, Guid? location, CancellationToken ct)
    {
        var seller = await CommercialSeller(actor, false, false, ct); Page(page);
        var q = db.CommercialWindows.AsNoTracking().Where(x => x.SellerId == seller.Id && (variant == null || x.VariantId == variant) && (location == null || x.LocationId == location));
        var items = new List<CommercialWindowView>(); foreach (var w in await q.OrderBy(x => x.FulfillFromUtc).ThenBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct)) items.Add(await CommercialWindowDto(w, ct));
        return new(items, page.Page, page.PageSize, await q.CountAsync(ct));
    }
}
