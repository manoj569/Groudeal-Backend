using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Infrastructure;
using Npgsql;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task CustomerMvp_nonowner_runtime_can_browse_save_preferences_and_create_owned_group()
    {
        var (x, _, offer) = await CustomerMvpSetup();
        var role = "seller_mvp_runtime_" + Guid.NewGuid().ToString("N"); var password = DatabaseFixture.CreateTestRuntimePassword();
        await using var owner = new NpgsqlConnection(x.Database.Connection); await owner.OpenAsync();
        try
        {
            await DatabaseFixture.CreateRuntimeLoginRoleAsync(owner, role, password);
            foreach (var (name, placeholder) in new[] { ("grant-runtime.sql", ":'app_role'"), ("grant-seller-mvp-test-runtime.sql", ":'test_role'"), ("grant-customer-mvp-test-runtime.sql", ":'test_role'") })
            {
                var sql = (await File.ReadAllTextAsync(Path.Combine(DatabaseFixture.FindRepositoryRoot(), "scripts", name))).Replace(placeholder, "@role", StringComparison.Ordinal);
                await using var command = new NpgsqlCommand(sql, owner); command.Parameters.AddWithValue("role", role); await command.ExecuteNonQueryAsync();
            }
            var settings = DatabaseFixture.CreateRuntimeConnectionSettings(x.Database.Connection, role, password);
            using (var runtime = new ApiFactory(settings.ConnectionString, overrides: new() { ["SellerMvp:Enabled"] = "true", ["CustomerMvp:Enabled"] = "true",
                ["Pilot:Enabled"] = "true", ["Payments:Enabled"] = "true", ["Payments:Provider"] = "Sandbox", ["Payments:SandboxEnabled"] = "true",
                ["Payments:SandboxWebhookSecret"] = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
                ["Pilot:ServiceAreas:0:Id"] = "synthetic-area", ["Pilot:ServiceAreas:0:Name"] = "Synthetic test area",
                ["Pilot:ServiceAreas:0:PostalCodes:0"] = "TEST01", ["Pilot:DeliveryFeeMinor"] = "3000" }))
            using (var client = runtime.CreateClient())
            {
                var customer = await Read<UserResponse>(await x.Customer.GetAsync("/api/v1/auth/me")); await Login(client, customer);
                Assert.Single((await Read<PageResponse<CustomerProductView>>(await client.GetAsync("/api/v1/customer-mvp/products"))).Items);
                var preference = await Read<CustomerPreferenceView>(await client.PutAsJsonAsync("/api/v1/customer-mvp/me/preferences", new CustomerPreferenceRequest("runtime-customer-preference", 0, "en", null))); Assert.Equal(1, preference.Version);
                var group = await Read<CustomerGroupView>(await client.PostAsJsonAsync("/api/v1/customer-mvp/me/groups", new CustomerCreateGroupRequest("runtime-customer-group", offer.Id))); Assert.Equal(0, group.CommittedQuantity);
            }
            await using var limited = new NpgsqlConnection(settings.ConnectionString); await limited.OpenAsync();
            await using var privileges = new NpgsqlCommand("SELECT has_table_privilege(current_user,'customer_mvp_preferences','DELETE') OR has_schema_privilege(current_user,'public','CREATE')", limited);
            Assert.False((bool)(await privileges.ExecuteScalarAsync())!);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP OWNED BY {role}; DROP ROLE IF EXISTS {role};", owner);
            await drop.ExecuteNonQueryAsync(); await DisposeSellerMvp(x);
        }
    }
}
