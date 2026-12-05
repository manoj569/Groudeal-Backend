using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private async Task<CommercialDemandRevision> CommercialDraft(Actor actor, Guid demand, int number, CommercialDraftRequest request, CancellationToken ct)
    {
        CommercialRules.Quantity(request.Quantity, request.Unit);
        CC(request.UnitQuantity > 0 && request.UnitQuantity <= 1_000_000 && decimal.Round(request.UnitQuantity, 3) == request.UnitQuantity, "invalid_package", "Use an exact positive package quantity.");
        CC(await db.Categories.AnyAsync(x => x.Id == request.CategoryId && x.IsActive, ct), "invalid_category", "Choose an active category.");
        var spec = CommercialSpec(request.Specification);
        var definitionId = request.DefinitionId;
        if (request.ProductVariantId != null)
        {
            var variant = await db.Variants.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.ProductVariantId && x.IsActive && PublicProducts.Any(p => p.Id == x.ProductId && p.CategoryId == request.CategoryId && p.ProductType == ProductType.Physical), ct) ?? throw Missing();
            CC(request.ProductId == null || request.ProductId == variant.ProductId, "invalid_product", "Variant does not match product.");
            CC(variant.UnitOfMeasure == request.Unit && variant.UnitQuantity == request.UnitQuantity, "invalid_package", "Variant unit/package does not match.");
            var mapped = await db.CommercialPricingRules.Where(x => x.VariantId == variant.Id && x.IsActive && db.CommercialProducts.Any(p => p.Id == x.DefinitionId && p.IsActive)).Select(x => x.DefinitionId).Distinct().Take(2).ToArrayAsync(ct);
            if (definitionId == null && mapped.Length == 1) definitionId = mapped[0];
            CC(definitionId == null || await db.CommercialPricingRules.AnyAsync(x => x.VariantId == variant.Id && x.DefinitionId == definitionId && x.IsActive && db.CommercialProducts.Any(p => p.Id == x.DefinitionId && p.IsActive), ct), "invalid_definition", "Choose an explicitly mapped definition.");
        }
        if (request.ProductId != null)
            CC(await PublicProducts.AnyAsync(x => x.Id == request.ProductId && x.CategoryId == request.CategoryId && x.ProductType == ProductType.Physical, ct), "invalid_product", "Choose an eligible physical product.");
        if (definitionId is { } id)
        {
            var definition = await db.CommercialProducts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct) ?? throw Missing();
            CC(definition.CategoryId == request.CategoryId && definition.Unit == request.Unit && definition.UnitQuantity == request.UnitQuantity,
                "invalid_definition", "Definition category/unit/package does not match.");
            CC(request.Specification == null || spec == CommercialRules.Canonical(JE(definition.SpecificationJson)), "invalid_specification", "Exact definition specification is required.");
            CC(request.BrandPreference == null || string.Equals(request.BrandPreference, definition.Brand, StringComparison.OrdinalIgnoreCase), "invalid_specification", "Brand must match the selected definition.");
            spec = CommercialRules.Canonical(JE(definition.SpecificationJson));
        }
        if (request.Location != null) CommercialRules.Point(request.Location.Latitude, request.Location.Longitude);
        CC(request.RadiusKm == null || request.RadiusKm is 1 or 2 or 5 or 10, "invalid_radius", "Choose 1, 2, 5 or 10 km.");
        CC(request.FulfillmentPreference == null || Enum.IsDefined(request.FulfillmentPreference.Value), "invalid_fulfillment", "Choose a supported preference.");
        CC(request.ExpectedBudgetMinor == null || request.ExpectedBudgetMinor is >= 0 and <= CommercialRules.MaximumMinor, "invalid_amount", "Invalid advisory budget.");
        if (request.ServiceArea != null) CC(System.Text.RegularExpressions.Regex.IsMatch(request.ServiceArea, "^[a-z0-9-]{1,80}$"), "invalid_service_area", "Use a configured area identifier.");
        return new() { DemandId = demand, Number = number, CategoryId = request.CategoryId, DefinitionId = definitionId,
            ProductId = request.ProductId, ProductVariantId = request.ProductVariantId,
            Description = PublicCommercialText(request.Description, 500), SpecificationJson = spec,
            BrandPreference = request.BrandPreference == null ? null : PublicCommercialText(request.BrandPreference, 100),
            Quantity = request.Quantity, Unit = request.Unit, UnitQuantity = request.UnitQuantity,
            RadiusKm = request.RadiusKm, ServiceArea = request.ServiceArea, RequiredAtUtc = request.RequiredAtUtc?.ToUniversalTime(),
            FulfillmentPreference = request.FulfillmentPreference,
            PrivateCiphertext = CommercialProtector(actor.UserId).Protect(CJ(new CommercialPrivate(request.Location, request.ExpectedBudgetMinor,
                request.PrivateInstructions == null ? null : CT(request.PrivateInstructions, 1000)))),
            NotifyWhenAvailable = request.NotifyWhenAvailable, NotifyBeforeExpiry = request.NotifyBeforeExpiry, CreatedAtUtc = clock.GetUtcNow() };
    }
    private async Task CommercialPublishable(CommercialDemand d, CommercialDemandRevision r, CancellationToken ct)
    {
        var privateData = CommercialPrivateData(d, r);
        CC(privateData.Location != null && r.RadiusKm != null, "coordinates_required", "Actual location and supported radius are required.");
        CC(r.RequiredAtUtc > clock.GetUtcNow().AddSeconds(360), "invalid_required_time", "Leave enough time for safe checkout and preparation.");
        CC(r.FulfillmentPreference != null, "invalid_fulfillment", "Choose a fulfillment preference.");
        await CommercialArea(r, null, ct);
    }
    private async Task CommercialSchedule(string stage, Guid item, DateTimeOffset? due, CancellationToken ct)
    {
        var job = await db.PilotJobs.SingleOrDefaultAsync(x => x.Stage == stage && x.ItemId == item, ct);
        if (job == null) CommercialJob(stage, item, due);
        else if (job.State != PilotJobState.Running) { job.NextAttemptAtUtc = due; job.State = PilotJobState.Ready; }
    }
    private async Task CommercialStartMatching(CommercialDemand d, CommercialDemandRevision r, CancellationToken ct)
    {
        d.MatchingState = CommercialMatchingState.Pending; d.OutcomeJson = "[]"; d.ManualDeadlineUtc = null;
        d.ExpiresAtUtc = new[] { clock.GetUtcNow().AddDays(1), r.RequiredAtUtc!.Value }.Min();
        CommercialJob("commercial_quote_generation", r.Id);
        await CommercialSchedule("commercial_demand_expiry", d.Id, d.ExpiresAtUtc, ct);
    }
    public async Task<CommercialDemandView> CreateCommercialDemand(Actor actor, CommercialDraftRequest request, CancellationToken ct)
    {
        CommercialWrites(); await CommercialCustomer(actor, ct);
        var result = await CommercialCommand(actor, "create_demand", request.IdempotencyKey, request, async () => {
            await CommercialVersionQuota(actor, "create_demand", null, ct);
            var d = new CommercialDemand { CustomerId = actor.UserId, State = CommercialDemandState.Draft, Version = 1, RevisionNumber = 1, ExpiresAtUtc = clock.GetUtcNow().AddDays(1), CreatedAt = clock.GetUtcNow(), UpdatedAt = clock.GetUtcNow() };
            var r = await CommercialDraft(actor, d.Id, 1, request, ct); d.CurrentRevisionId = r.Id;
            db.CommercialDemands.Add(d); db.CommercialDemandRevisions.Add(r);
            CommercialJob("commercial_demand_expiry", d.Id, d.ExpiresAtUtc);
            Notify(actor.UserId, NotificationType.CommercialDemandCreated, r.Id); Audit(actor, "CommercialDemandCreated", d);
            return d.Id;
        }, ct);
        return (await GetCommercialDemand(actor, result.Id, ct)) with { Replayed = result.Replayed };
    }
    private static CommercialDemandState CommercialDemandEffectiveState(CommercialDemand d, DateTimeOffset now) =>
        d.State is CommercialDemandState.Draft or CommercialDemandState.Open && d.ExpiresAtUtc <= now ? CommercialDemandState.Expired : d.State;
    private async Task<CommercialDemandView> CommercialDemandDto(CommercialDemand d, CancellationToken ct)
    {
        var r = await db.CommercialDemandRevisions.AsNoTracking().SingleAsync(x => x.Id == d.CurrentRevisionId && x.DemandId == d.Id, ct);
        var secret = CommercialPrivateData(d, r); var now = clock.GetUtcNow();
        var selection = await db.CommercialSelections.AsNoTracking().SingleOrDefaultAsync(x => x.DemandId == d.Id, ct);
        var state = CommercialDemandEffectiveState(d, now);
        var display = state.ToString();
        if (state == CommercialDemandState.Open)
        {
            var hasQuotes = await db.CommercialQuotes.AnyAsync(x => x.DemandRevisionId == r.Id && x.State == CommercialQuoteState.Available && db.CommercialQuoteRevisions.Any(v => v.Id == x.CurrentRevisionId && v.ExpiresAtUtc > now), ct);
            display = hasQuotes ? "QuotationsAvailable" : d.ManualDeadlineUtc > now ? "ManualQuotationsPending" :
                d.MatchingState is CommercialMatchingState.Pending or CommercialMatchingState.Running ? "AwaitingQuotations" : "NoQuotationsAvailable";
        }
        if (selection != null) display = CommercialOrderDisplay(await db.InstantOrders.AsNoTracking().SingleAsync(x => x.Id == selection.InstantOrderId, ct));
        var body = new CommercialDraftRequest(r.CategoryId, r.Description, r.Quantity, r.Unit, r.UnitQuantity, "", r.DefinitionId, r.ProductId, r.ProductVariantId,
            JE(r.SpecificationJson), r.BrandPreference, secret.Location, r.ServiceArea, r.RadiusKm, r.RequiredAtUtc, r.FulfillmentPreference,
            secret.ExpectedBudgetMinor, secret.PrivateInstructions, r.NotifyWhenAvailable, r.NotifyBeforeExpiry, d.Version);
        return new(d.Id, d.Version, r.Id, r.Number, state, display, body, d.MatchingState, CR<string[]>(d.OutcomeJson), d.CreatedAt,
            d.ExpiresAtUtc, d.ManualDeadlineUtc, d.LastMatchedAtUtc, selection == null ? null : new(selection.InstantOrderId), now,
            state is CommercialDemandState.Draft or CommercialDemandState.Open, state is CommercialDemandState.Draft or CommercialDemandState.Open || selection != null && display == "PaymentPending");
    }
    public async Task<CommercialDemandView> GetCommercialDemand(Actor actor, Guid id, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct);
        return await CommercialDemandDto(await db.CommercialDemands.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == actor.UserId, ct) ?? throw Missing(), ct);
    }
    public async Task<PageResponse<CommercialDemandView>> MyCommercialDemands(Actor actor, PageRequest page, CommercialDemandState? state, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct); Page(page); CC(state == null || Enum.IsDefined(state.Value), "invalid_state", "Invalid state.");
        var now = clock.GetUtcNow(); var q = db.CommercialDemands.AsNoTracking().Where(x => x.CustomerId == actor.UserId);
        if (state != null) q = state == CommercialDemandState.Expired ? q.Where(x => x.State == state || (x.State == CommercialDemandState.Open || x.State == CommercialDemandState.Draft) && x.ExpiresAtUtc <= now)
            : q.Where(x => x.State == state && (state != CommercialDemandState.Draft && state != CommercialDemandState.Open || x.ExpiresAtUtc > now));
        var items = new List<CommercialDemandView>(); foreach (var d in await q.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct)) items.Add(await CommercialDemandDto(d, ct));
        return new(items, page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<CommercialDemandView> ReviseCommercialDemand(Actor actor, Guid id, CommercialDraftRequest request, CancellationToken ct)
    {
        CommercialWrites(); await CommercialCustomer(actor, ct);
        var result = await CommercialCommand(actor, "revise_demand", request.IdempotencyKey, new { id, request }, async () => {
            var d = await LockCommercialDemand(id, actor.UserId, ct); CV(d.Version, request.ExpectedVersion ?? -1);
            CC(CommercialDemandEffectiveState(d, clock.GetUtcNow()) is CommercialDemandState.Draft or CommercialDemandState.Open, "demand_not_editable", "Request is no longer editable.", 409);
            var r = await CommercialDraft(actor, d.Id, d.RevisionNumber + 1, request, ct);
            if (d.State == CommercialDemandState.Open) await CommercialPublishable(d, r, ct);
            db.CommercialDemandRevisions.Add(r); d.CurrentRevisionId = r.Id; d.RevisionNumber++; d.Version++; d.UpdatedAt = clock.GetUtcNow();
            if (d.State == CommercialDemandState.Open) await CommercialStartMatching(d, r, ct);
            Audit(actor, "CommercialDemandRevised", d); return d.Id;
        }, ct);
        return (await GetCommercialDemand(actor, result.Id, ct)) with { Replayed = result.Replayed };
    }
    public async Task<CommercialDemandView> PublishCommercialDemand(Actor actor, Guid id, CommercialCommand request, CancellationToken ct)
    {
        CommercialWrites(); await CommercialCustomer(actor, ct);
        var result = await CommercialCommand(actor, "publish_demand", request.IdempotencyKey, new { id, request }, async () => {
            var d = await LockCommercialDemand(id, actor.UserId, ct); CV(d.Version, request.ExpectedVersion);
            CC(CommercialDemandEffectiveState(d, clock.GetUtcNow()) == CommercialDemandState.Draft, "demand_not_editable", "Only an eligible draft can be published.", 409);
            var r = await db.CommercialDemandRevisions.SingleAsync(x => x.Id == d.CurrentRevisionId, ct); await CommercialPublishable(d, r, ct);
            d.State = CommercialDemandState.Open; d.Version++; d.UpdatedAt = clock.GetUtcNow();
            await CommercialStartMatching(d, r, ct); Audit(actor, "CommercialDemandPublished", d); return d.Id;
        }, ct);
        return (await GetCommercialDemand(actor, result.Id, ct)) with { Replayed = result.Replayed };
    }
    public async Task<CommercialDemandView> CancelCommercialDemand(Actor actor, Guid id, CommercialCommand request, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct);
        var own = await db.CommercialDemands.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == actor.UserId, ct) ?? throw Missing();
        if (own.State == CommercialDemandState.Converted)
        {
            var cancelled = await CommercialCommand(actor, "cancel_converted_demand", request.IdempotencyKey, new { id, request }, async () => {
                var selection = await db.CommercialSelections.AsNoTracking().SingleAsync(x => x.DemandId == id && x.CustomerId == actor.UserId, ct);
                await LockSeller(selection.SellerId, ct);
                var d = await LockCommercialDemand(id, actor.UserId, ct); CV(d.Version, request.ExpectedVersion);
                var order = await db.InstantOrders.SingleAsync(x => x.Id == selection.InstantOrderId, ct); await db.Entry(order).ReloadAsync(ct);
                await CancelInstantOrderLocked(actor, order, ct); return id;
            }, ct);
            return (await GetCommercialDemand(actor, id, ct)) with { Replayed = cancelled.Replayed };
        }
        var result = await CommercialCommand(actor, "cancel_demand", request.IdempotencyKey, new { id, request }, async () => {
            var d = await LockCommercialDemand(id, actor.UserId, ct); CV(d.Version, request.ExpectedVersion);
            CC(d.State is CommercialDemandState.Draft or CommercialDemandState.Open or CommercialDemandState.Cancelled,
                "demand_not_editable", "Request cannot be cancelled.", 409);
            if (d.State != CommercialDemandState.Cancelled) { d.State = CommercialDemandState.Cancelled; d.ClosedAtUtc = d.UpdatedAt = clock.GetUtcNow(); d.Version++; Audit(actor, "CommercialDemandCancelled", d); }
            return d.Id;
        }, ct);
        return (await GetCommercialDemand(actor, result.Id, ct)) with { Replayed = result.Replayed };
    }
    public async Task<CommercialDemandView> RequestCommercialQuotes(Actor actor, Guid id, CommercialQuoteRequest request, CancellationToken ct)
    {
        CommercialWrites(); await CommercialCustomer(actor, ct);
        CC(request.Mode is "Manual" or "RefreshAutomatic", "invalid_mode", "Choose Manual or RefreshAutomatic.");
        var result = await CommercialCommand(actor, "request_quotes", request.IdempotencyKey, new { id, request }, async () => {
            var d = await LockCommercialDemand(id, actor.UserId, ct); CV(d.Version, request.ExpectedVersion); CommercialOpen(d, clock.GetUtcNow());
            await CommercialVersionQuota(actor, "request_quotes", id, ct);
            var r = await db.CommercialDemandRevisions.SingleAsync(x => x.Id == d.CurrentRevisionId, ct);
            if (request.Mode == "Manual")
            {
                CC(r.FulfillmentPreference == OrderFulfillmentMode.SellerPickup, "delivery_unavailable", "Direct commercial delivery is deferred.", 503);
                CC(d.ManualDeadlineUtc == null || d.ManualDeadlineUtc <= clock.GetUtcNow(), "manual_request_pending", "A manual response window is already open.", 409);
                d.ManualDeadlineUtc = new[] { clock.GetUtcNow().AddMinutes(15), d.ExpiresAtUtc, r.RequiredAtUtc!.Value }.Min();
                // Seller discovery and notification are processed durably, without exposing private request fields.
                await NotifyCommercialOpportunities(d, r, ct);
            }
            else
            {
                var ownView = (await CommercialDemandDto(d, ct)).Requirements;
                var copy = await CommercialDraft(actor, id, d.RevisionNumber + 1, ownView, ct);
                await CommercialPublishable(d, copy, ct); db.CommercialDemandRevisions.Add(copy);
                d.CurrentRevisionId = copy.Id; d.RevisionNumber++; await CommercialStartMatching(d, copy, ct);
            }
            d.Version++; d.UpdatedAt = clock.GetUtcNow(); Audit(actor, "CommercialQuoteRequestCreated", d); return d.Id;
        }, ct);
        return (await GetCommercialDemand(actor, result.Id, ct)) with { Replayed = result.Replayed };
    }
}
