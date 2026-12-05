using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    private void MvpMode() => CC(db.SellerMvpMode,"seller_mvp_disabled","Seller MVP is not enabled.",503);
    public async Task<bool> SellerMvpFeature(string key,CancellationToken ct)
    {
        if(!db.SellerMvpMode)return true;
        return await db.SellerFeatures.Where(x=>x.Key==key).Select(x=>(bool?)x.Enabled).SingleOrDefaultAsync(ct)??SellerMvpVisibility.CoreFeatures.Contains(key);
    }
    private async Task MvpRequireFeature(string key,CancellationToken ct)
    { CC(await SellerMvpFeature(key,ct),"feature_disabled","This operation is disabled in Seller MVP.",503); }
    private async Task<Seller> MvpSeller(Actor actor,bool locked,bool approved,CancellationToken ct)
    {
        CC(!actor.IsAdmin && await db.UsersProfile.AnyAsync(u=>u.Id==actor.UserId && u.Status==AccountStatus.Active,ct),"forbidden","Active seller account required.",403);
        var seller=await OwnedSeller(actor,ct);if(locked)seller=await LockSeller(seller.Id,ct);
        if(approved)CC(Eligible(seller),"seller_unavailable","Approved active seller required.",403);
        return seller;
    }
    private async Task<DateTimeOffset?> MvpEntitlementEnd(Guid seller,CancellationToken ct)
    {
        var now=clock.GetUtcNow();return await db.SellerActivations.Where(a=>a.SellerId==seller && a.State==SellerActivationState.Active && a.StartsAtUtc<=now && a.EndsAtUtc>now).MaxAsync(a=>a.EndsAtUtc,ct);
    }
    private async Task MvpNewSales(Seller seller,string feature,CancellationToken ct)
    {
        if(!db.SellerMvpMode)return;
        if(db.Database.CurrentTransaction is null)throw new InvalidOperationException("Acquisition eligibility requires a transaction.");
        await Advisory("seller-mvp-policy",ct);await MvpRequireFeature(feature,ct);
        CC(await SellerMvpVisibility.AcquirableSellers(db).AnyAsync(s=>s.Id==seller.Id,ct),"shop_unavailable","Approved, activated and open shop required for new purchases.",409);
    }
    private async Task MvpQuantity(Guid variant,decimal quantity,CancellationToken ct,bool purchase=true)
    {
        if(!db.SellerMvpMode)return;
        var row=await db.SellerVariantPolicies.AsNoTracking().Where(x=>x.VariantId==variant).Select(x=>new{x.Publication,x.ExpiresAtUtc,x.MinimumQuantity,x.QuantityIncrement}).SingleOrDefaultAsync(ct);
        CC(row!=null && row.Publication==SellerProductPublication.Published && (row.ExpiresAtUtc==null || row.ExpiresAtUtc>clock.GetUtcNow()),"product_unavailable","Published eligible product required.",409);
        CommercialRules.Quantity(quantity,await db.Variants.Where(v=>v.Id==variant).Select(v=>v.UnitOfMeasure).SingleAsync(ct));
        if(purchase)CC(quantity<=await db.SellerSettings.Select(s=>s.MaximumPurchaseQuantity).SingleAsync(ct),"quantity_limit","Quantity exceeds the current marketplace purchase limit.");
        CC(quantity>=row!.MinimumQuantity && quantity%row.QuantityIncrement==0,"invalid_quantity","Quantity must meet the declared minimum and increment.");
    }
    public async Task<object> SellerMvpCapabilities(CancellationToken ct)
    {
        if(!db.SellerMvpMode)return new {Enabled=false};
        var overrides=await db.SellerFeatures.AsNoTracking().ToDictionaryAsync(x=>x.Key,ct);
        return new {Enabled=true,Features=SellerMvpVisibility.CoreFeatures.Concat(SellerMvpVisibility.AdvancedFeatures).Select(key=>new SellerFeatureView(key,overrides.TryGetValue(key,out var item)?item.Enabled:SellerMvpVisibility.CoreFeatures.Contains(key),overrides.GetValueOrDefault(key)?.Version??0)),
            Units=Enum.GetNames<UnitOfMeasure>(),MoneyUnit="Paise",CommissionMinor=0,PlatformFeeMinor=0,PickupFeeMinor=0,
            PurchaseLimits=await db.SellerSettings.AsNoTracking().Select(s=>new{s.MaximumPurchaseQuantity,s.MaximumGroupMinutes,s.MaximumFulfillmentHours}).SingleAsync(ct),
            CounterCommitmentPolicy="ActualSellerRecordedCollectionOrVerifiedGatewayCapture",TentativeCounts=false,AutomaticRenewal=false,
            GroupGatewayAvailable=GroupPaymentsAvailable,InstantCheckoutConfigured=config.GetValue<bool>("Commerce:InstantCheckoutEnabled") && config.GetValue<bool>("PhonePe:Enabled") && config.GetValue<bool>("PhonePe:CheckoutEnabled"),GatewayVerificationRequiredForOnline=true,
            SellerDeliveryOperational=false,GroudealDeliveryOperational=false,GroudealDeliveryRequiresApprovedPartnerAreaFeeAndSlot=true,ServerTimeUtc=clock.GetUtcNow()};
    }
    public object SellerMvpDeliveryContract()
    {
        return new{SellerManaged=new{Operational=false,Status="AwaitingSellerDeliveryIntegration"},GroudealManaged=new{Operational=false,Status="AwaitingApprovedAreaPartnerAndSlotIntegration"},
            RequiredBeforeNewCheckout=new[]{"Actual approved service area and pickup coordinates","Verified serviceability for actual customer address","Transparent configured fee","Available operating slot and capacity","Authorized responsible seller or assigned partner","Customer fulfillment choice and locked charge"},
            ExistingPaidDelivery=new{Preserved=true,Transitions=new[]{"Preparing","ReadyForCollection","CollectedFromSeller","OutForDelivery","Delivered","DeliveryFailed","RescheduleRequired"},Verification="Existing customer Delivery OTP; Groudeal handover remains admin-authorized",SellerMayCompleteGroudealDelivery=false},
            Pickup=new{Supported=true,NewPurchaseRequiresEnabledFeatureAndEligibleShop=true,FeeMinor=0,Verification="Existing one-time pickup pass"},ProductionServiceAreaConfiguredByThisWork=false};
    }
    private string? MvpPublicUrl(Guid seller)
    {
        var origin=config["SellerMvp:PublicFrontendOrigin"];
        if(origin is not {Length:<=512} || !Uri.TryCreate(origin,UriKind.Absolute,out var uri) || uri.Scheme!="https" || !string.IsNullOrEmpty(uri.UserInfo) || uri.AbsolutePath!="/" || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))return null;
        return uri.GetLeftPart(UriPartial.Authority)+"/store/"+seller.ToString("D");
    }
    private async Task<SellerShopView> MvpShopDto(Seller seller,SellerShop shop,CancellationToken ct)
    {
        var now=clock.GetUtcNow();var end=await MvpEntitlementEnd(seller.Id,ct);
        var status=seller.Status==ResourceStatus.Inactive?ShopPublication.Suspended:shop.Publication;
        return new(seller.Id,shop.Version,seller.BusinessName,seller.Description,shop.BusinessType,shop.Mobility,shop.PreferredLanguage,status,seller.VerificationStatus,seller.Status,
            shop.IsOpen && shop.OpenFromUtc<=now && shop.OpenUntilUtc>now,shop.OpenFromUtc,shop.OpenUntilUtc,end,
            await SellerMvpVisibility.AcquirableSellers(db).AnyAsync(s=>s.Id==seller.Id,ct),"/store/"+seller.Id.ToString("D"),MvpPublicUrl(seller.Id),now)
            {PickupLocations=await db.Locations.AsNoTracking().Where(l=>l.SellerId==seller.Id && l.IsActive && l.IsPickupEnabled).OrderBy(l=>l.Id).Select(l=>new PickupResponse(l.Id,l.AddressLine1,l.AddressLine2,l.Area,l.City,l.State,l.PostalCode)).ToArrayAsync(ct)};
    }
    public async Task<SellerShopView> SellerMvpShop(Actor actor,CancellationToken ct)
    {
        MvpMode();var seller=await MvpSeller(actor,false,false,ct);
        var shop=await db.SellerShops.AsNoTracking().SingleOrDefaultAsync(x=>x.SellerId==seller.Id,ct)??throw Missing();
        return await MvpShopDto(seller,shop,ct);
    }
    public async Task<SellerShopView> SaveSellerMvpShop(Actor actor,SellerShopDraftRequest input,CancellationToken ct)
    {
        MvpMode();await MvpRequireFeature("Registration",ct);await CommercialCustomer(actor,ct);
        await CommercialCommand(actor,"mvp_shop_save",input.IdempotencyKey,input,async()=>{
            CC(Enum.IsDefined(input.Mobility) && Enum.IsDefined(input.TradeType),"invalid_shop","Invalid shop type.");
            CC(input.SellerType==null || Enum.IsDefined(input.SellerType.Value),"invalid_shop","Invalid seller category.");
            CC(System.Text.RegularExpressions.Regex.IsMatch(input.PreferredLanguage??"","^[a-z]{2}(-[A-Z]{2})?$"),"invalid_language","Use a supported language code.");
            var seller=await db.Sellers.SingleOrDefaultAsync(x=>x.OwnerUserId==actor.UserId,ct);
            if(seller==null){seller=new Seller{OwnerUserId=actor.UserId,SellerType=SellerType.Other,Status=ResourceStatus.Active,VerificationStatus=VerificationStatus.Pending,CreatedAt=clock.GetUtcNow()};db.Sellers.Add(seller);}
            else seller=await LockSeller(seller.Id,ct);
            var shop=await db.SellerShops.SingleOrDefaultAsync(x=>x.SellerId==seller.Id,ct);
            if(shop==null){CV(0,input.ExpectedVersion);shop=new SellerShop{Id=seller.Id,SellerId=seller.Id,CreatedAt=clock.GetUtcNow()};db.SellerShops.Add(shop);}
            else{CV(shop.Version,input.ExpectedVersion);shop.Version++;shop.Publication=ShopPublication.Draft;shop.IsOpen=false;shop.ReviewedEvidenceReference=null;}
            seller.BusinessName=PublicCommercialText(input.ShopName,120);seller.Description=PublicCommercialText(input.Description,1000,false);seller.TradeType=input.TradeType;seller.UpdatedAt=clock.GetUtcNow();
            if(input.SellerType is {} sellerType)seller.SellerType=sellerType;
            shop.BusinessType=PublicCommercialText(input.BusinessType,80);shop.Mobility=input.Mobility;shop.PreferredLanguage=input.PreferredLanguage!;shop.UpdatedAt=clock.GetUtcNow();
            Audit(actor,"SellerMvpShopSaved",shop);return seller.Id;
        },ct);
        return await SellerMvpShop(actor,ct);
    }
    public async Task<SellerShopView> SaveSellerMvpContact(Actor actor,SellerShopContactRequest input,CancellationToken ct)
    {
        MvpMode();await MvpRequireFeature("Registration",ct);
        CC(System.Text.RegularExpressions.Regex.IsMatch(input.ContactPhone??"","^\\+?[0-9]{10,15}$"),"invalid_contact","Use an actual bounded contact phone number.");
        CC(input.ContactEmail is {Length:<=254} && (input.ContactEmail.Length==0 || System.Net.Mail.MailAddress.TryCreate(input.ContactEmail,out var address) && address.Address==input.ContactEmail),"invalid_contact","Invalid contact email.");
        CC(input.FssaiRegistrationNumber==null || System.Text.RegularExpressions.Regex.IsMatch(input.FssaiRegistrationNumber,"^[0-9]{14}$"),"invalid_registration","Invalid applicable food registration number.");
        await CommercialCommand(actor,"mvp_shop_contact",input.IdempotencyKey,input,async()=>{
            var seller=await MvpSeller(actor,true,false,ct);var shop=await db.SellerShops.SingleOrDefaultAsync(s=>s.SellerId==seller.Id,ct)??throw Missing();CV(shop.Version,input.ExpectedVersion);
            seller.ContactPhone=input.ContactPhone!;seller.ContactEmail=input.ContactEmail!;seller.FssaiRegistrationNumber=input.FssaiRegistrationNumber;seller.UpdatedAt=clock.GetUtcNow();
            shop.Publication=ShopPublication.Draft;shop.IsOpen=false;shop.ReviewedEvidenceReference=null;shop.Version++;shop.UpdatedAt=clock.GetUtcNow();Audit(actor,"SellerContactDraftSaved",shop);return seller.Id;
        },ct);return await SellerMvpShop(actor,ct);
    }
    public async Task<SellerShopContactView> SellerMvpContact(Actor actor,CancellationToken ct)
    {
        var seller=await MvpSeller(actor,false,false,ct);var version=await db.SellerShops.Where(s=>s.SellerId==seller.Id).Select(s=>(long?)s.Version).SingleOrDefaultAsync(ct)??throw Missing();
        return new(version,seller.SellerType,seller.ContactPhone,seller.ContactEmail,seller.FssaiRegistrationNumber);
    }
    public async Task<SellerShopView> SubmitSellerMvpShop(Actor actor,SellerShopSubmitRequest input,CancellationToken ct)
    {
        MvpMode();await MvpRequireFeature("Registration",ct);
        await CommercialCommand(actor,"mvp_shop_submit",input.IdempotencyKey,input,async()=>{
            var seller=await MvpSeller(actor,true,false,ct);var shop=await db.SellerShops.SingleOrDefaultAsync(x=>x.SellerId==seller.Id,ct)??throw Missing();CV(shop.Version,input.ExpectedVersion);
            CC(input.VerificationReferences.ValueKind==JsonValueKind.Object && System.Text.Encoding.UTF8.GetByteCount(input.VerificationReferences.GetRawText())<=6000,"invalid_verification","Use bounded applicable verification references.");
            foreach(var reference in input.VerificationReferences.EnumerateObject())
                CC(new[]{"identity","businessRegistration","gst","fssai","settlementAccount"}.Contains(reference.Name) && reference.Value.ValueKind==JsonValueKind.String && reference.Value.GetString()!.Length<=300,"invalid_verification","Use only necessary verification reference fields.");
            CC(!string.IsNullOrWhiteSpace(seller.ContactPhone) && await db.Locations.AnyAsync(x=>x.SellerId==seller.Id && x.IsActive && x.IsPickupEnabled,ct),"incomplete_shop","Complete contact and actual shop address before verification.");
            shop.TermsVersion=CT(input.TermsVersion,40);shop.TermsAcceptedAtUtc=clock.GetUtcNow();shop.VerificationCiphertext=protection.CreateProtector("Groudeal.SellerVerification.v1",seller.Id.ToString("N")).Protect(input.VerificationReferences.GetRawText());
            shop.Publication=ShopPublication.VerificationPending;shop.IsOpen=false;shop.Version++;shop.UpdatedAt=clock.GetUtcNow();Audit(actor,"SellerMvpVerificationSubmitted",shop);return seller.Id;
        },ct);return await SellerMvpShop(actor,ct);
    }
    public async Task<object> ReviewSellerMvpShop(Actor actor,Guid sellerId,SellerShopReviewRequest input,CancellationToken ct)
    {
        Admin(actor);MvpMode();
        await CommercialCommand(actor,"mvp_shop_review",input.IdempotencyKey,new{sellerId,input},async()=>{
            var seller=await LockSeller(sellerId,ct);var shop=await db.SellerShops.SingleOrDefaultAsync(x=>x.SellerId==sellerId,ct)??throw Missing();CV(shop.Version,input.ExpectedVersion);
            var previous=shop.Publication.ToString();
            CC(input.Decision is ShopPublication.Approved or ShopPublication.Rejected or ShopPublication.Suspended,"invalid_decision","Choose an authorized review decision.");
            CT(input.Reason,300);shop.ReviewedEvidenceReference=CT(input.EvidenceReference,200);
            if(input.Decision==ShopPublication.Approved){CC(shop.TermsAcceptedAtUtc!=null && shop.VerificationCiphertext.Length>0 && shop.Publication is ShopPublication.VerificationPending or ShopPublication.Suspended,"verification_required","Review a submitted applicable verification package.",409);
                CC(seller.SellerType!=SellerType.Grocery || !string.IsNullOrWhiteSpace(seller.FssaiRegistrationNumber),"verification_required","Applicable food-business registration must be reviewed.",409);
                seller.VerificationStatus=VerificationStatus.Approved;seller.Status=ResourceStatus.Active;var user=await users.FindByIdAsync(seller.OwnerUserId.ToString())??throw Missing();if(!await users.IsInRoleAsync(user,"Seller"))Require((await users.AddToRoleAsync(user,"Seller")).Succeeded,"Unable to grant seller access.");
            }else if(input.Decision==ShopPublication.Suspended)seller.Status=ResourceStatus.Inactive;
            else seller.VerificationStatus=VerificationStatus.Rejected;
            shop.Publication=input.Decision;shop.IsOpen=false;shop.Version++;shop.UpdatedAt=clock.GetUtcNow();seller.ReviewerUserId=actor.UserId;seller.ReviewedAt=clock.GetUtcNow();AdminChange(actor,"SellerMvpShopReviewed",shop,input.Reason,previous,shop.Publication.ToString());return sellerId;
        },ct);
        var s=await db.Sellers.AsNoTracking().SingleAsync(x=>x.Id==sellerId,ct);return await MvpShopDto(s,await db.SellerShops.AsNoTracking().SingleAsync(x=>x.SellerId==sellerId,ct),ct);
    }
    public async Task<SellerShopView> OpenSellerMvpShop(Actor actor,SellerShopOpenRequest input,CancellationToken ct)
    {
        MvpMode();await CommercialCommand(actor,"mvp_shop_open",input.IdempotencyKey,input,async()=>{
            var s=await MvpSeller(actor,true,false,ct);var sh=await db.SellerShops.SingleOrDefaultAsync(x=>x.SellerId==s.Id,ct)??throw Missing();CV(sh.Version,input.ExpectedVersion);
            if(input.Open){CC(Eligible(s) && sh.Publication==ShopPublication.Approved && await MvpEntitlementEnd(s.Id,ct)!=null,"activation_required","Approved active entitlement required.",409);
                CC(input.OpensAtUtc!=null && input.ClosesAtUtc>input.OpensAtUtc && input.ClosesAtUtc-input.OpensAtUtc<=TimeSpan.FromDays(1),"invalid_hours","Declare an explicit operating window of at most 24 hours.");}
            sh.IsOpen=input.Open;sh.OpenFromUtc=input.OpensAtUtc?.ToUniversalTime();sh.OpenUntilUtc=input.ClosesAtUtc?.ToUniversalTime();sh.Version++;sh.UpdatedAt=clock.GetUtcNow();Audit(actor,input.Open?"SellerShopOpened":"SellerShopClosed",sh);return s.Id;
        },ct);return await SellerMvpShop(actor,ct);
    }
    public async Task<object> SellerMvpConfiguration(Actor actor,CancellationToken ct)
    {Admin(actor);MvpMode();return new{Settings=await db.SellerSettings.AsNoTracking().SingleAsync(x=>x.Id==SellerMvpSettings.Singleton,ct),Capabilities=await SellerMvpCapabilities(ct)};}
    public async Task<object> SetSellerMvpConfiguration(Actor actor,SellerActivationSettingsRequest input,CancellationToken ct)
    {
        Admin(actor);MvpMode();await CommercialCommand(actor,"mvp_settings",input.IdempotencyKey,input,async()=>{
            await Advisory("seller-mvp-policy",ct);var row=await db.SellerSettings.SingleAsync(x=>x.Id==SellerMvpSettings.Singleton,ct);await db.Entry(row).ReloadAsync(ct);CV(row.Version,input.ExpectedVersion);
            CC((input.DailyFeeMinor==0 || input.DailyFeeMinor is >=100 and <=10000000) && input.DurationMinutes is >=1 and <=44640 && input.TrialMinutes is >=1 and <=44640,"invalid_configuration","Invalid activation amount/duration.");
            var maxQuantity=input.MaximumPurchaseQuantity??row.MaximumPurchaseQuantity;var maxGroup=input.MaximumGroupMinutes??row.MaximumGroupMinutes;var maxFulfillment=input.MaximumFulfillmentHours??row.MaximumFulfillmentHours;
            CC(maxQuantity is >0 and <=1000000 && decimal.Round(maxQuantity,3)==maxQuantity && maxGroup is >=1 and <=44640 && maxFulfillment is >=1 and <=168,"invalid_configuration","Use bounded supported purchase and deadline limits.");
            var previous=new{row.DailyFeeMinor,row.DurationMinutes,row.TrialMinutes,row.MaximumPurchaseQuantity,row.MaximumGroupMinutes,row.MaximumFulfillmentHours,row.Version};
            CT(input.Reason,300);row.DailyFeeMinor=input.DailyFeeMinor;row.DurationMinutes=input.DurationMinutes;row.TrialMinutes=input.TrialMinutes;row.Version++;
            row.MaximumPurchaseQuantity=maxQuantity;row.MaximumGroupMinutes=maxGroup;row.MaximumFulfillmentHours=maxFulfillment;
            AdminChange(actor,"SellerActivationPolicyChanged",row,input.Reason,previous,new{row.DailyFeeMinor,row.DurationMinutes,row.TrialMinutes,row.MaximumPurchaseQuantity,row.MaximumGroupMinutes,row.MaximumFulfillmentHours,row.Version});return row.Id;
        },ct);return await SellerMvpConfiguration(actor,ct);
    }
    public async Task<object> SetSellerMvpFeature(Actor actor,string key,SellerFeatureRequest input,CancellationToken ct)
    {
        Admin(actor);MvpMode();CC(SellerMvpVisibility.CoreFeatures.Concat(SellerMvpVisibility.AdvancedFeatures).Contains(key),"invalid_feature","Unknown feature.");
        CC(!CustomerMvpMode || !input.Enabled || !SellerMvpVisibility.AdvancedFeatures.Contains(key),"phase1_feature_unavailable","Advanced commercial and new delivery initiation remain disabled in Customer Phase1.",409);
        await CommercialCommand(actor,"mvp_feature",input.IdempotencyKey,new{key,input},async()=>{
            await Advisory("seller-mvp-policy",ct);var row=await db.SellerFeatures.SingleOrDefaultAsync(x=>x.Key==key,ct);
            if(row==null){CV(0,input.ExpectedVersion);row=new SellerFeature{Key=key};db.SellerFeatures.Add(row);}else{await db.Entry(row).ReloadAsync(ct);CV(row.Version,input.ExpectedVersion);}
            var previous=row.Version==0?SellerMvpVisibility.CoreFeatures.Contains(key):row.Enabled;
            row.Enabled=input.Enabled;row.Version++;row.UpdatedAt=clock.GetUtcNow();AdminChange(actor,"SellerFeatureChanged",row,input.Reason,previous,row.Enabled);return row.Id;
        },ct);return await SellerMvpCapabilities(ct);
    }
}
