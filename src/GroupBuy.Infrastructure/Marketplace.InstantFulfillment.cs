using System.Security.Cryptography;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GroupBuy.Infrastructure;

public sealed partial class Marketplace
{
    public async Task<PageResponse<InstantOrderResponse>> SellerInstantOrders(Actor actor, PageRequest page, CancellationToken ct)
    {
        Page(page);
        var seller = await OwnedSeller(actor, ct);
        Require(OperationalSeller(seller), "Approved seller required.", 403);
        var query = db.InstantOrders.AsNoTracking().Where(o => o.SellerId == seller.Id && o.SourceKind == DirectOrderSource.InstantBuy);
        var orders = await query.OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        return new(await InstantDisplays(orders, ct), page.Page, page.PageSize, await query.CountAsync(ct));
    }
    private async Task<(InstantOrder Order, Seller Seller)> LockInstantPickup(Actor actor, Guid id, bool customer, CancellationToken ct)
    {
        var sellerId = await (from o in db.InstantOrders join s in db.Sellers on o.SellerId equals s.Id
            where o.Id == id && (customer ? o.CustomerId == actor.UserId : s.OwnerUserId == actor.UserId)
            select (Guid?)o.SellerId).SingleOrDefaultAsync(ct) ?? throw Missing();
        var seller = await LockSeller(sellerId, ct);
        var order = await db.InstantOrders.SingleAsync(o => o.Id == id, ct);
        await db.Entry(order).ReloadAsync(ct);
        Require(OperationalSeller(seller) && await db.UsersProfile.AnyAsync(u => u.Id == seller.OwnerUserId && u.Status == AccountStatus.Active, ct), "Seller unavailable.");
        Require(await db.UsersProfile.AnyAsync(u => u.Id == order.CustomerId && u.Status == AccountStatus.Active, ct), "Customer unavailable.");
        Require(order.PaidAtUtc != null && order.Status is InstantOrderStatus.Paid or InstantOrderStatus.ReadyForPickup,
            "Order is not eligible for pickup.");
        Require(!await (from r in db.PhonePeRefundLinks join p in db.PhonePePaymentLinks on r.PhonePePaymentLinkId equals p.Id
            where p.InstantOrderId == id select r.Id).AnyAsync(ct), "Refund review prevents pickup.");
        return (order, seller);
    }

