using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public bool? CommercialCommandReplayed { get; private set; }
    private static readonly JsonSerializerOptions CommercialJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static string CJ<T>(T value) => JsonSerializer.Serialize(value, CommercialJson);
    private static T CR<T>(string value) => JsonSerializer.Deserialize<T>(value, CommercialJson) ?? throw new InvalidOperationException("Invalid commercial stored snapshot.");
    private static BusinessException CE(string code, string message, int status = 409) => CommercialRules.Error(code, message, status);
    private static void CC(bool valid, string code, string message, int status = 400) => CommercialRules.Check(valid, code, message, status);
    private void CommercialWrites() => CC(config.GetValue<bool>("CommercialDemand:Enabled"), "commercial_unavailable", "Commercial demand is not enabled.", 503);
    private async Task CommercialCustomer(Actor actor, CancellationToken ct)
    {
        CC(!actor.IsAdmin && await db.UsersProfile.AnyAsync(x => x.Id == actor.UserId && x.Status == AccountStatus.Active, ct), "forbidden", "Active customer required.", 403);
    }
    private async Task<Seller> CommercialSeller(Actor actor, bool locked, bool participating, CancellationToken ct)
    {
        CC(!actor.IsAdmin && await db.UsersProfile.AnyAsync(x => x.Id == actor.UserId && x.Status == AccountStatus.Active, ct), "forbidden", "Active seller required.", 403);
        var seller = await db.Sellers.SingleOrDefaultAsync(x => x.OwnerUserId == actor.UserId, ct) ?? throw Missing();
        if (locked) seller = await LockSeller(seller.Id, ct);
        if (participating) CC(Eligible(seller) && seller.CommercialEnabled, "commercial_activation_required", "Approved commercial activation is required.", 403);
        return seller;
    }
    private static string CT(string? value, int maximum, bool required = true)
    {
        CC(value != null || !required, "invalid_request", "Required text is missing.");
        var text = value?.Trim() ?? "";
        CC((!required || text.Length > 0) && text.Length <= maximum && !text.Any(char.IsControl), "invalid_request", "Invalid text length or control characters.");
        return text;
    }
    private static string PublicCommercialText(string? value, int maximum, bool required = true)
    {
        var text = CT(value, maximum, required);
        CC(!text.Contains('@') && !text.Contains('<') && !text.Contains('>') && !text.Contains("://", StringComparison.Ordinal) &&
            !Regex.IsMatch(text, @"\d[\d\s+()-]{7,}\d", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)),
            "invalid_specification", "Use product requirements without contact details, links or markup.");
        return text;
    }
    private static string CommercialSpec(JsonElement? input)
    {
        if (input is null || input.Value.ValueKind == JsonValueKind.Null) return "{}";
        var value = input.Value;
        CC(value.ValueKind == JsonValueKind.Object && value.GetRawText().Length <= 4000, "invalid_specification", "Use a bounded specification object.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in value.EnumerateObject())
        {
            CC(names.Add(p.Name) && Regex.IsMatch(p.Name, "^[A-Za-z][A-Za-z0-9_-]{0,39}$") &&
                !Regex.IsMatch(p.Name, "contact|phone|address|email|latitude|longitude|customer", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
                "invalid_specification", "Invalid specification key.");
            CC(p.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False,
                "invalid_specification", "Use scalar product specification values.");
            PublicCommercialText(p.Value.ToString(), 200);
        }
        return CommercialRules.Canonical(value);
    }
    private IDataProtector CommercialProtector(Guid user) => protection.CreateProtector("Groudeal.CommercialDemand.Private.v1", user.ToString("N"));
    private CommercialPrivate CommercialPrivateData(CommercialDemand d, CommercialDemandRevision r) => CR<CommercialPrivate>(CommercialProtector(d.CustomerId).Unprotect(r.PrivateCiphertext));
    private static JsonElement JE(string value) => JsonSerializer.Deserialize<JsonElement>(value);
    private async Task<(Guid Id, bool Replayed)> CommercialCommand(Actor actor, string operation, string key, object payload,
        Func<Task<Guid>> mutate, CancellationToken ct)
    {
        CommercialCommandReplayed = false;
        CC(key != null && Regex.IsMatch(key, "^[A-Za-z0-9:_-]{8,100}$", RegexOptions.CultureInvariant), "invalid_idempotency_key", "Use an 8–100 character intent key.");
        var hash = CommercialRules.Digest(CommercialRules.Canonical(JsonSerializer.SerializeToElement(payload, CommercialJson)));
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Same customer advisory authority as existing Instant creation, before seller/domain locks.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({actor.UserId.ToString()}, 0))", ct);
        var old = await db.CommercialReceipts.AsNoTracking().SingleOrDefaultAsync(x => x.ActorUserId == actor.UserId && x.Operation == operation && x.IdempotencyKey == key, ct);
        if (old != null)
        {
            CC(old.RequestHash == hash, "idempotency_conflict", "Intent key was used for different terms.", 409);
            CommercialCommandReplayed = true;
            await transaction.CommitAsync(ct); return (old.ResultId, true);
        }
        var id = await mutate();
        db.CommercialReceipts.Add(new() { ActorUserId = actor.UserId, Operation = operation, IdempotencyKey = key!, RequestHash = hash, ResultId = id, CreatedAtUtc = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return (id, false);
    }
    private async Task CommercialVersionQuota(Actor actor, string operation, Guid? demand, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        if (operation == "create_demand")
        {
            CC(await db.CommercialDemands.CountAsync(x => x.CustomerId == actor.UserId && x.ExpiresAtUtc > now && (x.State == CommercialDemandState.Draft || x.State == CommercialDemandState.Open), ct) < 5,
                "rate_limited", "Too many active commercial requests.", 429);
            CC(await db.CommercialReceipts.CountAsync(x => x.ActorUserId == actor.UserId && x.Operation == operation && x.CreatedAtUtc > now.AddDays(-1), ct) < 20,
                "rate_limited", "Daily request limit reached.", 429);
        }
        if (operation is "manual_quote" or "revise_quote")
            CC(await db.CommercialReceipts.CountAsync(x => x.ActorUserId == actor.UserId && (x.Operation == "manual_quote" || x.Operation == "revise_quote") && x.CreatedAtUtc > now.AddHours(-1), ct) < 50,
                "rate_limited", "Quotation mutation limit reached.", 429);
        if (operation == "request_quotes" && demand != null)
            CC(await db.CommercialReceipts.CountAsync(x => x.ActorUserId == actor.UserId && x.Operation == operation && x.ResultId == demand && x.CreatedAtUtc > now.AddHours(-1), ct) < 5,
                "rate_limited", "Quotation request limit reached.", 429);
    }
    private async Task<CommercialDemand> LockCommercialDemand(Guid id, Guid? owner, CancellationToken ct)
    {
        var row = owner is { } user
            ? await db.CommercialDemands.FromSqlInterpolated($"SELECT * FROM commercial_demands WHERE \"Id\" = {id} AND \"CustomerId\" = {user} FOR UPDATE").SingleOrDefaultAsync(ct)
            : await db.CommercialDemands.FromSqlInterpolated($"SELECT * FROM commercial_demands WHERE \"Id\" = {id} FOR UPDATE").SingleOrDefaultAsync(ct);
        if (row == null) throw Missing(); await db.Entry(row).ReloadAsync(ct); return row;
    }
    private async Task<CommercialQuotation> LockCommercialQuote(Guid id, Guid seller, CancellationToken ct)
    {
        var row = await db.CommercialQuotes.FromSqlInterpolated($"SELECT * FROM commercial_quotations WHERE \"Id\" = {id} AND \"SellerId\" = {seller} FOR UPDATE").SingleOrDefaultAsync(ct) ?? throw Missing();
        await db.Entry(row).ReloadAsync(ct); return row;
    }
    private static void CV(long current, long expected) => CC(current == expected, "stale_version", "Resource version has changed.", 409);
    private static void CommercialOpen(CommercialDemand d, DateTimeOffset now) => CC(d.State == CommercialDemandState.Open && d.ExpiresAtUtc > now, "demand_not_editable", "The request is not open.", 409);
    private static string CommercialLocationDigest(SellerLocation l) => CommercialOrderIntegrity.LocationDigest(l);
    private static bool CommercialCoordinates(SellerLocation l) => l.Latitude != null && l.Longitude != null && l.CoordinatesVerifiedAtUtc != null &&
        l.CoordinatesReviewedByUserId != null && l.CoordinatesVerificationDigest == CommercialLocationDigest(l);
    private static string CommercialWindowDigest(CommercialAvailabilityWindow w) => CommercialOrderIntegrity.WindowDigest(w);
    private static bool CommercialWindowFits(CommercialAvailabilityWindow w, DateTimeOffset required, DateTimeOffset now) => w.IsActive &&
        w.AttestedAtUtc <= now && w.AttestedAtUtc >= now.AddHours(-24) && w.ValidUntilUtc > now &&
        w.AcceptFromUtc <= now && w.AcceptUntilUtc > now && w.FulfillFromUtc <= required && w.FulfillUntilUtc >= required && required.AddMinutes(-w.PreparationMinutes) > now;
    private async Task<(decimal Active, decimal Consumed)> CommercialCapacity(Guid window, CancellationToken ct)
    {
        var now = clock.GetUtcNow(); var q = db.InstantOrders.Where(x => x.AvailabilityWindowId == window);
        var active = await q.Where(x => x.Status == InstantOrderStatus.PendingPayment && x.ExpiresAtUtc > now || x.Status == InstantOrderStatus.Paid || x.Status == InstantOrderStatus.ReadyForPickup).SumAsync(x => x.Quantity, ct);
        var consumed = await q.Where(x => x.CompletedAtUtc != null || x.PreparationStartedAtUtc != null && (x.Status == InstantOrderStatus.RefundPending || x.Status == InstantOrderStatus.Refunded)).SumAsync(x => x.Quantity, ct);
        return (active, consumed);
    }
    private async Task CommercialArea(CommercialDemandRevision r, SellerLocation? location, CancellationToken ct)
    {
        _ = ct;
        CC(r.ServiceArea != null, "service_area_unconfigured", "Choose an approved service area.", 503);
        var area = commercialAreas.Resolve(new(ServiceArea: r.ServiceArea));
        CC(area.Supported, "outside_approved_area", "The selected area is unsupported.", 409);
        if (location != null) CC(commercialAreas.PostalCodes(area).Contains(location.PostalCode), "outside_approved_area", "Seller is outside the approved area.", 409);
        await Task.CompletedTask;
    }
    private void CommercialJob(string stage, Guid item, DateTimeOffset? due = null) => db.PilotJobs.Add(new() { Stage = stage, ItemId = item, State = PilotJobState.Ready, NextAttemptAtUtc = due });
    private static CommercialProductView CommercialProductDto(CommercialProductDefinition x) => new(x.Id, x.Version, x.CategoryId, x.Title, x.Brand, x.Unit, x.UnitQuantity, JE(x.SpecificationJson), x.SpecificationDigest, x.IsActive);

    public object CommercialCapabilities()
    {
        var enabled=config.GetValue<bool>("CommercialDemand:Enabled");string? unavailable=null;
        if(db.SellerMvpMode)enabled=enabled && db.SellerFeatures.Any(f=>f.Key=="CommercialQuotes" && f.Enabled);
        try { commercialAreas.Resolve(new()); } catch(BusinessException error) {unavailable=error.Code;}
        return new { Enabled=enabled, ConfigurationReady=unavailable==null, UnavailableReason=unavailable,
            SupportedProductTypes=new[]{"Physical"},SupportedRadiusKm=new[]{1,2,5,10},PickupAvailable=enabled && unavailable==null,
            DeliveryAvailable=false,QuoteDefaultTtlMinutes=30,ReservationDefaultMinutes=10,MinimumSelectionSeconds=360,
            MoneyUnit="Paise",TaxTreatment="IncludedUnspecified",TaxBreakdownAvailable=false,ServerTimeUtc=clock.GetUtcNow() };
    }
    public async Task<PageResponse<CommercialProductView>> CommercialProducts(PageRequest page, Guid? category, string? search, CancellationToken ct)
    {
        Page(page); var text = PublicCommercialText(search, 100, false); var q = db.CommercialProducts.AsNoTracking().Where(x => x.IsActive && db.Categories.Any(c => c.Id == x.CategoryId && c.IsActive));
        if (category != null) q = q.Where(x => x.CategoryId == category); if (text.Length > 0) q = q.Where(x => x.Title.Contains(text));
        return new((await q.OrderBy(x => x.Title).ThenBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct)).Select(CommercialProductDto).ToArray(), page.Page, page.PageSize, await q.CountAsync(ct));
    }
    public async Task<CommercialProductView> CommercialProduct(Guid id, CancellationToken ct) => CommercialProductDto(await db.CommercialProducts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct) ?? throw Missing());
}
