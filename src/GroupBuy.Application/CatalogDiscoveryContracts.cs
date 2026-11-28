using GroupBuy.Domain;

namespace GroupBuy.Application;

public record ImageReference(Guid Id, string Url, string ContentType, int Width, int Height, int ByteLength, int SortOrder, string AltText);
public record InstantProduct(Guid ProductId, Guid VariantId, Guid CategoryId, string Name, string Description,
    string VariantName, UnitOfMeasure Unit, decimal UnitQuantity, Guid SellerId, string SellerName, Guid SellerLocationId,
    decimal UnitPrice, string Currency, decimal AvailableQuantity, bool InStock, bool PickupAvailable,
    bool LocationEligible, bool InstantPurchaseEligible, bool CheckoutEnabled, string? ImageUrl = null);
public record LocalSeller(Guid Id, string BusinessName, string Description, VerificationStatus VerificationStatus,
    SellerTradeType TradeType, string StorefrontPath, IReadOnlyList<PickupResponse> PickupLocations,
    IReadOnlyList<Guid> CategoryIds, string? LogoUrl = null, string? BannerUrl = null, SellerType SellerType = default);

public interface IImageStore
{
    bool Available { get; }
    Task Write(string key, byte[] bytes, CancellationToken ct);
    Task<byte[]?> Read(string key, CancellationToken ct);
    Task Delete(string key, CancellationToken ct);
}
