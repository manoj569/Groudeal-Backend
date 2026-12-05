using System.Text.Json;
using System.Text.RegularExpressions;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private bool CustomerMvpMode => config.GetValue<bool>("CustomerMvp:Enabled");
    public void RequireCustomerMvp() => CC(CustomerMvpMode && db.SellerMvpMode, "customer_mvp_disabled", "Customer MVP requires the enabled Seller MVP architecture.", 503);
    private const string CustomerCancellation = "Unpaid holds can be cancelled. Group cancellation/refund eligibility is determined by the existing order state. Failed qualifying groups use the original payment-source refund process. Fulfilled purchases are not refunded on seller activation expiry.";
    private const string CustomerTax = "Listed product prices are charged as declared by the seller. No separate tax or gateway fee is invented; applicable tax/invoice and gateway-charge policies require operator confirmation.";
    public async Task<object> CustomerMvpCapabilities(CancellationToken ct)
    {
        if (!CustomerMvpMode || !db.SellerMvpMode) return new { Enabled = false, NewDeliveryAvailable = false, HistoricalOperationsPreserved = true };
        return new { Enabled = true, SellerCapabilities = await SellerMvpCapabilities(ct), AnonymousBrowsing = true,
            LocationRequiresGps = false, CrossLocalityPickup = true, CustomerGroupCreation = await SellerMvpFeature("Groups", ct),
            GroupCheckoutAvailable = config.GetValue<bool>("Pilot:Enabled") && GroupPaymentsAvailable,
            InstantCheckoutAvailable = config.GetValue<bool>("Commerce:InstantCheckoutEnabled") && config.GetValue<bool>("PhonePe:Enabled") && config.GetValue<bool>("PhonePe:CheckoutEnabled"),
            CustomerPlatformFeeMinor = 0, PickupFeeMinor = 0, CommissionPercent = 0, NewDeliveryAvailable = false,
            DemandCreationEnabled = false, CommercialBiddingEnabled = false, AdvancedTierInitiationEnabled = false,
            HistoricalDeliveryPreserved = true, ServerTimeUtc = clock.GetUtcNow() };
    }
    private static void CustomerLocation(CustomerLocationSelection? x)
    {
        if (x == null) return;
        CC((x.City?.Length ?? 0) <= 100 && (x.Locality?.Length ?? 0) <= 100, "invalid_location", "Location labels must be at most 100 characters.");
        CC(x.PostalCode == null || Regex.IsMatch(x.PostalCode, "^[1-9][0-9]{5}$", RegexOptions.CultureInvariant), "invalid_postal_code", "Use a six-digit PIN code.");
        CC(x.Latitude.HasValue == x.Longitude.HasValue, "invalid_coordinates", "Supply both coordinates or neither.");
        if (x.Latitude is {} latitude) CommercialRules.Point(latitude, x.Longitude!.Value);
        CC(x.RadiusKm == null || x.Latitude != null && double.IsFinite(x.RadiusKm.Value) && x.RadiusKm is >= 0.1 and <= 200,
            "invalid_radius", "A radius between 0.1 and 200 km requires actual coordinate pairs.");
    }
    public async Task<CustomerPreferenceView> CustomerPreferences(Actor actor, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct);
        var row = await db.CustomerPreferences.AsNoTracking().SingleOrDefaultAsync(x => x.CustomerId == actor.UserId, ct);
        return row == null ? new(0, "en", null) : new(row.Version, row.PreferredLanguage, row.LocationCiphertext == null ? null :
            JsonSerializer.Deserialize<CustomerLocationSelection>(protection.CreateProtector("Groudeal.CustomerLocation.v1", actor.UserId.ToString("N")).Unprotect(row.LocationCiphertext)));
    }
    public async Task<CustomerPreferenceView> SaveCustomerPreferences(Actor actor, CustomerPreferenceRequest request, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct); CustomerLocation(request.Location);
        CC(request.PreferredLanguage != null && Regex.IsMatch(request.PreferredLanguage, "^[a-z]{2,3}(-[A-Za-z]{2,8})?$", RegexOptions.CultureInvariant), "invalid_language", "Use a short language tag.");
        await CommercialCommand(actor, "customer_mvp_preferences", request.IdempotencyKey, request, async () =>
        {
            var row = await db.CustomerPreferences.SingleOrDefaultAsync(x => x.CustomerId == actor.UserId, ct);
            CC((row?.Version ?? 0) == request.ExpectedVersion, "stale_version", "Refresh your preferences before updating.", 409);
            if (row == null) { row = new() { CustomerId = actor.UserId, CreatedAt = clock.GetUtcNow() }; db.CustomerPreferences.Add(row); }
            else row.Version++;
            row.PreferredLanguage = request.PreferredLanguage!;
            row.LocationCiphertext = request.Location == null ? null : protection.CreateProtector("Groudeal.CustomerLocation.v1", actor.UserId.ToString("N")).Protect(JsonSerializer.Serialize(request.Location));
            row.UpdatedAt = clock.GetUtcNow(); Audit(actor, "CustomerPreferencesUpdated", row); return row.Id;
        }, ct);
        return await CustomerPreferences(actor, ct);
    }
    public async Task<CustomerGroupView> CreateCustomerGroup(Actor actor, CustomerCreateGroupRequest request, CancellationToken ct)
    {
        RequireCustomerMvp(); await CommercialCustomer(actor, ct);
        CC(config.GetValue<bool>("Pilot:Enabled") && GroupPaymentsAvailable, "payments_unavailable", "Online checkout is currently unavailable.", 503);
        var result = await CommercialCommand(actor, "customer_mvp_group_create", request.IdempotencyKey, request, async () =>
        {
            var snapshot = await db.Campaigns.AsNoTracking().SingleOrDefaultAsync(c => c.Id == request.OfferId && c.SellerMvpFixedPrice && c.SellerMvpOfferId == null, ct) ?? throw Missing();
            var seller = await LockSeller(snapshot.SellerId, ct); await MvpNewSales(seller, "Groups", ct); await MvpRequireFeature("Pickup", ct);
            var offer = await LockCampaign(snapshot.Id, ct); var now = clock.GetUtcNow();
            CC(offer.StartsAtUtc <= now && offer.ExpiresAtUtc > now && offer.Status is CampaignStatus.Open or CampaignStatus.Successful or CampaignStatus.FulfillmentInProgress or CampaignStatus.Completed,
                "offer_unavailable", "This seller offer is no longer available. Choose a current offer.", 409);
            await CheckOperationalResources(seller, offer, ct); await MvpQuantity(offer.ProductVariantId, offer.TargetQuantity, ct,false);
            var limits=await db.SellerSettings.AsNoTracking().SingleAsync(ct);
            CC(offer.ExpiresAtUtc<=now.AddMinutes(limits.MaximumGroupMinutes) && offer.SellerMvpFulfillByUtc<=offer.ExpiresAtUtc.AddHours(limits.MaximumFulfillmentHours),"group_policy_changed","Select a seller offer within the current group deadline policy.",409);
            CC(await FreeInventory(offer.ProductVariantId, ct) >= offer.TargetQuantity, "insufficient_stock", "Available stock cannot currently meet this group's threshold.", 409);
            CC(!await db.Campaigns.AnyAsync(c => c.CustomerCreatedByUserId == actor.UserId && c.SellerMvpOfferId == offer.Id && c.Status == CampaignStatus.Open && c.ExpiresAtUtc > now, ct),
                "group_already_open", "Use your existing incomplete group for this offer.", 409);
            var copy = new GroupBuyCampaign { SellerId = offer.SellerId, ProductVariantId = offer.ProductVariantId, SellerLocationId = offer.SellerLocationId,
                SellerMvpOfferId = offer.Id, CustomerCreatedByUserId = actor.UserId, SellerMvpFixedPrice = true, UsesTierPricing = true,
                SellerMvpFulfillByUtc = offer.SellerMvpFulfillByUtc, Title = offer.Title, Description = offer.Description,
                ReferenceUnitPrice = offer.ReferenceUnitPrice, GroupUnitPrice = offer.GroupUnitPrice, TargetQuantity = offer.TargetQuantity,
                MinimumReservationQuantity = offer.MinimumReservationQuantity, MaximumReservationQuantity = offer.MaximumReservationQuantity,
                StartsAtUtc = now, ExpiresAtUtc = offer.ExpiresAtUtc, Status = CampaignStatus.Open, ServiceArea = offer.ServiceArea,
                CreatedAt = now, UpdatedAt = now };
            db.Campaigns.Add(copy); db.PriceTiers.Add(new() { CampaignId = copy.Id, Quantity = copy.TargetQuantity, UnitPrice = copy.GroupUnitPrice });
            Audit(actor, "CustomerGroupOpenedFromSellerOffer", copy); return copy.Id;
        }, ct);
        return await CustomerGroup(result.Id, null, ct);
    }
    public async Task<CustomerInstantPreview> PreviewCustomerInstant(Actor actor, CustomerInstantPreviewRequest request, CancellationToken ct)
    {
        RequireCustomerMvp(); await CommercialCustomer(actor, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var variant = await db.Variants.AsNoTracking().SingleOrDefaultAsync(v => v.Id == request.VariantId, ct) ?? throw Missing();
        var seller = await LockSeller(variant.SellerId, ct); await MvpNewSales(seller, "Instant", ct); await MvpRequireFeature("Pickup", ct);
        await MvpQuantity(variant.Id, request.Quantity, ct);
        CC(await SellerMvpVisibility.AcquirableProducts(db).AnyAsync(p => p.Id == variant.ProductId && p.ProductType == ProductType.Physical, ct)
            && variant.IsActive && variant.InstantUnitPrice > 0 && await db.Locations.AnyAsync(l => l.Id == request.LocationId && l.SellerId == seller.Id && l.IsActive && l.IsPickupEnabled, ct),
            "product_unavailable", "Choose an eligible product and current pickup location.", 409);
        CC(await FreeInventory(variant.Id, ct) >= request.Quantity, "insufficient_stock", "Insufficient available stock.", 409);
        var policy = await db.SellerVariantPolicies.AsNoTracking().SingleAsync(p => p.VariantId == variant.Id, ct);
        var result = new CustomerInstantPreview(variant.Id, seller.Id, request.LocationId, request.Quantity, TierPricing.Minor(variant.InstantUnitPrice!.Value),
            TierPricing.Minor(variant.InstantUnitPrice.Value * request.Quantity), 0, 0, TierPricing.Minor(variant.InstantUnitPrice.Value * request.Quantity),
            policy.Version, await MvpEntitlementEnd(seller.Id, ct), "INR", CustomerTax, CustomerCancellation);
        await transaction.CommitAsync(ct); return result;
    }
    public async Task ResetCustomerPassword(Actor actor, CustomerPasswordResetRequest request, string? method, long? notBefore, int? tokenVersion, CancellationToken ct)
    {
        await CommercialCustomer(actor, ct);
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        CC(method is "otp" or "google" && notBefore != null && notBefore >= now - 300 && notBefore <= now + 30,
            "recent_verification_required", "Sign in again using a verified OTP or Google identity before resetting your password.", 403);
        CC(request.NewPassword is { Length: >= 10 and <= 128 }, "invalid_password", "Use a password meeting the existing account policy.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var account = await SecurityTokens.LockAccount(db, actor.UserId, ct);
        var roles = await users.GetRolesAsync(account);
        CC(roles.Count == 1 && roles[0] == "Customer" && tokenVersion == account.TokenVersion &&
            (account.EmailConfirmed || account.PhoneNumberConfirmed || await db.UserLogins.AnyAsync(l => l.UserId == account.Id && l.LoginProvider == "Google", ct)),
            "recent_verification_required", "Verified customer authentication is required.", 403);
        var token = await users.GeneratePasswordResetTokenAsync(account);
        var result = await users.ResetPasswordAsync(account, token, request.NewPassword);
        CC(result.Succeeded, "invalid_password", "Use a password meeting the existing account policy.");
        account.TokenVersion++; SecurityTokens.Check(await users.UpdateAsync(account));
        SecurityTokens.Audit(db, actor.UserId, "CustomerPasswordReset"); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
    }
    public async Task<object> CustomerShare(Guid sellerId, Guid? variantId, Guid? groupId, CancellationToken ct)
    {
        RequireCustomerMvp(); await MvpRequireFeature("Sharing", ct);
        CC(variantId == null || groupId == null, "invalid_share", "Choose a product or a group.");
        CC(await db.Sellers.AnyAsync(s => s.Id == sellerId && s.Status == ResourceStatus.Active && s.VerificationStatus == VerificationStatus.Approved &&
            db.UsersProfile.Any(u => u.Id == s.OwnerUserId && u.Status == AccountStatus.Active) && db.SellerShops.Any(sh => sh.SellerId == s.Id && sh.Publication == ShopPublication.Approved), ct), "not_found", "Resource not found.", 404);
        var origin = MvpPublicUrl(sellerId); CC(origin != null, "public_origin_unconfigured", "Configure the approved public frontend origin before issuing share URLs.", 503);
        CustomerGroupView? group = null;
        if (groupId is {} id) { group = await CustomerGroup(id, null, ct); CC(group.SellerId == sellerId, "not_found", "Resource not found.", 404); }
        if (variantId is {} variant) { var product = await CustomerProduct(variant, ct); CC(product.Product.SellerId == sellerId, "not_found", "Resource not found.", 404); }
        var url = origin + (groupId != null ? "?groupId=" + groupId : variantId != null ? "?variantId=" + variantId : "");
        var message = group == null ? "Discover this shop on Groudeal. Better Together. Better Value." : "Groudeal group status: " + group.Status + ". " + group.RemainingQuantity.ToString(System.Globalization.CultureInfo.InvariantCulture) + " variant units still required.";
        return new { ShopPath = "/store/" + sellerId, ShareUrl = url, QrPayload = origin, Group = group,
            WhatsAppShareUrl = "https://wa.me/?text=" + Uri.EscapeDataString(message + " " + url),
            Alternatives = group == null ? null : await CustomerGroups(group.VariantId, null, new(1, 5), ct) };
    }
}
