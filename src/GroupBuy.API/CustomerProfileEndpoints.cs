using System.Security.Claims;
using GroupBuy.Application;

namespace GroupBuy.API;

public static class CustomerProfileEndpoints
{
    private static Actor Actor(HttpContext c) => new(Guid.Parse(c.User.FindFirstValue("sub")!), c.User.IsInRole("Admin"), c.TraceIdentifier);
    public static void MapCustomerProfile(this WebApplication app)
    {
        var me = app.MapGroup("/api/v1/me").WithTags("Customer account").RequireAuthorization("Customer").RequireRateLimiting("customer-auth");
        me.MapGet("/overview", (HttpContext c, ICustomerProfile s, CancellationToken ct) => s.Overview(Actor(c), ct));
        me.MapGet("/addresses", (HttpContext c, ICustomerProfile s, CancellationToken ct) => s.Addresses(Actor(c), ct));
        me.MapGet("/addresses/{id:guid}", (Guid id, HttpContext c, ICustomerProfile s, CancellationToken ct) => s.Address(Actor(c), id, ct));
        me.MapPost("/addresses", async (CustomerAddressRequest r, HttpContext c, ICustomerProfile s, CancellationToken ct) =>
        { var result = await s.CreateAddress(Actor(c), r, ct); return Results.Created($"/api/v1/me/addresses/{result.Id}", result); });
        me.MapPut("/addresses/{id:guid}", (Guid id, CustomerAddressRequest r, HttpContext c, ICustomerProfile s, CancellationToken ct) => s.UpdateAddress(Actor(c), id, r, ct));
        me.MapPatch("/addresses/{id:guid}/default", (Guid id, HttpContext c, ICustomerProfile s, CancellationToken ct) => s.SetDefaultAddress(Actor(c), id, ct));
        me.MapDelete("/addresses/{id:guid}", async (Guid id, HttpContext c, ICustomerProfile s, CancellationToken ct) =>
        { await s.DeleteAddress(Actor(c), id, ct); return Results.NoContent(); });
        me.MapGet("/support-tickets", (int? page, int? pageSize, HttpContext c, ICustomerProfile s, CancellationToken ct) => s.SupportTickets(Actor(c), new(page ?? 1, pageSize ?? 20), ct));
        me.MapGet("/support-tickets/{id:guid}", (Guid id, HttpContext c, ICustomerProfile s, CancellationToken ct) => s.SupportTicket(Actor(c), id, ct));
        me.MapPost("/support-tickets", async (CreateSupportTicketRequest r, HttpContext c, ICustomerProfile s, CancellationToken ct) =>
        { var result = await s.CreateSupportTicket(Actor(c), r, ct); return Results.Created($"/api/v1/me/support-tickets/{result.Id}", result); });
    }
}
