using System.Net;
using GroupBuy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GroupBuy.API;

public static class LocalDevelopment
{
    public static async Task<string?> Configure(WebApplicationBuilder builder,string[] args)
    {
        var at=Array.IndexOf(args,"--local-development");if(at<0)return null;
        if(!builder.Environment.IsDevelopment() || args.Length!=4 || at!=0 || args[2]!="--dev-operation" || args[3] is not ("prepare" or "seed" or "run"))throw new InvalidOperationException("Invalid isolated development invocation.");
        var root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"..","..","..","..",".."));
        var expected=Path.Combine(root,".local","first10-dev","settings.json");
        if(!string.Equals(Path.GetFullPath(args[1]),expected,StringComparison.OrdinalIgnoreCase) || !File.Exists(expected))throw new InvalidOperationException("Use the owned backend-local development settings file.");
        // No user-secrets, ambient environment, launch profile or production config survives.
        builder.Configuration.Sources.Clear();builder.Configuration.AddJsonFile(expected,optional:false,reloadOnChange:false);
        var c=builder.Configuration;
        if(c["Payments:Provider"]!="Sandbox" || !c.GetValue<bool>("Payments:SandboxEnabled") ||
            c.GetSection("PhonePe").GetChildren().Any(x=>x.Key!="Enabled") || c.GetValue<bool>("PhonePe:Enabled") ||
            c.GetValue<bool>("Operations:ReadOnlyVerificationMode") || c.GetValue<bool>("Commerce:InstantCheckoutEnabled") || c.GetSection("Payments:Razorpay").Exists() ||
            c.GetSection("Kestrel:Endpoints").Exists() || c["PORT"]!=null || c["urls"]!=null)
            throw new InvalidOperationException("Only the local database-backed sandbox provider is allowed.");
        var role=args[3]=="run"?IsolatedDevelopmentSafety.Runtime:IsolatedDevelopmentSafety.Owner;
        var connection=c.GetConnectionString(role==IsolatedDevelopmentSafety.Owner?"DevelopmentOwner":"Database")!;
        await IsolatedDevelopmentSafety.Verify(c,builder.Environment,connection,role,bootstrap:args[3]=="prepare");
        c["ConnectionStrings:DevelopmentRuntime"]=c.GetConnectionString("Database");
        c["ConnectionStrings:Database"]=connection;
        c["LocalDevelopment:RootDirectory"]=Path.GetDirectoryName(expected)!;
        c["Media:DevelopmentRoot"]=Path.Combine(Path.GetDirectoryName(expected)!,"media");
        builder.WebHost.ConfigureKestrel(o=>o.Listen(IPAddress.Loopback,5028));
        return args[3];
    }
    public static async Task Prepare(IConfiguration c,IHostEnvironment environment)
    {
        var owner=IsolatedDevelopmentSafety.ValidateTarget(c.GetConnectionString("DevelopmentOwner")!,IsolatedDevelopmentSafety.Owner);
        var bootstrap=new NpgsqlConnectionStringBuilder(owner.ConnectionString){Database="postgres"};
        await using(var db=new NpgsqlConnection(bootstrap.ConnectionString)) {
            await db.OpenAsync();await using var cmd=db.CreateCommand();
            cmd.CommandText="SELECT 1 FROM pg_database WHERE datname='groudeal_first10_dev'";
            if(await cmd.ExecuteScalarAsync()==null) {cmd.CommandText="CREATE DATABASE groudeal_first10_dev";await cmd.ExecuteNonQueryAsync();cmd.CommandText="SELECT format('COMMENT ON DATABASE groudeal_first10_dev IS %L', @marker)";cmd.Parameters.AddWithValue("marker","GROUDEAL_ISOLATED:"+c["LocalDevelopment:ClusterId"]);var sql=(string)(await cmd.ExecuteScalarAsync())!;cmd.Parameters.Clear();cmd.CommandText=sql;await cmd.ExecuteNonQueryAsync();}
        }
        await IsolatedDevelopmentSafety.Verify(c,environment,owner.ConnectionString,IsolatedDevelopmentSafety.Owner);
        await using(var db=new MarketplaceDb(new DbContextOptionsBuilder<MarketplaceDb>().UseNpgsql(owner.ConnectionString).Options)) {
            await db.Database.MigrateAsync();
            if((await db.Database.GetPendingMigrationsAsync()).Any() || db.Database.HasPendingModelChanges())throw new InvalidOperationException("Development schema/model is not current.");
            var expected=db.Model.GetEntityTypes().Select(e=>e.GetTableName()).Where(n=>n!=null).Distinct().ToArray();
            var tables=new List<string>();await db.Database.OpenConnectionAsync();
            await using(var command=db.Database.GetDbConnection().CreateCommand()) {command.CommandText="SELECT table_name FROM information_schema.tables WHERE table_schema='public'";await using var reader=await command.ExecuteReaderAsync();while(await reader.ReadAsync())tables.Add(reader.GetString(0));}
            if(expected.Any(t=>!tables.Contains(t!)))throw new InvalidOperationException("Required development tables are missing.");
            var report=new {isolated=true,database=IsolatedDevelopmentSafety.Database,bootstrapRole=IsolatedDevelopmentSafety.Owner,host="127.0.0.1",port=owner.Port,clusterId=c["LocalDevelopment:ClusterId"],
                appliedMigrations=(await db.Database.GetAppliedMigrationsAsync()).ToArray(),pendingMigrations=0,modelConsistent=true,expectedTables=expected,actualTables=tables};
            await File.WriteAllTextAsync(Path.Combine(c["LocalDevelopment:RootDirectory"]!,"database-validation.json"),System.Text.Json.JsonSerializer.Serialize(report,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
        }
        await using(var db=new NpgsqlConnection(owner.ConnectionString)) {
            await db.OpenAsync();await using var cmd=db.CreateCommand();
            cmd.CommandText="SELECT 1 FROM pg_roles WHERE rolname='gd_first10_runtime'";
            if(await cmd.ExecuteScalarAsync()==null) {
                var runtime=IsolatedDevelopmentSafety.ValidateTarget(c.GetConnectionString("DevelopmentRuntime")!,IsolatedDevelopmentSafety.Runtime);
                cmd.CommandText="SELECT format('CREATE ROLE gd_first10_runtime LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L', @password)";cmd.Parameters.AddWithValue("password",runtime.Password!);
                var sql=(string)(await cmd.ExecuteScalarAsync())!;cmd.Parameters.Clear();cmd.CommandText=sql;await cmd.ExecuteNonQueryAsync();
            }
            cmd.CommandText="REVOKE CREATE ON SCHEMA public FROM PUBLIC; REVOKE ALL ON DATABASE groudeal_first10_dev FROM PUBLIC; GRANT CONNECT ON DATABASE groudeal_first10_dev TO gd_first10_runtime; GRANT USAGE ON SCHEMA public TO gd_first10_runtime; GRANT SELECT,INSERT,UPDATE,DELETE ON ALL TABLES IN SCHEMA public TO gd_first10_runtime; GRANT USAGE,SELECT ON ALL SEQUENCES IN SCHEMA public TO gd_first10_runtime; REVOKE INSERT,UPDATE,DELETE ON TABLE \"__EFMigrationsHistory\" FROM gd_first10_runtime; REVOKE UPDATE,DELETE ON audit_logs FROM gd_first10_runtime;";
            await cmd.ExecuteNonQueryAsync();
        }
        // c currently uses the owner for this command; use the preserved runtime copy.
        Console.WriteLine("Isolated development schema migrated and runtime grants prepared; no production target used.");
    }
}
