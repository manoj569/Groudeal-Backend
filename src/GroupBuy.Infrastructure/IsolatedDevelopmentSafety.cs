using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace GroupBuy.Infrastructure;

// Explicit opt-in for the persistent local fixture. Never used by production or test fixtures.
public static class IsolatedDevelopmentSafety
{
    public const string Database = "groudeal_first10_dev";
    public const string Owner = "gd_first10_bootstrap";
    public const string Runtime = "gd_first10_runtime";
    public static NpgsqlConnectionStringBuilder ValidateTarget(string connection, string role)
    {
        var c=new NpgsqlConnectionStringBuilder(connection);
        if(c.Host!="127.0.0.1" || c.Port is <1024 or 5432 or 55432 ||
            c.Username!=role || role is not (Owner or Runtime) || c.Database!=Database || c.Password is not {Length:>=32})
            throw new InvalidOperationException("Refusing a database outside the dedicated loopback development target.");
        return c;
    }
    public static async Task Verify(IConfiguration config,IHostEnvironment environment,string connection,string role,bool bootstrap=false)
    {
        if(!environment.IsDevelopment() || !config.GetValue<bool>("LocalDevelopment:Enabled"))throw new InvalidOperationException("Explicit isolated development mode required.");
        var c=ValidateTarget(connection,role); if(bootstrap)c.Database="postgres";
        var marker=config["LocalDevelopment:ClusterId"];
        if(!Guid.TryParseExact(marker,"N",out _))throw new InvalidOperationException("Development cluster marker is missing.");
        await using var db=new NpgsqlConnection(c.ConnectionString);await db.OpenAsync();
        await using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT current_user, session_user, current_database(), host(inet_server_addr()), inet_server_port(), current_setting('cluster_name'), (SELECT rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls FROM pg_roles WHERE rolname=current_user)";
        await using(var r=await cmd.ExecuteReaderAsync()) {
            if(!await r.ReadAsync() || r.GetString(0)!=role || r.GetString(1)!=role || r.GetString(2)!=(bootstrap?"postgres":Database) ||
                r.GetString(3)!="127.0.0.1" || r.GetInt32(4)!=c.Port || r.GetString(5)!="groudeal_first10_"+marker || (role==Runtime && r.GetBoolean(6)))
                throw new InvalidOperationException("Actual PostgreSQL identity does not match the owned development fixture.");
        }
        if(role==Owner) {
            cmd.CommandText="SHOW data_directory";var actual=Path.GetFullPath((string)(await cmd.ExecuteScalarAsync())!);
            if(!string.Equals(actual,Path.GetFullPath(config["LocalDevelopment:DataDirectory"]!),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unexpected PostgreSQL data directory.");
        }
        if(!bootstrap) {
            cmd.CommandText="SELECT shobj_description(oid, 'pg_database') FROM pg_database WHERE datname=current_database()";
            if((string?)await cmd.ExecuteScalarAsync()!="GROUDEAL_ISOLATED:"+marker)throw new InvalidOperationException("Development database ownership marker mismatch.");
        }
        if(role==Runtime) {
            cmd.CommandText="SELECT has_schema_privilege(current_user,'public','CREATE'), has_database_privilege(current_user,current_database(),'CREATE'), has_table_privilege(current_user,'\"__EFMigrationsHistory\"','INSERT')";
            await using var permissions=await cmd.ExecuteReaderAsync();
            if(!await permissions.ReadAsync() || permissions.GetBoolean(0) || permissions.GetBoolean(1) || permissions.GetBoolean(2))throw new InvalidOperationException("Development runtime must not own schema or migrations.");
        }
    }
}
