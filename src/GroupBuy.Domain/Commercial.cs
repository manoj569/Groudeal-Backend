using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GroupBuy.Domain;

public enum CommercialDemandState { Draft, Open, Converted, Expired, Cancelled }
public enum CommercialMatchingState { Pending, Running, Complete, Failed, Incomplete }
public enum CommercialQuoteState { Available, ConvertedToOrder, Expired, Withdrawn, Invalidated }
public enum CommercialQuoteSource { Automatic, Manual }
public enum DirectOrderSource { InstantBuy, Demand }

public sealed class CommercialProductDefinition : TrackedEntity
{
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = "";
    public string? Brand { get; set; }
    public UnitOfMeasure Unit { get; set; }
    public decimal UnitQuantity { get; set; }
    public string SpecificationJson { get; set; } = "{}";
    public string SpecificationDigest { get; set; } = "";
    public bool IsActive { get; set; }
    public long Version { get; set; }
    public Guid CreatedByUserId { get; set; }
}

public sealed class CommercialDemand : TrackedEntity
{
    public Guid CustomerId { get; set; }
    public Guid? CommunityDemandId { get; set; }
    public CommercialDemandState State { get; set; }
    public long Version { get; set; }
    public Guid CurrentRevisionId { get; set; }
    public int RevisionNumber { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ClosedAtUtc { get; set; }
    public DateTimeOffset? ManualDeadlineUtc { get; set; }
    public CommercialMatchingState MatchingState { get; set; }
    public string OutcomeJson { get; set; } = "[]";
    public DateTimeOffset? LastMatchedAtUtc { get; set; }
}

public sealed class CommercialDemandRevision : Entity
{
    public Guid DemandId { get; set; }
    public int Number { get; set; }
    public Guid CategoryId { get; set; }
    public Guid? DefinitionId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string Description { get; set; } = "";
    public string SpecificationJson { get; set; } = "{}";
    public string? BrandPreference { get; set; }
    public decimal Quantity { get; set; }
    public UnitOfMeasure Unit { get; set; }
    public decimal UnitQuantity { get; set; }
    public int? RadiusKm { get; set; }
    public string? ServiceArea { get; set; }
    public DateTimeOffset? RequiredAtUtc { get; set; }
    public OrderFulfillmentMode? FulfillmentPreference { get; set; }
    public string PrivateCiphertext { get; set; } = "";
    public bool NotifyWhenAvailable { get; set; }
    public bool NotifyBeforeExpiry { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class CommercialPricingRule : TrackedEntity
{
    public Guid SellerId { get; set; }
    public Guid LocationId { get; set; }
    public Guid VariantId { get; set; }
    public Guid DefinitionId { get; set; }
    public bool IsActive { get; set; }
    public long Version { get; set; }
    public Guid CurrentRevisionId { get; set; }
    public int RevisionNumber { get; set; }
}

public sealed class CommercialPricingRevision : Entity
{
    public Guid RuleId { get; set; }
    public int Number { get; set; }
    public string SlabsJson { get; set; } = "[]";
    public DateTimeOffset EffectiveFromUtc { get; set; }
    public DateTimeOffset? EffectiveUntilUtc { get; set; }
    public int QuoteTtlMinutes { get; set; }
    public bool PricesIncludeApplicableTaxes { get; set; }
    public Guid AuthorizedByUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class CommercialAvailabilityWindow : TrackedEntity
{
    public Guid SellerId { get; set; }
    public Guid LocationId { get; set; }
    public Guid VariantId { get; set; }
    public DateTimeOffset AcceptFromUtc { get; set; }
    public DateTimeOffset AcceptUntilUtc { get; set; }
    public DateTimeOffset FulfillFromUtc { get; set; }
    public DateTimeOffset FulfillUntilUtc { get; set; }
    public int PreparationMinutes { get; set; }
    public decimal CapacityQuantity { get; set; }
    public DateTimeOffset AttestedAtUtc { get; set; }
    public DateTimeOffset ValidUntilUtc { get; set; }
    public bool IsActive { get; set; }
    public long Version { get; set; }
}

public sealed class CommercialQuotation : TrackedEntity
{
    public Guid DemandRevisionId { get; set; }
    public Guid SellerId { get; set; }
    public Guid LocationId { get; set; }
    public Guid VariantId { get; set; }
    public CommercialQuoteState State { get; set; }
    public long Version { get; set; }
    public Guid CurrentRevisionId { get; set; }
    public int RevisionNumber { get; set; }
}

public sealed class CommercialQuotationRevision : Entity
{
    public Guid QuotationId { get; set; }
    public Guid DemandRevisionId { get; set; }
    public Guid SellerId { get; set; }
    public int Number { get; set; }
    public CommercialQuoteSource Source { get; set; }
    public Guid? PricingRevisionId { get; set; }
    public Guid AvailabilityWindowId { get; set; }
    public decimal Quantity { get; set; }
    public long UnitPriceGrossMinor { get; set; }
    public long TotalMinor { get; set; }
    public string TermsJson { get; set; } = "{}";
    public string TermsDigest { get; set; } = "";
    public Guid AuthorizedByUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
}

public sealed class CommercialSelection : Entity
{
    public Guid DemandId { get; set; }
    public Guid DemandRevisionId { get; set; }
    public Guid QuotationRevisionId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid SellerId { get; set; }
    public Guid InstantOrderId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class CommercialCommandReceipt : Entity
{
    public Guid ActorUserId { get; set; }
    public string Operation { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public Guid ResultId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public record CommercialSlab(decimal MinimumInclusive, decimal? MaximumExclusive, long UnitPriceMinor);

public static class CommercialRules
{
    public const long MaximumMinor = 9_007_199_254_740_991;
    public static BusinessException Error(string code, string message, int status = 409) => new(status, code, message);
    public static void Check(bool valid, string code, string message, int status = 400)
    { if (!valid) throw Error(code, message, status); }
    public static void Quantity(decimal quantity, UnitOfMeasure unit)
    {
        Check(Enum.IsDefined(unit) && quantity > 0 && quantity <= 1_000_000 && decimal.Round(quantity, 3) == quantity,
            "invalid_quantity", "Use a positive supported quantity with at most three decimals.");
        Check(unit is not (UnitOfMeasure.Piece or UnitOfMeasure.Pack or UnitOfMeasure.Box or UnitOfMeasure.Dozen) || quantity == decimal.Truncate(quantity),
            "invalid_unit", "Piece and Pack quantities must be whole counts.");
    }
    public static void Slabs(IReadOnlyList<CommercialSlab> slabs, UnitOfMeasure unit)
    {
        Check(slabs != null && slabs.All(x => x != null), "invalid_slabs", "Supply authorized slabs.");
        if (slabs == null) throw Error("invalid_slabs", "Supply authorized slabs.", 400);
        Check(slabs.Count is > 0 and <= 30, "invalid_slabs", "Supply 1 to 30 authorized slabs.");
        decimal? previousEnd = 0;
        foreach (var slab in slabs.OrderBy(s => s.MinimumInclusive))
        {
            Quantity(slab.MinimumInclusive, unit);
            Check(slab.UnitPriceMinor > 0 && slab.UnitPriceMinor <= MaximumMinor, "invalid_amount", "Invalid unit price.");
            if (slab.MaximumExclusive is { } maximum)
            { Quantity(maximum, unit); Check(maximum > slab.MinimumInclusive, "invalid_slabs", "Maximum must exceed minimum."); }
            Check(previousEnd != null && slab.MinimumInclusive >= previousEnd, "pricing_overlap", "Slabs must not overlap.", 409);
            previousEnd = slab.MaximumExclusive;
        }
    }
    public static long? Price(IReadOnlyList<CommercialSlab> slabs, decimal quantity) =>
        slabs.SingleOrDefault(s => quantity >= s.MinimumInclusive && (s.MaximumExclusive == null || quantity < s.MaximumExclusive))?.UnitPriceMinor;
    public static long Total(long unitPriceMinor, decimal quantity)
    {
        var value = checked(decimal.Round(unitPriceMinor * quantity, 0, MidpointRounding.AwayFromZero));
        Check(value >= 100 && value <= MaximumMinor, "invalid_amount", "Amount must fit checkout limits and be at least INR 1.");
        return checked((long)value);
    }
    public static void Point(decimal latitude, decimal longitude) => Check(latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180 &&
        decimal.Round(latitude, 7) == latitude && decimal.Round(longitude, 7) == longitude, "invalid_coordinates", "Supply actual coordinate pairs with at most seven decimals.");
    public static double Distance(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
    {
        Point(lat1, lon1); Point(lat2, lon2);
        static double Rad(decimal x) => (double)x * Math.PI / 180;
        var deltaLat = Rad(lat2 - lat1); var deltaLon = Rad(lon2 - lon1);
        var a = Math.Pow(Math.Sin(deltaLat / 2), 2) + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(deltaLon / 2), 2);
        return 6_371_000 * 2 * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }
    public static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static string Canonical(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Object => "{" + string.Join(",", value.EnumerateObject().OrderBy(x => x.Name, StringComparer.Ordinal)
            .Select(x => JsonSerializer.Serialize(x.Name) + ":" + Canonical(x.Value))) + "}",
        JsonValueKind.Array => "[" + string.Join(",", value.EnumerateArray().Select(Canonical)) + "]",
        JsonValueKind.Number when value.TryGetDecimal(out var number) => number.ToString("G29", System.Globalization.CultureInfo.InvariantCulture),
        _ => value.GetRawText()
    };
}
