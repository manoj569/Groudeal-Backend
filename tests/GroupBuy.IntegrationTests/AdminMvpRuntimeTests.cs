using System.Net.Http.Json;
using System.Text.Json;
using GroupBuy.Application;
using GroupBuy.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task AdminMvp_nonowner_runtime_can_monitor_and_append_responses_but_cannot_erase_history()
    {
        var (x, clock, _) = await CustomerMvpSetup(); var role = "seller_mvp_runtime_" + Guid.NewGuid().ToString("N"); var password = DatabaseFixture.CreateTestRuntimePassword();
        await using var owner = new NpgsqlConnection(x.Database.Connection); await owner.OpenAsync();
        try
        {
            var customer = await Read<UserResponse>(await x.Customer.GetAsync("/api/v1/auth/me"));
            var admin = await Read<UserResponse>(await x.Admin.GetAsync("/api/v1/auth/me"));
            var ticket = await Read<SupportTicketResponse>(await x.Customer.PostAsJsonAsync("/api/v1/customer-mvp/me/support-tickets", new CustomerSupportRequest("admin-runtime-ticket", "Other", "Synthetic runtime issue", "Synthetic runtime question")));
            await DatabaseFixture.CreateRuntimeLoginRoleAsync(owner, role, password);
            foreach (var (file, parameter) in new[] { ("grant-runtime.sql", ":'app_role'"), ("grant-seller-mvp-test-runtime.sql", ":'test_role'"), ("grant-customer-mvp-test-runtime.sql", ":'test_role'"), ("grant-admin-mvp-test-runtime.sql", ":'test_role'") })
            {
                var sql = (await File.ReadAllTextAsync(Path.Combine(DatabaseFixture.FindRepositoryRoot(), "scripts", file))).Replace(parameter, "@role", StringComparison.Ordinal);
                await using var grant = new NpgsqlCommand(sql, owner); grant.Parameters.AddWithValue("role", role); await grant.ExecuteNonQueryAsync();
            }
            var settings = DatabaseFixture.CreateRuntimeConnectionSettings(x.Database.Connection, role, password); var parent = x.Factory.Services.GetRequiredService<IConfiguration>();
            var config = new Dictionary<string, string?> { ["SellerMvp:Enabled"] = "true", ["CustomerMvp:Enabled"] = "true", ["Pilot:Enabled"] = "true", ["Payments:Enabled"] = "true", ["Payments:Provider"] = "Sandbox", ["Payments:SandboxEnabled"] = "true",
                ["Payments:SandboxWebhookSecret"] = parent["Payments:SandboxWebhookSecret"], ["Pilot:ServiceAreas:0:Id"] = "synthetic-area", ["Pilot:ServiceAreas:0:Name"] = "Synthetic test area", ["Pilot:ServiceAreas:0:PostalCodes:0"] = "TEST01", ["Pilot:DeliveryFeeMinor"] = "3000",
                ["Jwt:SigningKey"] = parent["Jwt:SigningKey"], ["Jwt:Issuer"] = parent["Jwt:Issuer"], ["Jwt:Audience"] = parent["Jwt:Audience"] };
            using (var runtime = new ApiFactory(settings.ConnectionString, overrides: config, configureServices: services => services.AddSingleton<TimeProvider>(clock)))
            using (var client = runtime.CreateClient())
            {
                client.DefaultRequestHeaders.Authorization = x.Admin.DefaultRequestHeaders.Authorization;
                await Read<JsonElement>(await client.GetAsync("/api/v1/admin-mvp/dashboard"));
                await Read<JsonElement>(await client.PostAsJsonAsync($"/api/v1/admin-mvp/support/Customer/{ticket.Id}/responses", new AdminSupportResponseRequest("admin-runtime-response", "Open", "InProgress", "Synthetic runtime response", false, "Synthetic authorized response")));
                var person = Assert.Single((await Read<PageResponse<AdminMvpCustomerView>>(await client.GetAsync($"/api/v1/admin-mvp/customers?customerId={customer.Id}"))).Items);
                await Read<JsonElement>(await client.PostAsJsonAsync($"/api/v1/admin-mvp/customers/{customer.Id}/status", new AdminAccountRequest("admin-runtime-restrict", person.Version, GroupBuy.Domain.AccountStatus.Suspended, "Synthetic runtime account restriction")));
                await Read<AdminCategoryResponse>(await client.PostAsJsonAsync($"/api/v1/admin-mvp/categories/{CategorySeed.All[1].Id}/visibility", new AdminCategoryVisibilityRequest("admin-runtime-category", 0, false, "Synthetic runtime category visibility")));
            }
            await using var limited = new NpgsqlConnection(settings.ConnectionString); await limited.OpenAsync();
            foreach (var sql in new[] { "UPDATE support_responses SET \"Internal\"=false WHERE false", "DELETE FROM support_responses WHERE false", "DELETE FROM audit_logs WHERE false" })
            {
                await using var denied = new NpgsqlCommand(sql, limited); var error = await Assert.ThrowsAsync<PostgresException>(() => denied.ExecuteNonQueryAsync()); Assert.Equal("42501", error.SqlState);
            }
            await using var schema = new NpgsqlCommand("SELECT has_schema_privilege(current_user,'public','CREATE')", limited); Assert.False((bool)(await schema.ExecuteScalarAsync())!);
            await using var protectAdmin = new NpgsqlCommand("UPDATE users SET \"Status\"=1 WHERE \"Id\"=@id", limited); protectAdmin.Parameters.AddWithValue("id", admin.Id);
            var protectedError = await Assert.ThrowsAsync<PostgresException>(() => protectAdmin.ExecuteNonQueryAsync()); Assert.Equal("23514", protectedError.SqlState);
        }
        finally { await using var drop = new NpgsqlCommand($"DROP OWNED BY {role}; DROP ROLE IF EXISTS {role};", owner); await drop.ExecuteNonQueryAsync(); await DisposeSellerMvp(x); }
    }
}
