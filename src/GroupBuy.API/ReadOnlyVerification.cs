using System.Text.Json.Serialization;
using GroupBuy.Application;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;

namespace GroupBuy.API;

public static class ReadOnlyVerification
{
    public static async Task Run(WebApplicationBuilder builder, string[] args)
    {
        if (!builder.Environment.IsDevelopment() || args.Length != 0)
            throw new InvalidOperationException("Verification requires Development and no command arguments.");
        var cs = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Database"));
        if (cs.Host != "ep-divine-math-ao7c7vhf.c-2.ap-southeast-1.aws.neon.tech" || cs.Username != "groudeal_verifier" || cs.Database != "neondb" || cs.SslMode != SslMode.VerifyFull)
            throw new InvalidOperationException("Use the dedicated verification role and verified TLS.");
        cs.Options = "-c default_transaction_read_only=on";
        if (builder.Configuration.GetSection("Kestrel:Endpoints").GetChildren().Any())
            throw new InvalidOperationException("Verification forbids configured Kestrel endpoints.");
        builder.WebHost.ConfigureKestrel(o => o.Listen(IPAddress.Loopback, 5028));
        if (!await VerifySession(cs.ConnectionString, CancellationToken.None))
            throw new InvalidOperationException("Database verification failed; startup refused.");
        builder.Services.AddDbContext<MarketplaceDb>(o => o.UseNpgsql(cs.ConnectionString, p => p.CommandTimeout(15)));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IPaymentGateway, DisabledPaymentGateway>();
        builder.Services.AddScoped<DiscoveryAreas>();
        builder.Services.AddScoped<DiscoveryQueries>();
        builder.Services.AddScoped<IDiscovery, DiscoveryService>();
        builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<Errors>();
        var app = builder.Build();
        app.UseExceptionHandler();
        app.Use(async (ctx, next) => {
            ctx.Response.Headers.CacheControl = "no-store";
            if (ctx.Connection.RemoteIpAddress is not { } remote || !IPAddress.IsLoopback(remote)) { ctx.Response.StatusCode = 403; return; }
            if (!HttpMethods.IsGet(ctx.Request.Method)) { ctx.Response.StatusCode = 405; return; }
            await next();
        });
        app.MapGet("/health/live", () => Results.Ok(new { status = "verification_only" }));
        app.MapGet("/health/ready", () => Results.StatusCode(503));
        app.MapGet("/health/verification", async (CancellationToken ct) =>
            await VerifySession(cs.ConnectionString, ct) ? Results.Ok(new { status = "read_only_connected" }) : Results.StatusCode(503));
        var api = app.MapGroup("/api/v1/discovery");
        api.MapGet("/service-area", (string? postalCode, string? serviceArea, IDiscovery s) => s.ServiceArea(new(postalCode, serviceArea)));
        api.MapGet("/home", (string? postalCode, string? serviceArea, Guid? categoryId, IDiscovery s, CancellationToken ct) => s.Home(new(postalCode, serviceArea, categoryId), ct));
        api.MapGet("/search", (string q, string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize, IDiscovery s, CancellationToken ct) => s.Search(q, new(postalCode, serviceArea, categoryId), new(page ?? 1, pageSize ?? 20), ct));
        api.MapGet("/search/suggestions", (string q, string? postalCode, string? serviceArea, Guid? categoryId, int? limit, IDiscovery s, CancellationToken ct) => s.Suggestions(q, new(postalCode, serviceArea, categoryId), limit ?? 8, ct));
        foreach (var sort in new[] { "trending", "near-you", "new" })
            api.MapGet("/deals/" + sort, (string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize, IDiscovery s, CancellationToken ct) => s.Deals(sort, new(postalCode, serviceArea, categoryId), new(page ?? 1, pageSize ?? 20), ct));
        api.MapGet("/demands/popular", (string? postalCode, string? serviceArea, Guid? categoryId, int? page, int? pageSize, IDiscovery s, CancellationToken ct) => s.Demands(new(postalCode, serviceArea, categoryId), new(page ?? 1, pageSize ?? 20), ct));
        app.MapGet("/api/v1/categories/{slug}/discovery", (string slug, string? postalCode, string? serviceArea, int? page, int? pageSize, IDiscovery s, CancellationToken ct) => s.Category(slug, new(postalCode, serviceArea), new(page ?? 1, pageSize ?? 20), ct));
        await app.RunAsync();
    }
    private static async Task<bool> VerifySession(string connectionString, CancellationToken ct)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 15;
            command.CommandText = "SELECT current_user, session_user, current_database(), current_setting('default_transaction_read_only'), current_setting('transaction_read_only')";
            await using var reader = await command.ExecuteReaderAsync(ct);
            return await reader.ReadAsync(ct)
                && reader.GetString(0) == "groudeal_verifier"
                && reader.GetString(1) == "groudeal_verifier"
                && reader.GetString(2) == "neondb"
                && reader.GetString(3) == "on"
                && reader.GetString(4) == "on";
        }
        catch (NpgsqlException) { return false; }
        catch (TimeoutException) { return false; }
    }
}
