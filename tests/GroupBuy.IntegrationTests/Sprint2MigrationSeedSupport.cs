using System.Text.Json;
using Npgsql;

namespace GroupBuy.IntegrationTests;

public partial class BackendTests
{
    // Copy only synthetic test seed rows into an independently migrated old schema.
    // json_populate_recordset uses the target's real column list, ignoring new fields.
    // This preserves forward-only historical migrations without querying old sellers
    // through a newer EF model or weakening the original upgrade assertions.
    private static async Task CopyCompatibleMigrationSeed(string sourceConnection, string targetConnection)
    {
        var sourceSettings=new NpgsqlConnectionStringBuilder(sourceConnection);
        var targetSettings=new NpgsqlConnectionStringBuilder(targetConnection);
        Assert.StartsWith("groupbuy_test_",sourceSettings.Database!);Assert.StartsWith("groupbuy_test_",targetSettings.Database!);
        Assert.NotEqual(sourceSettings.Database,targetSettings.Database);
        DatabaseFixture.ValidateAdminConnectionIsolated(sourceConnection);DatabaseFixture.ValidateAdminConnectionIsolated(targetConnection);
        await using var source=new NpgsqlConnection(sourceConnection);await source.OpenAsync();
        await using var target=new NpgsqlConnection(targetConnection);await target.OpenAsync();
        var tables=new List<string>();
        await using(var command=new NpgsqlCommand("SELECT tablename FROM pg_tables WHERE schemaname='public' AND tablename<>'__EFMigrationsHistory' ORDER BY tablename",target))
        await using(var reader=await command.ExecuteReaderAsync())while(await reader.ReadAsync())tables.Add(reader.GetString(0));
        static string Q(string name) => "\""+name.Replace("\"","\"\"",StringComparison.Ordinal)+"\"";
        var rows=new Dictionary<string,string>();
        foreach(var table in tables)
        {
            await using var command=new NpgsqlCommand("SELECT coalesce(json_agg(t),'[]'::json)::text FROM "+Q(table)+" t",source);
            var json=(string)(await command.ExecuteScalarAsync())!;
            if(JsonSerializer.Deserialize<JsonElement>(json).GetArrayLength()>0)rows[table]=json;
        }
        var dependencies=new Dictionary<string,HashSet<string>>();
        await using(var command=new NpgsqlCommand("""
            SELECT child.relname,parent.relname FROM pg_constraint fk
            JOIN pg_class child ON child.oid=fk.conrelid JOIN pg_namespace ns ON ns.oid=child.relnamespace
            JOIN pg_class parent ON parent.oid=fk.confrelid
            WHERE fk.contype='f' AND ns.nspname='public' AND child.oid<>parent.oid
            """,target))
        await using(var reader=await command.ExecuteReaderAsync())while(await reader.ReadAsync())
        {
            var child=reader.GetString(0);if(!dependencies.TryGetValue(child,out var parents))dependencies[child]=parents=[];
            parents.Add(reader.GetString(1));
        }
        await using var transaction=await target.BeginTransactionAsync();
        while(rows.Count>0)
        {
            var ready=rows.Keys.Where(t=>!dependencies.TryGetValue(t,out var parents) || !parents.Any(rows.ContainsKey)).ToArray();
            Assert.NotEmpty(ready);
            foreach(var table in ready)
            {
                await using var command=new NpgsqlCommand("INSERT INTO "+Q(table)+" SELECT * FROM json_populate_recordset(NULL::"+Q(table)+", @rows::json) ON CONFLICT DO NOTHING",target,transaction);
                command.Parameters.AddWithValue("rows",rows[table]);await command.ExecuteNonQueryAsync();rows.Remove(table);
            }
        }
        await transaction.CommitAsync();
    }
}
