using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.Infrastructure;

public static class First10DevelopmentSeed
{
    public static async Task Run(IServiceProvider services)
    {
        var config=services.GetRequiredService<IConfiguration>();var env=services.GetRequiredService<IHostEnvironment>();
        await IsolatedDevelopmentSafety.Verify(config,env,config.GetConnectionString("Database")!,IsolatedDevelopmentSafety.Owner);
        var db=services.GetRequiredService<MarketplaceDb>();var market=services.GetRequiredService<Marketplace>();
        var users=services.GetRequiredService<UserManager<IdentityAccount>>();var discovery=services.GetRequiredService<IDiscovery>();
        var images=services.GetRequiredService<CatalogImageService>();
        if(services.GetRequiredService<IPaymentGateway>() is not SandboxPaymentGateway)throw new InvalidOperationException("Seed requires the database-backed sandbox gateway.");
        var password=config["LocalDevelopment:AccountPassword"]!;
        await db.Database.OpenConnectionAsync();await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(761029110)");
        try {
            async Task<Guid> Account(string local,string name,bool admin=false) {
                var email=local+"@first10.invalid";var existing=await users.FindByEmailAsync(email);if(existing!=null)return existing.Id;
                var a=new IdentityAccount {Id=Guid.NewGuid(),UserName=email,Email=email};
                if(!(await users.CreateAsync(a,password)).Succeeded)throw new InvalidOperationException("Development account policy failed.");
                db.UsersProfile.Add(new(){Id=a.Id,Email=email.ToUpperInvariant(),DisplayName="DEV SYNTHETIC "+name});await db.SaveChangesAsync();
                if(!(await users.AddToRoleAsync(a,"Customer")).Succeeded)throw new InvalidOperationException("Development role creation failed.");
                if(admin && !(await users.AddToRoleAsync(a,"Admin")).Succeeded)throw new InvalidOperationException("Development operator creation failed.");return a.Id;
            }
            var admin=new Actor(await Account("operator","internal seed operator",true),true,"first10-development-seed");
            var customer=new Actor(await Account("customer","customer"),false,"first10-development-seed");
            string[] names={"Rice","Wheat Flour","Toor Dal","Moong Dal","Sugar","Cooking Oil","Salt","Almonds","Cashews","Raisins","Apples","Bananas","Tomatoes","Onions","Potatoes","Milk","Tea","Soap","Detergent","Biscuits","Premium Rice","Whole Wheat Atta","Peanuts","Turmeric","Groundnut Oil"};
            decimal[] prices={450,260,145,125,48,160,24,210,240,90,180,65,42,38,32,62,240,45,120,35,550,500,180,220,195};
            decimal[] packages={5,5,1,1,1,1,1,.25m,.25m,.25m,1,1,1,1,1,1,.25m,1,1,1,5,10,1,1,1};
            int[] categories={2,1,3,3,5,4,5,6,6,6,6,6,6,6,6,6,6,6,6,6,2,1,6,6,4};
            var sellers=new List<Guid>();var products=new List<Guid>();var variants=new List<Guid>();var campaigns=new List<Guid>();
            var developmentRoot=config["LocalDevelopment:RootDirectory"]!;
            var assets=Path.Combine(developmentRoot,"assets");
            var files=Directory.GetFiles(assets,"*.png").Order(StringComparer.Ordinal).ToArray();
            if(files.Length<3)throw new InvalidOperationException("Prepare the local PNG assets before seeding.");
            async Task Image(Actor actor,string kind,Guid owner,int slot,int asset) {
                var exists=kind switch {"product"=>await db.CatalogImages.AnyAsync(m=>m.IsActive && m.ProductId==owner && m.SortOrder==slot),"category"=>await db.CatalogImages.AnyAsync(m=>m.IsActive && m.CategoryId==owner),_=>await db.CatalogImages.AnyAsync(m=>m.IsActive && m.SellerId==owner && m.Kind==kind)};
                if(!exists)await images.Change(actor,kind,kind is "logo" or "banner"?Guid.Empty:owner,slot,await File.ReadAllBytesAsync(files[asset%files.Length]),"Synthetic development sample asset",default);
            }
            // Use creation, inventory, tier configuration, submission and approval services.
            for(var i=0;i<7;i++) {
                var owner=await Account("seller"+i,"seller "+i);var actor=new Actor(owner,false,"first10-development-seed");var area=i is 3 or 4?"dev-test-west":"pune-central";var postal=area=="pune-central"?"411001":"411099";
                var seller=await db.Sellers.AsNoTracking().SingleOrDefaultAsync(s=>s.OwnerUserId==owner);
                if(seller==null) {
                    var response=await market.SaveSeller(actor,new("DEV SYNTHETIC "+(i<5?"Retail Store "+(i+1):i==5?"Unverified Store":"Wholesale Store"),SellerType.Grocery,
                        "Synthetic development marketplace; not a real business.","seller"+i+"@first10.invalid","0000000000","00000000000000",new("Synthetic pickup counter "+(i+1),null,"DEV "+area,"Synthetic test city","Synthetic test state",postal,null,null),i==6?SellerTradeType.Wholesaler:SellerTradeType.Retailer),true,default);
                    if(i<5)await market.ReviewSeller(admin,response.Id,true,new("Synthetic local approval"),default);
                    seller=await db.Sellers.AsNoTracking().SingleAsync(s=>s.Id==response.Id);
                }
                if(i>=5)continue;
                sellers.Add(seller.Id);var location=await db.Locations.Where(l=>l.SellerId==seller.Id && l.IsActive && l.IsPickupEnabled).Select(l=>l.Id).FirstAsync();
                await Image(actor,"logo",seller.Id,0,i);await Image(actor,"banner",seller.Id,0,8+i);
                for(var j=0;j<5;j++) {
                    var n=i*5+j;var slug="dev-first10-"+n;var p=await db.Products.AsNoTracking().SingleOrDefaultAsync(p=>p.SellerId==seller.Id && p.Slug==slug);
                    if(p==null) {
                        var unit=n is 5 or 15 or 24?UnitOfMeasure.Litre:n is 17 or 18 or 19?UnitOfMeasure.Pack:UnitOfMeasure.Kilogram;
                        var response=await market.SaveProduct(actor,null,new(CategorySeed.All[categories[n]].Id,"DEV "+names[n],slug,"Synthetic verification product: "+names[n]+". Sample imagery is illustrative.",ProductType.Physical,"DEV-FIRST10-"+n,packages[n]+" "+unit,unit,packages[n],"{}"),default);
                        p=await db.Products.AsNoTracking().SingleAsync(p=>p.Id==response.Id);
                        var v=response.Variants.Single().Id;await market.UpdateInventory(actor,v,new(j==3 && i is 1 or 4?0:120,0),default);
                        if(j<4)await market.SetInstantPrice(actor,v,prices[n],default);
                    }
                    products.Add(p.Id);var variant=await db.Variants.Where(v=>v.ProductId==p.Id && v.IsActive).Select(v=>v.Id).SingleAsync();variants.Add(variant);
                    if(j<4)await Image(actor,"product",p.Id,0,n);if(j==0)await Image(actor,"product",p.Id,1,n+1);
                    if(j<2) {
                        var title="DEV GROUP "+n+" "+names[n];var c=await CreateCampaign(actor,variant,location,title,prices[n],area,20,false);
                        campaigns.Add(c.Id);
                        if(c.ExpiresAtUtc>DateTimeOffset.UtcNow && n%3!=2) {
                            var key="dev-progress-"+c.Id.ToString("N");
                            var existing=await db.PaymentOrders.AsNoTracking().SingleOrDefaultAsync(o=>o.CampaignId==c.Id && o.CustomerId==customer.UserId && o.IdempotencyKey==key);
                            if(existing==null || existing.CapturedAtUtc==null) {var order=await market.Join(customer,new(c.Id,n==0?6:2,key,OrderFulfillmentMode.SellerPickup,null),default);await market.SandboxPay(customer,order.Id,true,default);}
                        }
                    }
                }
            }
            async Task<CampaignResponse> CreateCampaign(Actor seller,Guid variant,Guid location,string title,decimal price,string area,decimal target,bool expire) {
                var old=await db.Campaigns.AsNoTracking().Where(c=>c.ProductVariantId==variant && c.Title==title).OrderByDescending(c=>c.CreatedAt).FirstOrDefaultAsync();
                if(old!=null && (!config.GetValue<bool>("LocalDevelopment:RefreshCampaigns") || old.ExpiresAtUtc>DateTimeOffset.UtcNow || expire || title.Contains("TARGET",StringComparison.Ordinal)))return await market.Campaign(old.Id,default);
                if(old!=null && old.FinalizedAtUtc==null && old.Status is CampaignStatus.Open or CampaignStatus.MinimumReached)await market.Finalize(admin,old.Id,default);
                var now=DateTimeOffset.UtcNow;
                var c=await market.SaveCampaign(seller,null,new(variant,location,title,"Synthetic isolated fixture; no real sale.",price,decimal.Round(price*.9m,2),target,1,Math.Min(8,target),now.AddHours(-1),expire?now.AddSeconds(10):now.AddDays(7+campaigns.Count%4)),default);
                var thresholds=target==8?new[]{4m,8m}:new[]{5m,10m,20m};
                await market.ConfigureTiers(seller,c.Id,new(area,thresholds.Select((q,k)=>new PriceTierRequest(q,decimal.Round(price*(.9m-.1m*k),2))).ToArray(),null),default);
                await market.Submit(seller,c.Id,default);await market.ReviewCampaign(admin,c.Id,true,new("Synthetic local approval"),default);return await market.Campaign(c.Id,default);
            }
            var negativeSeller=await db.Sellers.AsNoTracking().SingleAsync(s=>s.Id==sellers[1]);
            var negativeLocation=await db.Locations.Where(l=>l.SellerId==negativeSeller.Id && l.IsActive).Select(l=>l.Id).FirstAsync();
            try {await market.SaveCampaign(new(negativeSeller.OwnerUserId,false,"first10-stock-negative"),null,new(variants[8],negativeLocation,"DEV rejected insufficient stock", "Synthetic negative validation",240,200,10,1,5,DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddDays(1)),default);throw new InvalidOperationException("Insufficient-stock campaign was unexpectedly accepted.");}
            catch(BusinessException ex) when(ex.StatusCode==409) { }
            try {PngImage.Validate([1,2,3]);throw new InvalidOperationException("Invalid PNG was unexpectedly accepted.");} catch(BusinessException ex) when(ex.StatusCode==400) { }
            var firstSeller=await db.Sellers.AsNoTracking().SingleAsync(s=>s.Id==sellers[0]);var firstActor=new Actor(firstSeller.OwnerUserId,false,"first10-development-seed");var firstLocation=await db.Locations.Where(l=>l.SellerId==firstSeller.Id && l.IsActive).Select(l=>l.Id).FirstAsync();
            var full=await CreateCampaign(firstActor,variants[4],firstLocation,"DEV TARGET completed group",48,"pune-central",8,false);
            if(!(await db.Campaigns.SingleAsync(c=>c.Id==full.Id)).FinalizedAtUtc.HasValue) {var o=await market.Join(customer,new(full.Id,8,"dev-full-"+full.Id.ToString("N"),OrderFulfillmentMode.SellerPickup,null),default);await market.SandboxPay(customer,o.Id,true,default);await market.Finalize(admin,full.Id,default);}
            var expired=await CreateCampaign(firstActor,variants[3],firstLocation,"DEV EXPIRED closed group",125,"pune-central",20,true);
            var expiredEntity=await db.Campaigns.SingleAsync(c=>c.Id==expired.Id);if(expiredEntity.FinalizedAtUtc==null) {var delay=expiredEntity.ExpiresAtUtc-DateTimeOffset.UtcNow+TimeSpan.FromMilliseconds(200);if(delay>TimeSpan.Zero)await Task.Delay(delay);await market.Finalize(admin,expired.Id,default);}
            foreach(var category in CategorySeed.All.Where(c=>c.IsActive))await Image(admin,"category",category.Id,0,category.SortOrder);
            foreach(var area in new[]{"pune-central","dev-test-west"})foreach(var title in new[]{"DEV Fresh grocery bundle","DEV Bulk weekly essentials","DEV Seasonal fruit basket"}) {
                if(!await db.DiscoveryDemands.AnyAsync(d=>d.Title==title && d.ServiceArea==area))await discovery.CreateDemand(customer,new(title,area,CategorySeed.All[6].Id,DemandType.Product,Quantity:2,Unit:"pack"),default);
            }
            var manifest=new {synthetic=true,sellers,products,variants,campaigns,closedCampaigns=new[]{full.Id,expired.Id},customerEmail="customer@first10.invalid",categories=CategorySeed.All.Where(c=>c.IsActive).Select(c=>c.Slug),
                counts=new {retailSellers=sellers.Count,totalSellers=await db.Sellers.CountAsync(),products=products.Count,instantOffers=await db.Variants.CountAsync(v=>v.InstantUnitPrice!=null),campaigns=await db.Campaigns.CountAsync(),demands=await db.DiscoveryDemands.CountAsync(),images=await db.CatalogImages.CountAsync(m=>m.IsActive)},
                excludedSellers=await db.Sellers.Where(s=>s.VerificationStatus!=VerificationStatus.Approved || s.TradeType!=SellerTradeType.Retailer).Select(s=>s.Id).ToListAsync(),
                checks=new {insufficientStockRejected=true,invalidImageRejected=true},
                media=await db.CatalogImages.Where(m=>m.IsActive).Select(m=>new {m.Id,m.Kind,m.ProductId,m.SellerId,m.CategoryId}).ToListAsync()};
            await File.WriteAllTextAsync(Path.Combine(developmentRoot,"manifest.json"),JsonSerializer.Serialize(manifest,new JsonSerializerOptions {WriteIndented=true}));
            Console.WriteLine("Idempotent synthetic marketplace seed completed; public identifiers saved to the development manifest.");
        } finally {await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(761029110)");await db.Database.CloseConnectionAsync();}
    }
}
