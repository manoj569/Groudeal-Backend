$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot;$dev=Join-Path $root '.local/first10-dev';$output=Join-Path $dev 'verification'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$checks=New-Object System.Collections.Generic.List[object]
function Check([string]$Name,[bool]$Condition,[string]$Detail='') {
    $checks.Add([pscustomobject]@{name=$Name;passed=$Condition;detail=$Detail})
    if(-not $Condition){throw "Verification failed: $Name"}
}
function Get([string]$Name,[string]$Route,[int]$Expected=200) {
    $status=0;$body=''
    try{$r=Invoke-WebRequest ('http://127.0.0.1:5028'+$Route) -UseBasicParsing -TimeoutSec 20;$status=[int]$r.StatusCode;$body=$r.Content}
    catch{if($_.Exception.Response){$status=[int]$_.Exception.Response.StatusCode;$body=$_.ErrorDetails.Message}else{throw}}
    Check ($Name+' HTTP status') ($status -eq $Expected) ("GET $Route -> $status")
    if($body){$body | Set-Content -LiteralPath (Join-Path $output ($Name+'.json'));return ($body | ConvertFrom-Json)}
    return $null
}
function SameItems($A,$B) {return (@($A) -join '|') -eq (@($B) -join '|')}
try {
    $health=Get '00-health' '/health/development';Check 'isolated identity and disabled execution' ($health.database -eq 'groudeal_first10_dev' -and $health.role -eq 'gd_first10_runtime' -and $health.pendingMigrations -eq 0 -and !$health.workersEnabled -and !$health.checkoutEnabled)
    $m=Get-Content (Join-Path $dev 'manifest.json') -Raw | ConvertFrom-Json
    $primary=Get '01-primary' '/api/v1/discovery/service-area?postalCode=411001';Check 'primary supported' ($primary.supported -and $primary.serviceArea -eq 'pune-central')
    $secondary=Get '01-secondary' '/api/v1/discovery/service-area?postalCode=411099';Check 'secondary supported' ($secondary.supported -and $secondary.serviceArea -eq 'dev-test-west')
    $selection=Get '01-selection' '/api/v1/discovery/service-area';Check 'explicit location selection' ($selection.state -eq 'selection_required')
    $unsupported=Get '01-unsupported' '/api/v1/discovery/service-area?postalCode=999999';Check 'unsupported PIN' (!$unsupported.supported -and $unsupported.state -eq 'unsupported')
    $null=Get '01-invalid' '/api/v1/discovery/service-area?postalCode=abc' 400
    $developmentHome=Get '02-home' '/api/v1/discovery/home?postalCode=411001';Check 'populated home sections' ($developmentHome.categories.Count -gt 0 -and $developmentHome.trendingDeals.Count -gt 0 -and $developmentHome.nearYou.Count -gt 0 -and $developmentHome.newDeals.Count -gt 0 -and $developmentHome.popularDemands.Count -gt 0)
    foreach($sort in @('trending','near-you','new')) {
        $deals=Get ('03-'+$sort) ("/api/v1/discovery/deals/$($sort)?postalCode=411001&pageSize=100")
        Check ('populated '+$sort) ($deals.total -ge 6 -and $deals.items.Count -ge 6)
        foreach($deal in $deals.items) {Check ('valid group price '+$deal.id) ($deal.effectiveUnitPrice -gt 0 -and $deal.referenceUnitPrice -ge $deal.effectiveUnitPrice -and $deal.availableQuantity -gt 0 -and $deal.committedQuantity -eq 20 -and $deal.serviceArea -eq 'pune-central' -and $deal.tiers.Count -ge 2)}
    }
    $trending=Get '03-progress' '/api/v1/discovery/deals/trending?postalCode=411001';Check 'real sandbox-backed partial progress' (@($trending.items | Where-Object {$_.paidQuantity -gt 0 -and $_.paidQuantity -lt $_.targetQuantity}).Count -gt 0)
    $detail=Get '04-detail' ("/api/v1/group-buys/"+$trending.items[0].id+'/deal');Check 'detail tiers quantities and gallery' ($detail.tiers.Count -ge 2 -and $detail.images.Count -ge 1 -and $detail.minimumQuantity -gt 0 -and $detail.maximumQuantity -le $detail.capacity -and $detail.seller.verified -and $detail.sellerId -and $detail.variantId)
    foreach($id in $m.closedCampaigns){$closed=Get ('04-closed-'+$id) ("/api/v1/group-buys/$id/deal");Check ('closed group blocks joining '+$id) (!$closed.canJoin -and $closed.status -in @('Successful','Failed'))}
    $offers=Get '05-offers' '/api/v1/discovery/instant-products?postalCode=411001&pageSize=100';Check 'populated instant offers' ($offers.total -eq 12 -and $offers.items.Count -eq 12)
    Check 'out of stock explicit' (@($offers.items | Where-Object {!$_.inStock -and !$_.instantPurchaseEligible -and $_.availableQuantity -eq 0}).Count -ge 1)
    Check 'instant checkout stays disabled' (@($offers.items | Where-Object {$_.checkoutEnabled}).Count -eq 0)
    $offer=Get '05-authoritative-stock' ("/api/v1/variants/"+$offers.items[0].variantId+'/instant-offer');Check 'shared stock matches authoritative offer' ($offer.availableQuantity -eq $offers.items[0].availableQuantity -and $offer.unitPrice -eq $offers.items[0].unitPrice)
    $page1=Get '05-page1' '/api/v1/discovery/instant-products?postalCode=411001&page=1&pageSize=5';$page2=Get '05-page2' '/api/v1/discovery/instant-products?postalCode=411001&page=2&pageSize=5'
    Check 'server pagination' ($page1.total -eq $page2.total -and $page1.items.Count -eq 5 -and $page2.items.Count -eq 5 -and @($page2.items | Where-Object {$page1.items.variantId -contains $_.variantId}).Count -eq 0)
    $priced=Get '05-price' '/api/v1/discovery/instant-products?postalCode=411001&minPrice=40&maxPrice=150&sort=price-asc&pageSize=100'
    Check 'price filtering and sorting' ($priced.items.Count -gt 0 -and @($priced.items | Where-Object {$_.unitPrice -lt 40 -or $_.unitPrice -gt 150}).Count -eq 0 -and (SameItems $priced.items.unitPrice @($priced.items.unitPrice | Sort-Object)))
    $stock=Get '05-in-stock' '/api/v1/discovery/instant-products?postalCode=411001&inStockOnly=true&pageSize=100';Check 'stock filtering' ($stock.total -lt $offers.total -and @($stock.items | Where-Object {!$_.inStock}).Count -eq 0)
    $otherOffers=Get '05-location-switch' '/api/v1/discovery/instant-products?postalCode=411099&pageSize=100';Check 'location isolation' ($otherOffers.total -eq 8 -and @($otherOffers.items | Where-Object {$offers.items.variantId -contains $_.variantId}).Count -eq 0)
    $empty=Get '05-unsupported' '/api/v1/discovery/instant-products?postalCode=999999';Check 'unsupported location empty' ($empty.total -eq 0)
    $null=Get '05-invalid-range' '/api/v1/discovery/instant-products?postalCode=411001&minPrice=200&maxPrice=10' 400
    $null=Get '05-invalid-page' '/api/v1/discovery/instant-products?postalCode=411001&page=0' 400
    $cats=Get '06-categories' '/api/v1/categories?pageSize=100';Check 'actual category hierarchy and images' ($cats.total -eq 7 -and @($cats.items | Where-Object {$_.parentCategoryId}).Count -eq 6 -and @($cats.items | Where-Object {$_.imageUrl}).Count -eq 7)
    $cat=Get '06-category-slug' '/api/v1/categories/rice';Check 'real slug navigation' ($cat.slug -eq 'rice' -and $cat.isActive)
    $null=Get '06-inactive-category' '/api/v1/categories/electronics' 404
    $category=Get '07-category-products' '/api/v1/categories/rice/discovery?postalCode=411001';Check 'category commerce populated and scoped' ($category.deals.total -gt 0 -and $category.instantProducts.total -gt 0 -and @($category.instantProducts.items | Where-Object {$_.categoryId -ne $cat.id}).Count -eq 0)
    $tree=Get '07-parent' '/api/v1/categories/grocery/discovery?postalCode=411001';Check 'subcategory discovery' ($tree.subcategories.Count -ge 3)
    $search=Get '08-search' '/api/v1/discovery/search?q=rice&postalCode=411001';Check 'real cross-source search' (!$search.noResults -and $search.products.total -gt 0 -and $search.deals.total -gt 0 -and $search.instantProducts.total -gt 0)
    $suggest=Get '08-suggestions' '/api/v1/discovery/search/suggestions?q=ri&postalCode=411001&limit=8';Check 'bounded suggestions' ($suggest.items.Count -gt 0 -and $suggest.items.Count -le 8)
    $none=Get '08-empty' '/api/v1/discovery/search?q=zzznomatchdev&postalCode=411001';Check 'empty search never creates demand' ($none.noResults -and $none.createDemand.requiresAuthentication -and !$none.createDemand.createsAutomatically)
    $shops=Get '09-sellers' '/api/v1/sellers?postalCode=411001&pageSize=100&sort=name';Check 'eligible primary retailers' ($shops.total -eq 3 -and @($shops.items | Where-Object {$_.tradeType -ne 'Retailer' -or $_.verificationStatus -ne 'Approved'}).Count -eq 0)
    $west=Get '09-location-switch' '/api/v1/sellers?postalCode=411099&pageSize=100';Check 'seller location isolation' ($west.total -eq 2 -and @($west.items | Where-Object {$shops.items.id -contains $_.id}).Count -eq 0)
    $json=$shops | ConvertTo-Json -Depth 15;Check 'public seller data minimization' ($json -notmatch 'ownerUserId|contactPhone|contactEmail|fssaiRegistrationNumber|bankAccount')
    foreach($name in @('Unverified','Wholesale')){$hidden=Get ('09-excluded-'+$name) ("/api/v1/sellers?postalCode=411001&search=$name");Check ('excluded '+$name) ($hidden.total -eq 0)}
    foreach($excludedId in $m.excludedSellers){$null=Get ("09-hidden-store-"+$excludedId) ("/api/v1/storefronts/$($excludedId)?postalCode=411001") 404}
    $sellerId=$m.sellers[0];$shop=Get '10-storefront' ("/api/v1/storefronts/$($sellerId)?postalCode=411001&pageSize=100")
    Check 'populated real storefront' ($shop.sellerId -eq $sellerId -and $shop.products.total -eq 5 -and $shop.instantProducts.total -eq 4 -and $shop.deals.total -eq 2 -and $shop.logoUrl -and $shop.bannerUrl)
    Check 'seller product isolation' (@($shop.instantProducts.items | Where-Object {$_.sellerId -ne $sellerId}).Count -eq 0)
    Check 'missing image remains null' (@($shop.products.items | Where-Object {!$_.imageUrl}).Count -gt 0)
    $filtered=Get '10-filtered' ("/api/v1/storefronts/$($sellerId)?postalCode=411001&search=rice");Check 'storefront search' ($filtered.products.total -eq 1 -and $filtered.instantProducts.total -eq 1)
    $null=Get '10-wrong-location' ("/api/v1/storefronts/$($sellerId)?postalCode=411099") 404
    $null=Get '10-missing' '/api/v1/storefronts/aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa?postalCode=411001' 404
    foreach($url in @($detail.images[0].url,$shop.logoUrl,$shop.bannerUrl,$cat.imageUrl)) {
        $r=Invoke-WebRequest ('http://127.0.0.1:5028'+$url) -UseBasicParsing -TimeoutSec 15
        Check ('public PNG '+$url) ($r.StatusCode -eq 200 -and $r.Headers['Content-Type'] -match 'image/png' -and $r.RawContentLength -gt 70)
    }
    $null=Get '11-missing-media' '/api/v1/media/aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa' 404
    # Legacy dev login only; neither password nor returned token is written to evidence.
    $cfg=Get-Content (Join-Path $dev 'settings.json') -Raw | ConvertFrom-Json
    $auth=Invoke-RestMethod 'http://127.0.0.1:5028/api/v1/auth/login' -Method Post -ContentType 'application/json' -Body (@{email='customer@first10.invalid';password=$cfg.LocalDevelopment.AccountPassword} | ConvertTo-Json) -TimeoutSec 20
    Check 'development customer login' ([bool]$auth.accessToken)
    $blocked=0;try{Invoke-WebRequest 'http://127.0.0.1:5028/api/v1/instant-orders' -UseBasicParsing -Method Post -ContentType 'application/json' -Headers @{Authorization=('Bearer '+$auth.accessToken)} -Body '{}' -TimeoutSec 15 | Out-Null}catch{$blocked=[int]$_.Exception.Response.StatusCode}
    Check 'authenticated purchase execution blocked' ($blocked -eq 503)
    $auth=$null;$cfg=$null
    'All populated real-HTTP development checks passed.'
} finally {
    $checks | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $output 'checks.json')
    "Passed: $(@($checks | Where-Object {$_.passed}).Count); Failed: $(@($checks | Where-Object {!$_.passed}).Count)" | Set-Content -LiteralPath (Join-Path $output 'summary.txt')
    Get-Content (Join-Path $output 'summary.txt')
}
