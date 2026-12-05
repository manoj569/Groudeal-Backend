using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private static string? CustomerPublicBrand(string attributes)
        => CustomerPublicAttribute(attributes, "brand");
    private static string? CustomerPublicAttribute(string attributes, string key)
    {
        // Project only the known public field; never serialize arbitrary metadata.
        if (key is not ("brand" or "origin")) return null;
        try
        {
            using var json = JsonDocument.Parse(attributes);
            return json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty(key, out var brand) &&
                brand.ValueKind == JsonValueKind.String && brand.GetString() is { Length: > 0 and <= 100 } value ? value : null;
        }
        catch (JsonException) { return null; }
    }
    private sealed class CustomerPickupRow
    {
        public SellerLocation Location { get; init; } = null!;
        public double? DistanceKm { get; init; }
    }
    private IQueryable<CustomerPickupRow> CustomerPickupRows(CustomerBrowseRequest request)
    {
        Page(new(request.Page, request.PageSize));
        CustomerLocation(new(request.City, request.Locality, request.PostalCode, request.Latitude, request.Longitude, request.RadiusKm));
        CC(request.Query == null || request.Query.Length <= 100, "invalid_query", "Search is limited to 100 characters.");
        CC(request.Sort is "recent" or "price_asc" or "price_desc" or "near_complete" or "distance", "invalid_sort", "Choose a supported sort.");
        CC(request.Mode is "all" or "instant" or "group", "invalid_mode", "Choose all, instant or group.");
        CC(request.Sort != "distance" || request.Latitude != null, "coordinates_required", "Distance sorting requires optional coordinates.");
        var locations = db.Locations.AsNoTracking().Where(l => l.IsActive && l.IsPickupEnabled);
        if (!string.IsNullOrWhiteSpace(request.City)) { var value = request.City.Trim().ToLowerInvariant(); locations = locations.Where(l => l.City.ToLower() == value); }
        if (!string.IsNullOrWhiteSpace(request.Locality)) { var value = request.Locality.Trim().ToLowerInvariant(); locations = locations.Where(l => l.Area.ToLower() == value); }
        if (request.PostalCode != null) locations = locations.Where(l => l.PostalCode == request.PostalCode);
        if (request.Latitude == null) return locations.Select(l => new CustomerPickupRow { Location = l, DistanceKm = null });
        var latitude = (double)request.Latitude.Value; var longitude = (double)request.Longitude!.Value;
        // Haversine executes in PostgreSQL before filtering/pagination; no invented coordinates or area list.
        var geographic = locations.Where(l => l.Latitude != null && l.Longitude != null).Select(l => new CustomerPickupRow
        {
            Location = l,
            DistanceKm = 6371 * 2 * Math.Asin(Math.Sqrt(Math.Min(1,
                Math.Pow(Math.Sin(((double)l.Latitude!.Value - latitude) * Math.PI / 360), 2) +
                Math.Cos(latitude * Math.PI / 180) * Math.Cos((double)l.Latitude.Value * Math.PI / 180) *
                Math.Pow(Math.Sin(((double)l.Longitude!.Value - longitude) * Math.PI / 360), 2))))
        });
        return request.RadiusKm == null ? geographic : geographic.Where(l => l.DistanceKm <= request.RadiusKm);
    }
    private IQueryable<GroupBuyCampaign> CustomerOffers()
    {
        var now = clock.GetUtcNow();
        return db.Campaigns.AsNoTracking().Where(c => c.SellerMvpFixedPrice && c.SellerMvpOfferId == null && c.StartsAtUtc <= now && c.ExpiresAtUtc > now &&
            (c.Status == CampaignStatus.Open || c.Status == CampaignStatus.Successful || c.Status == CampaignStatus.FulfillmentInProgress || c.Status == CampaignStatus.Completed) &&
            db.Locations.Any(l => l.Id == c.SellerLocationId && l.IsActive && l.IsPickupEnabled));
    }
    private IQueryable<CustomerGroupView> CustomerGroupRows(bool eligibleOnly, decimal? quantity = null)
    {
        var now = clock.GetUtcNow(); var offers = CustomerOffers(); var sellers = SellerMvpVisibility.AcquirableSellers(db); var products = SellerMvpVisibility.AcquirableProducts(db);
        var groupsEnabled = !db.SellerFeatures.Any(f => (f.Key == "Groups" || f.Key == "Pickup") && !f.Enabled);
        var payments = config.GetValue<bool>("Pilot:Enabled") && GroupPaymentsAvailable;
        var query = from c in db.Campaigns.AsNoTracking()
            join v in db.Variants on c.ProductVariantId equals v.Id
            join policy in db.SellerVariantPolicies on v.Id equals policy.VariantId
            join stock in InventoryAvailability.Rows(db, now) on v.Id equals stock.VariantId
            let active = groupsEnabled && c.Status == CampaignStatus.Open && c.StartsAtUtc <= now && c.ExpiresAtUtc > now &&
                offers.Any(o => o.Id == (c.SellerMvpOfferId ?? c.Id)) && sellers.Any(s => s.Id == c.SellerId) && products.Any(p => p.Id == v.ProductId) &&
                v.IsActive && policy.Publication == SellerProductPublication.Published && policy.PickupEnabled && (policy.ExpiresAtUtc == null || policy.ExpiresAtUtc > now) &&
                policy.MinimumQuantity <= db.SellerSettings.Select(s => s.MaximumPurchaseQuantity).Single() && stock.Quantity >= policy.MinimumQuantity && db.Locations.Any(l => l.Id == c.SellerLocationId && l.IsActive && l.IsPickupEnabled)
            where c.SellerMvpFixedPrice && (!eligibleOnly || active)
            select new CustomerGroupView { Id = c.Id, OfferId = c.SellerMvpOfferId ?? c.Id, ProductId = v.ProductId, VariantId = v.Id, SellerId = c.SellerId, LocationId = c.SellerLocationId,
                Status = c.Status == CampaignStatus.Open && c.ExpiresAtUtc <= now ? "ExpiredAwaitingFinalization" : c.Status.ToString(),
                UnitPriceMinor = (long)(c.GroupUnitPrice * 100), MinimumGroupQuantity = c.TargetQuantity, CommittedQuantity = c.ReservedQuantity, RemainingQuantity = Math.Max(0, c.TargetQuantity - c.ReservedQuantity),
                ParticipantCount = db.PaymentOrders.Count(o => o.CampaignId == c.Id && o.CapturedAtUtc != null && o.State == PaymentState.Captured &&
                    db.Reservations.Any(r => r.Id == o.ReservationId && (r.Status == ReservationStatus.Active || r.Status == ReservationStatus.Completed))),
                StartsAtUtc = c.StartsAtUtc, EndsAtUtc = c.ExpiresAtUtc, CanJoin = active && payments && (quantity == null || quantity <= stock.Quantity),
                UnavailableReason = !active ? "group_unavailable" : !payments ? "payments_unavailable" : quantity > stock.Quantity ? "insufficient_stock" : null,
                Recommended = quantity != null && c.TargetQuantity - c.ReservedQuantity > 0 && quantity >= c.TargetQuantity - c.ReservedQuantity && quantity <= stock.Quantity,
                Path = "/store/" + c.SellerId + "?groupId=" + c.Id };
        return query;
    }
    public async Task<PageResponse<CustomerGroupView>> CustomerGroups(Guid variantId, decimal? quantity, PageRequest page, CancellationToken ct)
    {
        RequireCustomerMvp(); Page(page);
        CC(quantity == null || quantity > 0 && quantity <= 1000000 && decimal.Round(quantity.Value, 3) == quantity, "invalid_quantity", "Use a positive supported quantity.");
        if (quantity is {} requested) await MvpQuantity(variantId, requested, ct);
        var query = CustomerGroupRows(true, quantity).Where(g => g.VariantId == variantId);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(g => g.Recommended).ThenBy(g => g.RemainingQuantity).ThenBy(g => g.EndsAtUtc).ThenBy(g => g.Id)
            .Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct);
        return new(rows, page.Page, page.PageSize, total);
    }
    public async Task<CustomerGroupView> CustomerGroup(Guid id, decimal? quantity, CancellationToken ct)
    {
        RequireCustomerMvp();
        var group = await CustomerGroupRows(false, quantity).SingleOrDefaultAsync(g => g.Id == id, ct) ?? throw Missing();
        if (quantity is {} requested) await MvpQuantity(group.VariantId, requested, ct);
        return group;
    }
    private sealed class CustomerSkuRow
    {
        public Product Product { get; init; } = null!;
        public ProductVariant Variant { get; init; } = null!;
        public Seller Seller { get; init; } = null!;
        public SellerVariantPolicy Policy { get; init; } = null!;
        public decimal Available { get; init; }
        public decimal? GroupPrice { get; init; }
        public decimal? Remaining { get; init; }
        public double? DistanceKm { get; init; }
    }
    public async Task<PageResponse<CustomerProductView>> CustomerProducts(CustomerBrowseRequest request, CancellationToken ct)
    {
        RequireCustomerMvp(); var locations = CustomerPickupRows(request); var now = clock.GetUtcNow();
        var offers = CustomerOffers(); var groups = CustomerGroupRows(true);
        var products = SellerMvpVisibility.AcquirableProducts(db);
        var query = from p in products
            join v in db.Variants.AsNoTracking() on p.Id equals v.ProductId
            join s in db.Sellers.AsNoTracking() on p.SellerId equals s.Id
            join policy in db.SellerVariantPolicies.AsNoTracking() on v.Id equals policy.VariantId
            join stock in InventoryAvailability.Rows(db, now) on v.Id equals stock.VariantId
            where v.IsActive && v.SellerId == s.Id && policy.Publication == SellerProductPublication.Published &&
                (policy.ExpiresAtUtc == null || policy.ExpiresAtUtc > now) && locations.Any(l => l.Location.SellerId == s.Id) &&
                (request.SellerId == null || s.Id == request.SellerId) &&
                (request.VariantId == null || v.Id == request.VariantId) &&
                (request.CategoryId == null || p.CategoryId == request.CategoryId || db.Categories.Any(cat => cat.Id == p.CategoryId && cat.ParentCategoryId == request.CategoryId)) &&
                (!request.InStockOnly || stock.Quantity >= policy.MinimumQuantity)
            select new CustomerSkuRow { Product = p, Variant = v, Seller = s, Policy = policy, Available = Math.Max(0, stock.Quantity),
                GroupPrice = offers.Where(c => c.ProductVariantId == v.Id).Min(c => (decimal?)c.GroupUnitPrice),
                Remaining = groups.Where(g => g.VariantId == v.Id).Min(g => (decimal?)g.RemainingQuantity),
                DistanceKm = locations.Where(l => l.Location.SellerId == s.Id).Min(l => l.DistanceKm) };
        if (!string.IsNullOrWhiteSpace(request.Query)) { var match = request.Query.Trim().ToLowerInvariant(); query = query.Where(r => r.Product.Name.ToLower().Contains(match) || r.Variant.VariantName.ToLower().Contains(match) || r.Seller.BusinessName.ToLower().Contains(match)); }
        if (request.Mode == "instant") query = query.Where(r => r.Variant.InstantUnitPrice > 0);
        if (request.Mode == "group") query = query.Where(r => r.GroupPrice != null);
        if (request.Sort == "near_complete") query = query.Where(r => r.Remaining > 0);
        var total = await query.CountAsync(ct);
        var ordered = request.Sort switch
        {
            "price_asc" => query.OrderBy(r => request.Mode == "group" ? r.GroupPrice : r.Variant.InstantUnitPrice).ThenBy(r => r.Variant.Id),
            "price_desc" => query.OrderByDescending(r => request.Mode == "group" ? r.GroupPrice : r.Variant.InstantUnitPrice).ThenBy(r => r.Variant.Id),
            "near_complete" => query.OrderBy(r => r.Remaining == null).ThenBy(r => r.Remaining).ThenBy(r => r.Variant.Id),
            "distance" => query.OrderBy(r => r.DistanceKm).ThenBy(r => r.Variant.Id),
            _ => query.OrderByDescending(r => r.Product.CreatedAt).ThenBy(r => r.Variant.Id)
        };
        var rows = await ordered.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToArrayAsync(ct);
        if (rows.Length == 0) return new([], request.Page, request.PageSize, total);
        var productIds = rows.Select(r => r.Product.Id).ToArray(); var sellerIds = rows.Select(r => r.Seller.Id).ToArray(); var variants = rows.Select(r => r.Variant.Id).ToArray();
        var images = config.GetValue<bool>("Media:Enabled") ? await db.CatalogImages.AsNoTracking().Where(m => m.IsActive && m.ProductId != null && productIds.Contains(m.ProductId.Value)).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToArrayAsync(ct) : [];
        var pickups = await locations.Where(l => sellerIds.Contains(l.Location.SellerId)).OrderBy(l => l.DistanceKm).ThenBy(l => l.Location.Id).ToArrayAsync(ct);
        // Bounded previews only; the complete group endpoint is independently paginated.
        var previews = await groups.Where(g => variants.Contains(g.VariantId)).OrderBy(g => g.RemainingQuantity).ThenBy(g => g.EndsAtUtc).ThenBy(g => g.Id).Take(1000).ToArrayAsync(ct);
        var instantEnabled = await SellerMvpFeature("Instant", ct) && await SellerMvpFeature("Pickup", ct) && config.GetValue<bool>("Commerce:InstantCheckoutEnabled") && config.GetValue<bool>("PhonePe:Enabled") && config.GetValue<bool>("PhonePe:CheckoutEnabled");
        var groupEnabled = await SellerMvpFeature("Groups", ct) && await SellerMvpFeature("Pickup", ct) && config.GetValue<bool>("Pilot:Enabled") && GroupPaymentsAvailable;
        var maximumPurchaseQuantity = await db.SellerSettings.Select(s => s.MaximumPurchaseQuantity).SingleAsync(ct);
        var cards = rows.Select(r => new CustomerProductView(r.Product.Id, r.Variant.Id, r.Product.CategoryId, r.Product.Name, r.Product.Description,
            r.Variant.VariantName, r.Variant.UnitOfMeasure, r.Variant.UnitQuantity, r.Seller.Id, r.Seller.BusinessName,
            r.Policy.Grade, r.Policy.Quality, r.Policy.Storage, r.Policy.MinimumQuantity, r.Policy.QuantityIncrement, r.Policy.Version,
            r.Variant.InstantUnitPrice is {} price ? TierPricing.Minor(price) : null, r.GroupPrice is {} group ? TierPricing.Minor(group) : null, r.Available,
            instantEnabled && r.Policy.MinimumQuantity <= maximumPurchaseQuantity && r.Policy.PickupEnabled && r.Product.ProductType == ProductType.Physical && r.Variant.InstantUnitPrice > 0 && r.Available >= r.Policy.MinimumQuantity,
            groupEnabled && r.Policy.MinimumQuantity <= maximumPurchaseQuantity && r.Policy.PickupEnabled && r.GroupPrice != null && r.Available >= r.Policy.MinimumQuantity,
            r.Variant.InstantUnitPrice is {} regular && r.GroupPrice is {} discounted && regular > discounted ? TierPricing.Minor(regular - discounted) : null,
            images.Where(m => m.ProductId == r.Product.Id).Select(CatalogImageService.Reference).ToArray(),
            pickups.Where(l => l.Location.SellerId == r.Seller.Id).Select(l => new CustomerPickupLocation(Pickup(l.Location), l.Location.Latitude, l.Location.Longitude, l.DistanceKm)).ToArray(),
            previews.Where(g => g.VariantId == r.Variant.Id).Take(3).ToArray(), r.Product.CreatedAt) { Brand = CustomerPublicBrand(r.Variant.AttributesJson) }).ToArray();
        return new(cards, request.Page, request.PageSize, total);
    }
    public async Task<CustomerProductDetail> CustomerProduct(Guid variantId, CancellationToken ct)
    {
        RequireCustomerMvp();
        var product = await db.Variants.Where(v => v.Id == variantId).Select(v => new { v.ProductId, v.SellerId }).SingleOrDefaultAsync(ct) ?? throw Missing();
        // Resolve exactly this variant, not an arbitrary page in the seller's catalogue.
        var page = await CustomerProducts(new() { SellerId = product.SellerId, VariantId = variantId, InStockOnly = false }, ct);
        var view = page.Items.SingleOrDefault(p => p.VariantId == variantId) ?? throw Missing();
        var offers = await CustomerOffers().Where(c => c.ProductVariantId == variantId).OrderBy(c => c.ExpiresAtUtc).ThenBy(c => c.Id).Take(20).Select(c => c.Id).ToArrayAsync(ct);
        var details = await CustomerGroupRows(false).Where(g => offers.Contains(g.Id)).OrderBy(g => g.EndsAtUtc).ThenBy(g => g.Id).ToArrayAsync(ct);
        return new(view, details, CustomerCancellation, CustomerTax, "/store/" + product.SellerId + "?variantId=" + variantId, "/store/" + product.SellerId);
    }
    public async Task<PageResponse<SellerShopView>> CustomerShops(CustomerBrowseRequest request, CancellationToken ct)
    {
        RequireCustomerMvp(); var locations = CustomerPickupRows(request); var query = SellerMvpVisibility.AcquirableSellers(db).AsNoTracking()
            .Where(s => locations.Any(l => l.Location.SellerId == s.Id));
        if (request.SellerId != null) query = query.Where(s => s.Id == request.SellerId);
        if (request.Query is {Length: >0}) { var value = request.Query.Trim().ToLowerInvariant(); query = query.Where(s => s.BusinessName.ToLower().Contains(value)); }
        if (request.CategoryId != null) query = query.Where(s => SellerMvpVisibility.AcquirableProducts(db).Any(p => p.SellerId == s.Id && p.CategoryId == request.CategoryId));
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(s => locations.Where(l => l.Location.SellerId == s.Id).Min(l => l.DistanceKm)).ThenBy(s => s.Id)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToArrayAsync(ct);
        var ids = rows.Select(s => s.Id).ToArray(); var shops = await db.SellerShops.AsNoTracking().Where(s => ids.Contains(s.SellerId)).ToDictionaryAsync(s => s.SellerId, ct);
        var now = clock.GetUtcNow();
        var ends = await db.SellerActivations.AsNoTracking().Where(a => ids.Contains(a.SellerId) && a.State == SellerActivationState.Active && a.StartsAtUtc <= now && a.EndsAtUtc > now)
            .GroupBy(a => a.SellerId).Select(g => new { Id = g.Key, End = g.Max(a => a.EndsAtUtc) }).ToDictionaryAsync(a => a.Id, a => a.End, ct);
        var addresses = await locations.Where(l => ids.Contains(l.Location.SellerId)).ToArrayAsync(ct);
        var result = rows.Select(row => { var shop = shops[row.Id]; return new SellerShopView(row.Id, shop.Version, row.BusinessName, row.Description, shop.BusinessType,
            shop.Mobility, shop.PreferredLanguage, shop.Publication, row.VerificationStatus, row.Status, true, shop.OpenFromUtc, shop.OpenUntilUtc, ends.GetValueOrDefault(row.Id),
            true, "/store/" + row.Id, MvpPublicUrl(row.Id), now) { PickupLocations = addresses.Where(l => l.Location.SellerId == row.Id).Select(l => Pickup(l.Location)).ToArray() }; }).ToArray();
        return new(result, request.Page, request.PageSize, total);
    }
    public async Task<CustomerShopView> CustomerShop(Guid id, CustomerBrowseRequest request, CancellationToken ct)
    {
        RequireCustomerMvp(); request.SellerId = id;
        var seller = await db.Sellers.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id && s.Status == ResourceStatus.Active && s.VerificationStatus == VerificationStatus.Approved && db.UsersProfile.Any(u => u.Id == s.OwnerUserId && u.Status == AccountStatus.Active), ct) ?? throw Missing();
        var shop = await db.SellerShops.AsNoTracking().SingleOrDefaultAsync(s => s.SellerId == id && s.Publication == ShopPublication.Approved, ct) ?? throw Missing();
        var locations = await CustomerPickupRows(request).Where(l => l.Location.SellerId == id).OrderBy(l => l.Location.Id).ToArrayAsync(ct);
        var photo = config.GetValue<bool>("Media:Enabled") ? await db.CatalogImages.AsNoTracking().Where(m => m.IsActive && m.SellerId == id && (m.Kind == "logo" || m.Kind == "banner"))
            .OrderBy(m => m.Kind).ThenBy(m => m.Id).Select(m => (Guid?)m.Id).FirstOrDefaultAsync(ct) : null;
        return new(await MvpShopDto(seller, shop, ct), photo is {} image ? "/api/v1/media/" + image : null, shop.BusinessType, seller.VerificationStatus.ToString(),
            locations.Select(l => new CustomerPickupLocation(Pickup(l.Location), l.Location.Latitude, l.Location.Longitude, l.DistanceKm)).ToArray(), await CustomerProducts(request, ct));
    }
    public async Task<CustomerHomeView> CustomerHome(CustomerBrowseRequest request, CancellationToken ct)
    {
        RequireCustomerMvp();
        var categories = await CategoryImages(await db.Categories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .Take(100).Select(c => new CategoryResponse(c.Id, c.ParentCategoryId, c.Name, c.Slug, c.Description, c.SortOrder, c.IsActive)).ToArrayAsync(ct), ct);
        var shops = await CustomerShops(request, ct); var products = await CustomerProducts(request, ct);
        var almost = await CustomerProducts(new() { PageSize = Math.Min(request.PageSize, 10), City = request.City, Locality = request.Locality, PostalCode = request.PostalCode,
            Latitude = request.Latitude, Longitude = request.Longitude, RadiusKm = request.RadiusKm, Sort = "near_complete", Mode = "group", CategoryId = request.CategoryId }, ct);
        return new(await CustomerMvpCapabilities(ct), categories, shops, products, almost, clock.GetUtcNow());
    }
}
