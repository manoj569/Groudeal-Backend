using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public async Task<SellerShopView> MoveSellerMvpShop(Actor actor,SellerShopLocationRequest input,CancellationToken ct)
    {
        MvpMode();Validate.With(input.Location,new LocationValidator());CT(input.Reason,300);
        await CommercialCommand(actor,"mvp_shop_location",input.IdempotencyKey,input,async()=>{
            var seller=await MvpSeller(actor,true,false,ct);var shop=await db.SellerShops.SingleAsync(s=>s.SellerId==seller.Id,ct);CV(shop.Version,input.ExpectedVersion);
            var outstanding=await db.InstantOrders.AnyAsync(o=>o.SellerId==seller.Id && (o.Status==InstantOrderStatus.Paid || o.Status==InstantOrderStatus.ReadyForPickup),ct) ||
                await db.Pickups.AnyAsync(p=>p.SellerId==seller.Id && (p.Status==PickupStatus.Pending || p.Status==PickupStatus.ReadyForPickup),ct);
            CC(!outstanding || input.AcknowledgeExistingCommitments,"pickup_commitments_exist","Acknowledge unchanged existing pickup commitments before changing the current location.",409);
            foreach(var location in await db.Locations.Where(l=>l.SellerId==seller.Id && l.IsActive).ToArrayAsync(ct))location.IsActive=false;
            var a=input.Location;var next=new SellerLocation{SellerId=seller.Id,AddressLine1=a.AddressLine1,AddressLine2=a.AddressLine2,Area=a.Area,City=a.City,State=a.State,PostalCode=a.PostalCode,Latitude=a.Latitude,Longitude=a.Longitude,IsActive=true,IsPickupEnabled=true};db.Locations.Add(next);
            shop.Version++;shop.UpdatedAt=clock.GetUtcNow();
            if(outstanding){var issue=new SellerSupportIssue{SellerId=seller.Id,Type="LocationChange",DescriptionCiphertext=protection.CreateProtector("Groudeal.SellerIssue.v1",seller.Id.ToString("N")).Protect(input.Reason),CreatedAt=clock.GetUtcNow()};db.SellerIssues.Add(issue);
                var customers=await db.InstantOrders.Where(o=>o.SellerId==seller.Id && (o.Status==InstantOrderStatus.Paid || o.Status==InstantOrderStatus.ReadyForPickup)).Select(o=>o.CustomerId).Distinct().ToArrayAsync(ct);
                foreach(var customer in customers)Notify(customer,NotificationType.SellerPickupLocationNotice,issue.Id);
                foreach(var customer in await db.Pickups.Where(p=>p.SellerId==seller.Id && (p.Status==PickupStatus.Pending || p.Status==PickupStatus.ReadyForPickup)).Select(p=>p.CustomerUserId).Distinct().ToArrayAsync(ct))Notify(customer,NotificationType.SellerGroupPickupLocationNotice,issue.Id);
            }
            Audit(actor,"SellerCurrentLocationChanged",next,input.Reason);return seller.Id;
        },ct);return await SellerMvpShop(actor,ct);
    }
    private SellerVariantPolicyView MvpVariantPolicyDto(SellerVariantPolicy row) => new(row.VariantId,row.Version,row.Publication,row.MinimumQuantity,row.QuantityIncrement,
        row.PrivateCostCiphertext==null?null:long.Parse(protection.CreateProtector("Groudeal.SellerPrivateCost.v1",row.SellerId.ToString("N"),row.VariantId.ToString("N")).Unprotect(row.PrivateCostCiphertext),System.Globalization.CultureInfo.InvariantCulture),
        row.Grade,row.Quality,row.Storage,row.ManufacturedAtUtc,row.ExpiresAtUtc,row.PickupEnabled);
    public async Task<SellerVariantPolicyView> GetSellerVariantPolicy(Actor actor,Guid id,CancellationToken ct)
    {var seller=await MvpSeller(actor,false,false,ct);return MvpVariantPolicyDto(await db.SellerVariantPolicies.AsNoTracking().SingleOrDefaultAsync(x=>x.VariantId==id && x.SellerId==seller.Id,ct)??throw Missing());}
    public async Task<SellerVariantPolicyView> SaveSellerVariantPolicy(Actor actor,Guid id,SellerVariantPolicyRequest input,CancellationToken ct)
    {
        MvpMode();await CommercialCommand(actor,"mvp_variant_policy",input.IdempotencyKey,new{id,input},async()=>{
            var seller=await MvpSeller(actor,true,true,ct);var variant=await db.Variants.SingleOrDefaultAsync(v=>v.Id==id && v.SellerId==seller.Id,ct)??throw Missing();
            CC(Enum.IsDefined(input.Publication),"invalid_publication","Invalid product publication state.");
            CommercialRules.Quantity(input.MinimumQuantity,variant.UnitOfMeasure);CommercialRules.Quantity(input.QuantityIncrement,variant.UnitOfMeasure);
            CC(input.MinimumQuantity%input.QuantityIncrement==0 && (input.PrivateUnitCostMinor==null || input.PrivateUnitCostMinor is >=0 and <=CommercialRules.MaximumMinor),"invalid_product_terms","Invalid quantity increment or private cost.");
            CC(input.ManufacturedAtUtc==null || input.ExpiresAtUtc==null || input.ExpiresAtUtc>input.ManufacturedAtUtc,"invalid_product_dates","Product expiry must follow manufacturing.");
            if(input.Publication==SellerProductPublication.Published){await MvpRequireFeature("Listing",ct);CC(input.PickupEnabled,"free_pickup_required","Free seller pickup is mandatory for publication.");CC(await MvpEntitlementEnd(seller.Id,ct)!=null,"activation_required","Activate the shop before publishing.",409);CC(input.ExpiresAtUtc==null || input.ExpiresAtUtc>clock.GetUtcNow(),"product_expired","Expired products cannot be published.",409);}
            var row=await db.SellerVariantPolicies.SingleOrDefaultAsync(x=>x.VariantId==id,ct);
            if(row==null){CV(0,input.ExpectedVersion);row=new SellerVariantPolicy{SellerId=seller.Id,VariantId=id,CreatedAt=clock.GetUtcNow()};db.SellerVariantPolicies.Add(row);}else{CV(row.Version,input.ExpectedVersion);row.Version++;}
            row.Publication=input.Publication;row.MinimumQuantity=input.MinimumQuantity;row.QuantityIncrement=input.QuantityIncrement;
            row.PrivateCostCiphertext=input.PrivateUnitCostMinor==null?null:protection.CreateProtector("Groudeal.SellerPrivateCost.v1",seller.Id.ToString("N"),id.ToString("N")).Protect(input.PrivateUnitCostMinor.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            row.Grade=PublicCommercialText(input.Grade,100,false);row.Quality=PublicCommercialText(input.Quality,500,false);row.Storage=PublicCommercialText(input.Storage,500,false);row.ManufacturedAtUtc=input.ManufacturedAtUtc?.ToUniversalTime();row.ExpiresAtUtc=input.ExpiresAtUtc?.ToUniversalTime();row.PickupEnabled=input.PickupEnabled;row.UpdatedAt=clock.GetUtcNow();Audit(actor,"SellerProductTermsChanged",row);return row.Id;
        },ct);return await GetSellerVariantPolicy(actor,id,ct);
    }
    private async Task MvpInventoryContext(Actor? actor,string kind,Guid? reference,CancellationToken ct)
    {
        if(db.Database.CurrentTransaction==null)throw new InvalidOperationException("Inventory audit context requires a transaction.");
        var actorId=actor?.UserId.ToString()??"";var referenceId=reference?.ToString()??"";
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('groudeal.inventory_kind',{kind},true),set_config('groudeal.inventory_actor',{actorId},true),set_config('groudeal.inventory_reference',{referenceId},true)",ct);
    }
    public async Task<InventoryResponse> SellerMvpStockChange(Actor actor,Guid variantId,SellerStockChangeRequest input,CancellationToken ct)
    {
        MvpMode();await CommercialCommand(actor,"mvp_inventory_change",input.IdempotencyKey,new{variantId,input},async()=>{
            var seller=await MvpSeller(actor,true,true,ct);var variant=await db.Variants.SingleOrDefaultAsync(v=>v.Id==variantId && v.SellerId==seller.Id,ct)??throw Missing();
            CC(await PhysicalVariant(variantId,ct),"physical_stock_required","Physical inventory required.");
            CC(input.Kind is "Restock" or "Damage" or "Adjustment","invalid_movement","Choose a supported stock movement.");CT(input.Reason,300);
            CC(input.Quantity is >=0 and <=1000000 && decimal.Round(input.Quantity,3)==input.Quantity,"invalid_quantity","Use a supported bounded stock quantity.");
            var stock=await db.Inventories.SingleOrDefaultAsync(i=>i.ProductVariantId==variantId,ct);var before=stock?.AvailableQuantity??0;CV(stock?.Version??0,input.ExpectedVersion);
            var next=input.Kind=="Restock"?before+input.Quantity:input.Kind=="Damage"?before-input.Quantity:input.Quantity;
            CC(input.Kind=="Adjustment" || input.Quantity>0,"invalid_quantity","Movement quantity must be positive.");
            var free=await FreeInventory(variantId,ct);InventoryRules.Validate(next,before-free,variant.UnitOfMeasure);
            if(stock==null){stock=new Inventory{SellerId=seller.Id,ProductVariantId=variantId,CreatedAt=clock.GetUtcNow()};db.Inventories.Add(stock);}
            stock.AvailableQuantity=next;stock.Version++;stock.UpdatedAt=clock.GetUtcNow();await MvpInventoryContext(actor,input.Kind,stock.Id,ct);Audit(actor,"SellerInventory"+input.Kind,stock,input.Reason);return stock.Id;
        },ct);
        var sku=await db.Variants.AsNoTracking().SingleAsync(v=>v.Id==variantId,ct);return await InventoryDto(sku,await db.Inventories.AsNoTracking().SingleAsync(i=>i.ProductVariantId==variantId,ct),ct);
    }
    public async Task<PageResponse<InventoryMovement>> SellerMvpMovements(Actor actor,PageRequest page,CancellationToken ct)
    {var seller=await MvpSeller(actor,false,false,ct);Page(page);var q=db.InventoryMovements.AsNoTracking().Where(x=>x.SellerId==seller.Id);return new(await q.OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip(page.Offset).Take(page.PageSize).ToArrayAsync(ct),page.Page,page.PageSize,await q.CountAsync(ct));}
    public async Task<byte[]> SellerMvpShopQr(Actor actor,CancellationToken ct)
    {
        MvpMode();await MvpRequireFeature("Sharing",ct);var seller=await MvpSeller(actor,false,false,ct);var url=MvpPublicUrl(seller.Id);
        CC(url!=null,"public_origin_unconfigured","Configure the approved public frontend origin before issuing printable shop QR codes.",503);
        CC(OperationalSeller(seller) && await db.SellerShops.AnyAsync(s=>s.SellerId==seller.Id && s.Publication==ShopPublication.Approved,ct),"shop_unavailable","Reviewed active shop required for public sharing.",409);
        return QRCoder.PngByteQRCodeHelper.GetQRCode(url!,QRCoder.QRCodeGenerator.ECCLevel.Q,10);
    }
    public async Task<object> SellerMvpShare(Actor actor,Guid? groupId,CancellationToken ct,Guid? variantId=null)
    {
        MvpMode();await MvpRequireFeature("Sharing",ct);var seller=await MvpSeller(actor,false,false,ct);var url=MvpPublicUrl(seller.Id);
        CC(url!=null,"public_origin_unconfigured","Configure an approved public frontend origin before issuing printable shop QR payloads.",503);
        CC(OperationalSeller(seller) && await db.SellerShops.AnyAsync(s=>s.SellerId==seller.Id && s.Publication==ShopPublication.Approved,ct),"shop_unavailable","Reviewed active shop required for public sharing.",409);
        CC(groupId==null || variantId==null,"invalid_share","Choose either a group or an individual product.");
        var message=seller.BusinessName+" on Groudeal.";
        if(groupId is {} id){var c=await db.Campaigns.AsNoTracking().SingleOrDefaultAsync(c=>c.Id==id && c.SellerId==seller.Id,ct)??throw Missing();var open=c.Status==CampaignStatus.Open && c.ExpiresAtUtc>clock.GetUtcNow();message+=" Group status: "+(c.Status==CampaignStatus.Open && !open?"ExpiredAwaitingFinalization":c.Status.ToString())+".";if(open)message+=" "+Math.Max(0,c.TargetQuantity-c.ReservedQuantity).ToString(System.Globalization.CultureInfo.InvariantCulture)+" variant units still required.";}
        if(variantId is {} productVariant){var variant=await db.Variants.AsNoTracking().SingleOrDefaultAsync(v=>v.Id==productVariant && v.SellerId==seller.Id && v.IsActive && v.InstantUnitPrice>0 && PublicProducts.Any(p=>p.Id==v.ProductId) && db.SellerVariantPolicies.Any(p=>p.VariantId==v.Id && p.Publication==SellerProductPublication.Published),ct)??throw Missing();message+=" Product: "+variant.VariantName+". Instant price: "+variant.InstantUnitPrice!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)+" INR per variant unit.";}
        var shareUrl=groupId is {} sharedGroup?url+"?groupId="+sharedGroup.ToString("D"):variantId is {} sharedVariant?url+"?variantId="+sharedVariant.ToString("D"):url;
        return new{SellerId=seller.Id,GroupId=groupId,VariantId=variantId,ShopPath="/store/"+seller.Id.ToString("D"),PublicShopUrl=url,ShareUrl=shareUrl,QrPayload=url,QrDownloadPath="/api/v1/seller-mvp/me/shop/qr.png",Message=message,WhatsAppShareUrl="https://wa.me/?text="+Uri.EscapeDataString(message+" "+shareUrl),ServerTimeUtc=clock.GetUtcNow()};
    }
}
