using GroupBuy.Domain;

namespace GroupBuy.Application;

public sealed class CustomerBrowseRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Query { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? SellerId { get; set; }
    public Guid? VariantId { get; set; }
    public string? City { get; set; }
    public string? Locality { get; set; }
    public string? PostalCode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public double? RadiusKm { get; set; }
    public string Sort { get; set; } = "recent";
    public string Mode { get; set; } = "all";
    public bool InStockOnly { get; set; } = true;
}
public record CustomerLocationSelection(string? City = null, string? Locality = null, string? PostalCode = null,
    decimal? Latitude = null, decimal? Longitude = null, double? RadiusKm = null);
public record CustomerPreferenceRequest(string IdempotencyKey, long ExpectedVersion, string PreferredLanguage, CustomerLocationSelection? Location);
public record CustomerPreferenceView(long Version, string PreferredLanguage, CustomerLocationSelection? Location);
public record CustomerPickupLocation(PickupResponse Address, decimal? Latitude, decimal? Longitude, double? DistanceKm);
public record CustomerGroupView
{
    public Guid Id { get; init; }
    public Guid OfferId { get; init; }
    public Guid ProductId { get; init; }
    public Guid VariantId { get; init; }
    public Guid SellerId { get; init; }
    public Guid LocationId { get; init; }
    public string Status { get; init; } = "";
    public long UnitPriceMinor { get; init; }
    public decimal MinimumGroupQuantity { get; init; }
    public decimal CommittedQuantity { get; init; }
    public decimal RemainingQuantity { get; init; }
    public int ParticipantCount { get; init; }
    public DateTimeOffset StartsAtUtc { get; init; }
    public DateTimeOffset EndsAtUtc { get; init; }
    public bool CanJoin { get; init; }
    public string? UnavailableReason { get; init; }
    public bool Recommended { get; init; }
    public string Path { get; init; } = "";
}
public record CustomerProductView(Guid ProductId, Guid VariantId, Guid CategoryId, string Name, string Description,
    string VariantName, UnitOfMeasure Unit, decimal UnitQuantity, Guid SellerId, string SellerName,
    string Grade, string Quality, string Storage, decimal MinimumQuantity, decimal QuantityIncrement, long PolicyVersion,
    long? InstantUnitPriceMinor, long? GroupUnitPriceMinor, decimal AvailableQuantity, bool CanInstantBuy,
    bool CanGroupBuy, long? SavingsPerUnitMinor, IReadOnlyList<ImageReference> Images,
    IReadOnlyList<CustomerPickupLocation> PickupLocations, IReadOnlyList<CustomerGroupView> Groups, DateTimeOffset ListedAtUtc)
{
    public string? Brand { get; init; }
}
public record CustomerProductDetail(CustomerProductView Product, IReadOnlyList<CustomerGroupView> Offers,
    string CancellationPolicy, string TaxTreatment, string ProductPath, string ShopPath);
public record CustomerShopView(SellerShopView Shop, string? ImageUrl, string BusinessType, string Verification,
    IReadOnlyList<CustomerPickupLocation> PickupLocations, PageResponse<CustomerProductView> Products);
public record CustomerHomeView(object Capabilities, IReadOnlyList<CategoryResponse> Categories,
    PageResponse<SellerShopView> Shops, PageResponse<CustomerProductView> Products,
    PageResponse<CustomerProductView> AlmostComplete, DateTimeOffset ServerTimeUtc);
public record CustomerCreateGroupRequest(string IdempotencyKey, Guid OfferId);
public record CustomerInstantPreviewRequest(Guid VariantId, Guid LocationId, decimal Quantity);
public record CustomerInstantPreview(Guid VariantId, Guid SellerId, Guid LocationId, decimal Quantity,
    long UnitPriceMinor, long SubtotalMinor, long PlatformFeeMinor, long PickupFeeMinor, long TotalMinor,
    long PolicyVersion, DateTimeOffset? ActivationEndsAtUtc, string Currency, string TaxTreatment, string CancellationPolicy);
public record CustomerSupportRequest(string IdempotencyKey, string Category, string Subject, string Message,
    SellerMvpOrderSource? OrderSource = null, Guid? OrderId = null);
public record CustomerOrderView(SellerMvpOrderView Order, Guid SellerId, string SellerName, PickupResponse Pickup,
    string? GroupStatus, bool ReceiptAvailable, string DetailPath);
public record CustomerOrderDetail(CustomerOrderView Order, MyOrderDetail? GroupOrder, InstantOrderResponse? InstantOrder,
    IReadOnlyList<string> AllowedActions)
{
    public FulfillmentResponse? Fulfillment { get; init; }
}
public record CustomerNotificationView(NotificationResponse Notification, string? Path);
public record CustomerPasswordResetRequest(string NewPassword);
public record CustomerGroupCheckout(CheckoutQuoteResponse Quote, CustomerGroupView Group, PickupResponse Pickup,
    long PlatformFeeMinor, long PickupFeeMinor, string TaxTreatment, string CancellationPolicy);
