using System.Net;
using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.IntegrationTests;

public sealed partial class DiscoveryTests
{
    private async Task<Guid> First10Stock(Dataset d,decimal stock=12)
    {
        await using var scope=d.Factory.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
        var v=await db.Variants.SingleAsync(v=>v.ProductId==d.Product);v.InstantUnitPrice=19.50m;
        db.Inventories.Add(new(){ProductVariantId=v.Id,SellerId=d.Seller,AvailableQuantity=stock});await db.SaveChangesAsync();return v.Id;
    }
    [Fact] public async Task First10_populated_buy_now_category_search_and_storefront_share_real_data()
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();var variant=await First10Stock(d);
        var page=await Read<PageResponse<InstantProduct>>(await client.GetAsync($"/api/v1/discovery/instant-products?postalCode={d.Postal}&minPrice=19&maxPrice=20&sort=price-asc"));
        var item=Assert.Single(page.Items);Assert.Equal(variant,item.VariantId);Assert.Equal(19.5m,item.UnitPrice);Assert.Equal(12,item.AvailableQuantity);Assert.False(item.CheckoutEnabled);Assert.Null(item.ImageUrl);
        var category=await Read<CategoryDiscovery>(await client.GetAsync($"/api/v1/categories/rice/discovery?postalCode={d.Postal}"));Assert.Equal(variant,Assert.Single(category.InstantProducts!.Items).VariantId);
        var search=await Read<DiscoverySearch>(await client.GetAsync($"/api/v1/discovery/search?q=rice&postalCode={d.Postal}"));Assert.Contains(search.InstantProducts!.Items,x=>x.VariantId==variant);Assert.True(Assert.Single(search.Products.Items).HasInstantOffer);Assert.Null(search.CreateDemand);
        var shop=await Read<SellerStorefront>(await client.GetAsync($"/api/v1/storefronts/{d.Seller}?postalCode={d.Postal}"));Assert.Equal(variant,Assert.Single(shop.InstantProducts!.Items).VariantId);Assert.Single(shop.Products.Items);Assert.NotEmpty(shop.Categories!);
        var sellers=await Read<PageResponse<LocalSeller>>(await client.GetAsync($"/api/v1/sellers?postalCode={d.Postal}&search=synthetic"));var seller=Assert.Single(sellers.Items);Assert.Equal(d.Seller,seller.Id);Assert.Equal(SellerTradeType.Retailer,seller.TradeType);
        var json=await client.GetStringAsync($"/api/v1/sellers?postalCode={d.Postal}");Assert.DoesNotContain("PRIVATE_PHONE",json);Assert.DoesNotContain("PRIVATE_CONTACT",json);Assert.DoesNotContain("ownerUserId",json);
    }
    [Theory] [InlineData("wholesale")] [InlineData("unverified")] [InlineData("inactive")] [InlineData("owner")] [InlineData("location")] [InlineData("product")] [InlineData("variant")] [InlineData("category")]
    public async Task First10_ineligible_resources_are_hidden_everywhere(string invalid)
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();await First10Stock(d);
        await using(var scope=f.Services.CreateAsyncScope()) {
            var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var s=await db.Sellers.SingleAsync(s=>s.Id==d.Seller);
            if(invalid=="wholesale")s.TradeType=SellerTradeType.Wholesaler;if(invalid=="unverified")s.VerificationStatus=VerificationStatus.Pending;if(invalid=="inactive")s.Status=ResourceStatus.Inactive;
            if(invalid=="owner")(await db.UsersProfile.SingleAsync(u=>u.Id==s.OwnerUserId)).Status=AccountStatus.Suspended;
            if(invalid=="location")(await db.Locations.SingleAsync(l=>l.Id==d.Location)).IsActive=false;
            if(invalid=="product")(await db.Products.SingleAsync(p=>p.Id==d.Product)).Status=ResourceStatus.Inactive;
            if(invalid=="variant")(await db.Variants.SingleAsync(v=>v.ProductId==d.Product)).IsActive=false;
            if(invalid=="category"){var category=new Category {Name="Unavailable",Slug=Guid.NewGuid().ToString("N"),IsActive=false};db.Categories.Add(category);(await db.Products.SingleAsync(p=>p.Id==d.Product)).CategoryId=category.Id;}
            await db.SaveChangesAsync();
        }
        Assert.Empty((await Read<PageResponse<InstantProduct>>(await client.GetAsync($"/api/v1/discovery/instant-products?postalCode={d.Postal}"))).Items);
        if(invalid is "wholesale" or "unverified" or "inactive" or "owner" or "location")Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"/api/v1/storefronts/{d.Seller}?postalCode={d.Postal}")).StatusCode);
    }
    [Fact] public async Task First10_group_and_instant_commitments_match_authoritative_inventory()
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();var variant=await First10Stock(d,20);
        await using(var scope=f.Services.CreateAsyncScope()) {
            var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            db.Campaigns.Add(new(){SellerId=d.Seller,ProductVariantId=variant,SellerLocationId=d.Location,Title="Committed stock",ReferenceUnitPrice=20,GroupUnitPrice=15,TargetQuantity=5,CommittedQuantity=5,MinimumReservationQuantity=1,MaximumReservationQuantity=5,StartsAtUtc=DateTimeOffset.UtcNow,ExpiresAtUtc=DateTimeOffset.UtcNow.AddDays(1)});
            db.InstantOrders.Add(new(){CustomerId=d.Customer,SellerId=d.Seller,ProductVariantId=variant,SellerLocationId=d.Location,Quantity=3,UnitPriceSnapshot=19.5m,TotalAmount=58.5m,Currency="INR",IdempotencyKey=Guid.NewGuid().ToString("N"),ExpiresAtUtc=DateTimeOffset.UtcNow.AddHours(1)});
            await db.SaveChangesAsync();
        }
        var row=Assert.Single((await Read<PageResponse<InstantProduct>>(await client.GetAsync($"/api/v1/discovery/instant-products?postalCode={d.Postal}"))).Items);Assert.Equal(12,row.AvailableQuantity);
        await using(var scope=f.Services.CreateAsyncScope()){var offer=await scope.ServiceProvider.GetRequiredService<Marketplace>().InstantOffer(variant,default);Assert.Equal(offer.AvailableQuantity,row.AvailableQuantity);}
    }
    [Fact] public async Task First10_filter_errors_empty_stock_and_unsupported_location_are_explicit()
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();await First10Stock(d,0);
        var row=Assert.Single((await Read<PageResponse<InstantProduct>>(await client.GetAsync($"/api/v1/discovery/instant-products?postalCode={d.Postal}"))).Items);Assert.False(row.InStock);Assert.False(row.InstantPurchaseEligible);
        foreach(var suffix in new[]{"inStockOnly=true","minPrice=100","search=%27%25%5F"})Assert.Empty((await Read<PageResponse<InstantProduct>>(await client.GetAsync($"/api/v1/discovery/instant-products?postalCode={d.Postal}&{suffix}"))).Items);
        Assert.Empty((await Read<PageResponse<InstantProduct>>(await client.GetAsync("/api/v1/discovery/instant-products?postalCode=999999"))).Items);
        foreach(var suffix in new[]{"page=0","pageSize=101","sort=unknown","minPrice=20&maxPrice=1","postalCode=abc","search=a"})Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync("/api/v1/discovery/instant-products?"+suffix)).StatusCode);
    }
    [Fact] public async Task First10_deal_cards_enrich_existing_contract_and_price_filters()
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();var id=await Campaign(d);
        var page=await Read<PageResponse<DealCard>>(await client.GetAsync($"/api/v1/discovery/deals/new?postalCode={d.Postal}&search=rice&minPrice=70&maxPrice=90"));
        var card=Assert.Single(page.Items);Assert.Equal(id,card.Id);Assert.Equal(d.Seller,card.SellerId);Assert.NotEqual(Guid.Empty,card.VariantId);Assert.Equal(100,card.AvailableQuantity);Assert.Equal(0,card.ReservedQuantity);Assert.NotEmpty(card.Tiers!);
        Assert.Empty((await Read<PageResponse<DealCard>>(await client.GetAsync($"/api/v1/discovery/deals/new?postalCode={d.Postal}&maxPrice=10"))).Items);
        var detail=await Read<GroupDealDetail>(await client.GetAsync($"/api/v1/group-buys/{id}/deal"));Assert.Equal(card.VariantId,detail.VariantId);Assert.Equal(1,detail.MinimumQuantity);Assert.Equal(100,detail.ReferenceUnitPrice);Assert.NotNull(detail.Images);
    }
    [Fact] public async Task First10_media_ownership_replacement_deletion_and_visibility()
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();await First10Stock(d);
        f.Services.GetRequiredService<IConfiguration>()["Media:Enabled"]="true";
        var bytes=Convert.FromHexString("89504e470d0a1a0a0000000d49484452000000010000000108060000001f15c4890000000d49444154789c63f8cfc0f01f00050001ff89993d1d0000000049454e44ae426082");
        await using var scope=f.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();var service=scope.ServiceProvider.GetRequiredService<CatalogImageService>();
        var seller=await db.Sellers.SingleAsync(s=>s.Id==d.Seller);var actor=new Actor(seller.OwnerUserId,false,"first10-image");
        var denied=await Assert.ThrowsAsync<BusinessException>(()=>service.Change(new(d.Customer,false,"foreign"),"product",d.Product,0,bytes,"rice",default));Assert.Equal(404,denied.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.PutAsync($"/api/v1/seller/products/{d.Product}/images/0",new ByteArrayContent(bytes))).StatusCode);
        var first=(await service.Change(actor,"product",d.Product,1,bytes,"secondary",default))!;
        var primary=(await service.Change(actor,"product",d.Product,0,bytes,"primary",default))!;
        Assert.Equal(bytes,await client.GetByteArrayAsync(primary.Url));
        var listing=await Read<PageResponse<InstantProduct>>(await client.GetAsync($"/api/v1/discovery/instant-products?postalCode={d.Postal}"));Assert.Equal(primary.Url,Assert.Single(listing.Items).ImageUrl);
        var replacement=(await service.Change(actor,"product",d.Product,0,bytes,"replacement",default))!;Assert.NotEqual(primary.Id,replacement.Id);Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(primary.Url)).StatusCode);
        var invalid=await Assert.ThrowsAsync<BusinessException>(()=>service.Change(actor,"product",d.Product,0,[1,2,3],"bad",default));Assert.Equal(400,invalid.StatusCode);
        Assert.Equal(bytes,await client.GetByteArrayAsync(replacement.Url));
        await service.Change(actor,"product",d.Product,0,null,null,default);Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(replacement.Url)).StatusCode);
        await service.Change(actor,"product",d.Product,1,null,null,default);Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(first.Url)).StatusCode);
        var logo=(await service.Change(actor,"logo",Guid.Empty,0,bytes,"logo",default))!;
        await db.Sellers.Where(s=>s.Id==d.Seller).ExecuteUpdateAsync(u=>u.SetProperty(s=>s.Status,ResourceStatus.Inactive));
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(logo.Url)).StatusCode);
        // Cleanup owned blob without changing seller activation rules.
        await scope.ServiceProvider.GetRequiredService<IImageStore>().Delete((await db.CatalogImages.SingleAsync(m=>m.Id==logo.Id)).StorageKey,default);
    }
    [Fact] public async Task First10_verification_mode_retains_empty_deals_and_blocks_new_schema_reads()
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();await First10Stock(d);await Campaign(d);
        f.Services.GetRequiredService<IConfiguration>()["Operations:ReadOnlyVerificationMode"]="true";
        Assert.Empty((await Read<PageResponse<DealCard>>(await client.GetAsync($"/api/v1/discovery/deals/new?postalCode={d.Postal}"))).Items);
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.GetAsync($"/api/v1/discovery/instant-products?postalCode={d.Postal}")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.GetAsync($"/api/v1/sellers?postalCode={d.Postal}")).StatusCode);
        var search=await Read<DiscoverySearch>(await client.GetAsync($"/api/v1/discovery/search?q=rice&postalCode={d.Postal}"));Assert.Null(search.InstantProducts);Assert.Null(search.Sellers);Assert.All(search.Products.Items,p=>Assert.False(p.Purchasable));
    }
    [Fact] public async Task First10_handoff_examples_are_serialized_from_real_isolated_responses()
    {
        var d=await Setup();using var f=d.Factory;using var client=f.CreateClient();await First10Stock(d);var campaign=await Campaign(d);
        await using(var scope=f.Services.CreateAsyncScope()) {
            var db=scope.ServiceProvider.GetRequiredService<MarketplaceDb>();
            await db.Locations.Where(l=>l.Id==d.Location).ExecuteUpdateAsync(u=>u.SetProperty(l=>l.AddressLine1,"Synthetic public pickup counter").SetProperty(l=>l.Area,"Synthetic locality").SetProperty(l=>l.City,"Synthetic city"));
            await db.Sellers.Where(s=>s.Id==d.Seller).ExecuteUpdateAsync(u=>u.SetProperty(s=>s.Description,"Synthetic public grocery storefront"));
        }
        var output=Path.Combine(DatabaseFixture.FindRepositoryRoot(),".local","first10-contracts");Directory.CreateDirectory(output);
        var routes=new Dictionary<string,string> {
            ["01-location"]=$"/api/v1/discovery/service-area?postalCode={d.Postal}",
            ["02-home"]=$"/api/v1/discovery/home?postalCode={d.Postal}",
            ["03-deals"]=$"/api/v1/discovery/deals/trending?postalCode={d.Postal}",
            ["04-deal-detail"]=$"/api/v1/group-buys/{campaign}/deal",
            ["05-buy-now"]=$"/api/v1/discovery/instant-products?postalCode={d.Postal}",
            ["06-categories"]="/api/v1/categories?pageSize=10",
            ["07-category"]=$"/api/v1/categories/rice/discovery?postalCode={d.Postal}",
            ["08-search"]=$"/api/v1/discovery/search?q=rice&postalCode={d.Postal}",
            ["08-suggestions"]=$"/api/v1/discovery/search/suggestions?q=ri&postalCode={d.Postal}",
            ["09-sellers"]=$"/api/v1/sellers?postalCode={d.Postal}",
            ["10-storefront"]=$"/api/v1/storefronts/{d.Seller}?postalCode={d.Postal}" };
        foreach(var entry in routes) {
            var response=await client.GetAsync(entry.Value);Assert.Equal(HttpStatusCode.OK,response.StatusCode);
            using var json=System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            await File.WriteAllTextAsync(Path.Combine(output,entry.Key+".json"),System.Text.Json.JsonSerializer.Serialize(json,new System.Text.Json.JsonSerializerOptions {WriteIndented=true}));
        }
        var types=new[]{typeof(DiscoveryLocation),typeof(DiscoveryCategory),typeof(DiscoveryHome),typeof(DealCard),typeof(GroupDealDetail),typeof(GroupDealSeller),typeof(GroupDealParticipation),typeof(GroupDealCancellation),
            typeof(GroupDealProgress),typeof(GroupDealTier),typeof(InstantProduct),typeof(CategoryResponse),typeof(CategoryDiscovery),typeof(DiscoverySearch),typeof(DiscoveryProduct),typeof(DemandCard),typeof(DemandHandoff),
            typeof(DiscoverySuggestions),typeof(DiscoverySuggestion),typeof(LocalSeller),typeof(PickupResponse),typeof(SellerStorefront),typeof(StorefrontProduct),typeof(StorefrontLocation),typeof(VariantResponse),typeof(ImageReference)};
        var schema=new System.Text.StringBuilder();var nullability=new System.Reflection.NullabilityInfoContext();
        foreach(var type in types) {
            schema.AppendLine("### "+type.Name).AppendLine().AppendLine("| JSON field | C# contract type | Nullable |").AppendLine("|---|---|---|");
            foreach(var property in type.GetProperties()) schema.AppendLine($"| {System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(property.Name)} | {TypeName(property.PropertyType)} | {(nullability.Create(property).ReadState==System.Reflection.NullabilityState.Nullable?"yes":"no")} |");
            schema.AppendLine();
        }
        foreach(var type in new[]{typeof(UnitOfMeasure),typeof(CampaignStatus),typeof(SellerTradeType),typeof(SellerType),typeof(VerificationStatus),typeof(GroupDealType),typeof(OrderFulfillmentMode)})
            schema.AppendLine($"- `{type.Name}`: "+string.Join(", ",Enum.GetNames(type).Select(x=>"`"+x+"`")));
        await File.WriteAllTextAsync(Path.Combine(output,"schema.md"),schema.ToString());
        Assert.Equal(11,routes.Count);
        static string TypeName(Type type)=>type.IsGenericType ? type.Name.Split('`')[0]+"&lt;"+string.Join(", ",type.GetGenericArguments().Select(TypeName))+"&gt;" : type.Name;
    }
}
