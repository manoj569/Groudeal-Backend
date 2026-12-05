using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GroupBuy.Infrastructure;

public sealed class CustomerProfileService(MarketplaceDb db, TimeProvider clock,
    IDataProtectionProvider protection, CustomerAuthenticationService authentication) : ICustomerProfile
{
    private static BusinessException Missing() => new(404, "not_found", "Resource not found.");
    private static BusinessException Invalid(string message) => new(400, "invalid_request", message);
    private IDataProtector Protector(Guid customerId) => protection.CreateProtector("Groudeal.CustomerAddress.v1", customerId.ToString("N"));
    private IQueryable<CustomerAddress> Owned(Actor actor) => db.CustomerAddresses.Where(x => x.CustomerId == actor.UserId);
    private IQueryable<SupportTicket> Tickets(Actor actor) => db.SupportTickets.Where(x => x.CustomerId == actor.UserId);
    private async Task EnsureCustomer(Actor actor, CancellationToken ct)
    {
        if (actor.IsAdmin || !await db.UsersProfile.AnyAsync(x => x.Id == actor.UserId && x.Status == AccountStatus.Active, ct))
            throw new BusinessException(403, "forbidden", "Active customer required.");
    }
    private async Task Lock(Actor actor, CancellationToken ct)
    {
        // Serialize address mutations for this customer across API instances.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({"customer-address:" + actor.UserId.ToString("N")}, 0))", ct);
    }
    private CustomerAddressResponse Response(CustomerAddress a) => new(a.Id, a.Label, a.CustomLabel, a.IsDefault,
        JsonSerializer.Deserialize<DeliveryAddress>(Protector(a.CustomerId).Unprotect(a.AddressCiphertext))
            ?? throw new InvalidOperationException("Invalid protected address."), a.CreatedAt, a.UpdatedAt);
    private static SupportTicketResponse Response(SupportTicket t) => new(t.Id, t.Category, t.Subject, t.Message, t.Status, t.CreatedAt, t.UpdatedAt, t.ResolvedAtUtc) { OrderId = t.OrderId, OrderSource = t.OrderSource };
    private static string Required(string? value, int max, string field)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > max) throw Invalid($"{field} must contain 1–{max} characters.");
        return text;
    }
    private void Apply(CustomerAddress a, CustomerAddressRequest request)
    {
        if (!Enum.IsDefined(request.Label) || request.Address is null) throw Invalid("Valid address and label required.");
        a.Label = request.Label;
        a.CustomLabel = request.Label == CustomerAddressLabel.Other ? Required(request.CustomLabel, 40, "Custom label") : null;
        var d = request.Address;
        var landmark = d.Landmark?.Trim();
        if (landmark?.Length > 200) throw Invalid("Landmark is too long.");
        var normalized = new DeliveryAddress(Required(d.Recipient, 100, "Recipient"), Required(d.Phone, 30, "Phone"),
            Required(d.Address, 500, "Address"), landmark, Required(d.ServiceArea, 100, "Service area"), Required(d.PostalCode, 20, "Postal code"));
        a.AddressCiphertext = Protector(a.CustomerId).Protect(JsonSerializer.Serialize(normalized));
        a.UpdatedAt = clock.GetUtcNow();
    }
    private async Task ClearDefault(Actor actor, Guid except, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await Owned(actor).Where(x => x.Id != except && x.IsDefault).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false).SetProperty(x => x.UpdatedAt, now), ct);
    }
    public async Task<CustomerAccountOverview> Overview(Actor actor, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        var p = await authentication.Me(actor.UserId, ct);
        var seller = await db.Sellers.AsNoTracking().SingleOrDefaultAsync(x => x.OwnerUserId == actor.UserId, ct);
        return new(p.DisplayName, p.ProfileCompleted, p.EmailVerified, p.PhoneVerified,
            await Owned(actor).CountAsync(ct), await Owned(actor).Where(x => x.IsDefault).Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct),
            await db.Notifications.CountAsync(x => x.RecipientUserId == actor.UserId && x.ReadAtUtc == null, ct),
            await db.PaymentOrders.CountAsync(x => x.CustomerId == actor.UserId, ct),
            await db.DiscoveryDemands.CountAsync(x => x.CreatedBy == actor.UserId, ct),
            new(seller != null, seller?.Id, seller?.VerificationStatus, seller?.Status));
    }
    public async Task<IReadOnlyList<CustomerAddressResponse>> Addresses(Actor actor, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        return (await Owned(actor).AsNoTracking().OrderByDescending(x => x.IsDefault).ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id).ToListAsync(ct)).Select(Response).ToList();
    }
    public async Task<CustomerAddressResponse> Address(Actor actor, Guid id, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        return Response(await Owned(actor).AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing());
    }
    public async Task<CustomerAddressResponse> CreateAddress(Actor actor, CustomerAddressRequest request, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await Lock(actor, ct);
        var count = await Owned(actor).CountAsync(ct);
        if (count >= 20) throw Invalid("Maximum 20 saved addresses.");
        var a = new CustomerAddress { CustomerId = actor.UserId, CreatedAt = clock.GetUtcNow(), IsDefault = request.IsDefault || count == 0 };
        Apply(a, request);
        if (a.IsDefault) await ClearDefault(actor, a.Id, ct);
        db.CustomerAddresses.Add(a);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Response(a);
    }
    public async Task<CustomerAddressResponse> UpdateAddress(Actor actor, Guid id, CustomerAddressRequest request, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await Lock(actor, ct);
        var a = await Owned(actor).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        Apply(a, request);
        if (request.IsDefault) { await ClearDefault(actor, id, ct); a.IsDefault = true; }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Response(a);
    }
    public async Task<CustomerAddressResponse> SetDefaultAddress(Actor actor, Guid id, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await Lock(actor, ct);
        var a = await Owned(actor).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        await ClearDefault(actor, id, ct);
        a.IsDefault = true; a.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Response(a);
    }
    public async Task DeleteAddress(Actor actor, Guid id, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await Lock(actor, ct);
        var a = await Owned(actor).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        db.CustomerAddresses.Remove(a);
        await db.SaveChangesAsync(ct);
        if (a.IsDefault)
        {
            var next = await Owned(actor).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).FirstOrDefaultAsync(ct);
            if (next != null) { next.IsDefault = true; next.UpdatedAt = clock.GetUtcNow(); await db.SaveChangesAsync(ct); }
        }
        await tx.CommitAsync(ct);
    }
    public async Task<PageResponse<SupportTicketResponse>> SupportTickets(Actor actor, PageRequest page, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        Validate.With(page, new PageValidator());
        var query = Tickets(actor).AsNoTracking();
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(page.Offset).Take(page.PageSize).ToListAsync(ct);
        return new(items.Select(Response).ToList(), page.Page, page.PageSize, total);
    }
    public async Task<SupportTicketResponse> SupportTicket(Actor actor, Guid id, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        return Response(await Tickets(actor).AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing());
    }
    public async Task<SupportTicketResponse> CreateSupportTicket(Actor actor, CreateSupportTicketRequest request, CancellationToken ct)
    {
        await EnsureCustomer(actor, ct);
        var now = clock.GetUtcNow();
        var t = new SupportTicket { CustomerId = actor.UserId, Category = Required(request.Category, 50, "Category"),
            Subject = Required(request.Subject, 120, "Subject"), Message = Required(request.Message, 2000, "Message"), CreatedAt = now, UpdatedAt = now };
        db.SupportTickets.Add(t);
        await db.SaveChangesAsync(ct);
        return Response(t);
    }
}
