using System.Net.Http.Json;
using GroupBuy.Application;
using GroupBuy.Domain;
using Npgsql;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    [Fact]
    public async Task SellerMvp_nonowner_runtime_records_sale_but_cannot_forge_or_erase_stock_history()
    {
        var x=await SellerMvpSetup();var role="seller_mvp_runtime_"+Guid.NewGuid().ToString("N");var password=DatabaseFixture.CreateTestRuntimePassword();
        await using var owner=new NpgsqlConnection(x.Database.Connection);await owner.OpenAsync();
        try{
            await DatabaseFixture.CreateRuntimeLoginRoleAsync(owner,role,password);
            foreach(var template in new[]{("grant-runtime.sql",":'app_role'"),("grant-seller-mvp-test-runtime.sql",":'test_role'")}){
                var sql=(await File.ReadAllTextAsync(Path.Combine(DatabaseFixture.FindRepositoryRoot(),"scripts",template.Item1))).Replace(template.Item2,"@role",StringComparison.Ordinal);
                await using var command=new NpgsqlCommand(sql,owner);command.Parameters.AddWithValue("role",role);await command.ExecuteNonQueryAsync();
            }
            var settings=DatabaseFixture.CreateRuntimeConnectionSettings(x.Database.Connection,role,password);
            using(var runtime=new ApiFactory(settings.ConnectionString,overrides:new(){["SellerMvp:Enabled"]="true"}))using(var client=runtime.CreateClient()){
                var seller=await Read<UserResponse>(await x.Seller.GetAsync("/api/v1/auth/me"));await Login(client,seller);
                var sale=await Read<SellerCounterReceiptView>(await client.PostAsJsonAsync("/api/v1/seller-mvp/me/counter-purchases",new SellerCounterRequest("runtime-offline-sale",x.VariantId,2,CounterEvidence.SellerRecordedCash,true,OfflineUnitPriceMinor:10000)));
                Assert.Equal(20000,sale.AmountMinor);
            }
            await using var limited=new NpgsqlConnection(settings.ConnectionString);await limited.OpenAsync();
            foreach(var sql in new[]{"UPDATE inventory_movements SET \"Kind\"='forged' WHERE false","DELETE FROM inventory_movements WHERE false","INSERT INTO inventory_movements DEFAULT VALUES","DELETE FROM seller_counter_receipts WHERE false"}){
                await using var denied=new NpgsqlCommand(sql,limited);var error=await Assert.ThrowsAsync<PostgresException>(()=>denied.ExecuteNonQueryAsync());Assert.Equal("42501",error.SqlState);
            }
            await using var count=new NpgsqlCommand("SELECT count(*) FROM inventory_movements WHERE \"SellerId\"=@seller AND \"Kind\"='OfflineSale'",owner);count.Parameters.AddWithValue("seller",x.SellerId);Assert.Equal(1L,await count.ExecuteScalarAsync());
        }finally{
            await using var cleanup=new NpgsqlCommand($"DROP OWNED BY {role}; DROP ROLE IF EXISTS {role};",owner);await cleanup.ExecuteNonQueryAsync();await DisposeSellerMvp(x);
        }
    }
}