    public async Task<InstantOrderResponse> ReadyInstantPickup(Actor actor, Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var (o, _) = await LockInstantPickup(actor, id, false, ct);
        if (o.Status == InstantOrderStatus.Paid)
        {
            o.Status = InstantOrderStatus.ReadyForPickup;
            o.ReadyAtUtc = o.UpdatedAt = clock.GetUtcNow();
            Notify(o.CustomerId, NotificationType.InstantPickupReady, o.Id);
            Audit(actor, "InstantPickupReady", o);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return InstantDto(o);
    }

    public async Task<FulfillmentPass> IssueInstantPickupPass(Actor actor, Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var (o, _) = await LockInstantPickup(actor, id, true, ct);
        var now = clock.GetUtcNow();
        Require(o.Status == InstantOrderStatus.ReadyForPickup, "Order is not ready for pickup.");
        Require(o.PickupLockedUntilUtc == null || o.PickupLockedUntilUtc <= now, "Pass verification is locked.", 429);
        Require(o.PickupIssuedAtUtc == null || o.PickupIssuedAtUtc <= now.AddMinutes(-1), "Wait before regenerating the pass.", 429);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(System.Globalization.CultureInfo.InvariantCulture);
        o.PickupCodeVersion++;
        o.PickupTokenHash = Digest(token);
        o.PickupCodeHash = InstantPassHash(o, code);
        o.PickupIssuedAtUtc = now;
        o.PickupExpiresAtUtc = now.AddMinutes(10);
        // Regeneration preserves failed attempts and lockout, as in group fulfillment.
        Audit(actor, "InstantPickupPassIssued", o);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(token, code, o.PickupExpiresAtUtc.Value, o.PickupCodeVersion);
    }

    private string InstantPassHash(InstantOrder o, string secret) =>
        PassHash(o.Id, o.PickupCodeVersion, secret, "Groudeal.InstantPickupPass.Key.v1");

    public async Task<InstantOrderResponse> RedeemInstantPickup(Actor actor, Guid id, SecretRequest request, CancellationToken ct)
    {
        Require(request.Secret is { Length: >= 6 and <= 64 }, "Invalid pass.", 400);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var (o, _) = await LockInstantPickup(actor, id, false, ct);
        var now = clock.GetUtcNow();
        Require(o.Status == InstantOrderStatus.ReadyForPickup, "Order is not ready for pickup.");
        Require(o.PickupLockedUntilUtc == null || o.PickupLockedUntilUtc <= now, "Pass verification is locked.", 429);
        if (o.PickupLockedUntilUtc <= now) { o.PickupFailedAttempts = 0; o.PickupLockedUntilUtc = null; }
        var token = request.Secret.Length == 64 && request.Secret.All(Uri.IsHexDigit);
        var code = request.Secret.Length == 6 && request.Secret.All(char.IsAsciiDigit);
        var expected = token ? o.PickupTokenHash : o.PickupCodeHash;
        var actual = token ? Digest(request.Secret) : InstantPassHash(o, request.Secret);
        var valid = (token || code) && o.PickupExpiresAtUtc > now && expected != null &&
            CryptographicOperations.FixedTimeEquals(Convert.FromHexString(expected), Convert.FromHexString(actual));
        if (!valid)
        {
            o.PickupFailedAttempts++;
            if (o.PickupFailedAttempts >= 5) o.PickupLockedUntilUtc = now.AddMinutes(15);
            Audit(actor, "InstantPickupPassRejected", o);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            throw new BusinessException(400, "invalid_pass", "Invalid or expired pass.");
        }
        var stock = await db.Inventories.SingleOrDefaultAsync(i => i.ProductVariantId == o.ProductVariantId, ct) ?? throw Missing();
        await db.Entry(stock).ReloadAsync(ct);
        Require(stock.AvailableQuantity >= o.Quantity, "Inventory is unavailable.");
        stock.AvailableQuantity -= o.Quantity;
        await MvpInventoryContext(actor,"InstantFulfillment",o.Id,ct);
        stock.Version++;
        stock.UpdatedAt = now;
        o.Status = InstantOrderStatus.Completed;
        o.CompletedAtUtc = o.UpdatedAt = now;
        o.PickupTokenHash = o.PickupCodeHash = null;
        o.PickupExpiresAtUtc = null;
        o.PickupCodeVersion++;
        Notify(o.CustomerId, NotificationType.InstantPickupCompleted, o.Id);
        Audit(actor, "InstantPickupCompleted", o);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return InstantDto(o);
    }

    public async Task<InstantPaymentStatus> InstantPayment(Actor actor, Guid id, CancellationToken ct)
    {
        var o = await GetInstantOrder(actor, id, ct);
        var link = await db.PhonePePaymentLinks.AsNoTracking().SingleOrDefaultAsync(p => p.InstantOrderId == id, ct);
        // Existing initiation retries never create another order or blindly repeat an ambiguous payment.
        var retry = o.Status == InstantOrderStatus.PendingPayment && o.PaidAtUtc == null &&
            config.GetValue<bool>("Commerce:InstantCheckoutEnabled") && config.GetValue<bool>("PhonePe:Enabled") &&
            config.GetValue<bool>("PhonePe:CheckoutEnabled") &&
            (link == null || link.CheckoutState == PhonePeCheckoutState.NotStarted);
        return new(o.Id, o.Status, o.PaidAtUtc, o.TotalAmount, o.Currency, o.ExpiresAtUtc,
            link == null ? null : "PhonePe", link?.ProviderOrderId, link?.CheckoutState, retry);
    }

    public async Task<IReadOnlyList<InstantRefundResponse>> InstantRefunds(Actor actor, Guid id, CancellationToken ct)
    {
        _ = await GetInstantOrder(actor, id, ct);
        return await (from r in db.PhonePeRefundLinks.AsNoTracking()
            join p in db.PhonePePaymentLinks on r.PhonePePaymentLinkId equals p.Id
            where p.InstantOrderId == id orderby r.CreatedAtUtc, r.Id
            select new InstantRefundResponse(r.Id, r.AmountMinor, r.Status, r.CreatedAtUtc, r.CompletedAtUtc)).ToListAsync(ct);
    }
}
