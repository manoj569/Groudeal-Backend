using GroupBuy.Domain;

namespace GroupBuy.Application;

public record StorefrontLocation(Guid Id, string AddressLine1, string? AddressLine2, string Area, string City, string State, string PostalCode, bool PickupEnabled);
public record StorefrontProduct(Guid Id, string Name, string Description, IReadOnlyList<VariantResponse> Variants, string? ImageUrl = null);
public record SellerStorefront(Guid SellerId, string BusinessName, string Description, IReadOnlyList<StorefrontLocation> Locations, PageResponse<StorefrontProduct> Products,
    VerificationStatus VerificationStatus = VerificationStatus.Approved, string? LogoUrl = null, string? BannerUrl = null,
    PageResponse<InstantProduct>? InstantProducts = null, PageResponse<DealCard>? Deals = null, IReadOnlyList<DiscoveryCategory>? Categories = null);
public record SellerCommerceOverview(Guid SellerId, VerificationStatus VerificationStatus, ResourceStatus Status, string Marketplace, bool WholesaleTransactionsEnabled, string? StorefrontPath, decimal RetailInstantCommissionPercent, decimal RetailGroupCommissionPercent, decimal WholesaleInstantCommissionPercent, decimal WholesaleGroupCommissionPercent);
public interface ISellerCommerce
{
    Task<SellerStorefront> Storefront(Guid sellerId, PageRequest page, CancellationToken ct, DiscoveryFilter? filter = null);
    Task<SellerCommerceOverview> Overview(Actor actor, CancellationToken ct);
}
