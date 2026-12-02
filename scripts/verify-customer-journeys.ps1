# Test-only source copy, native PostgreSQL and Chromium. No existing server is used.
param(
    [string]$Frontend = 'D:\Manoj\Group-Buy\Group-Buying Frontend',
    [string]$PostgresBin = '',
    [string]$Dotnet = ''
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (!$PostgresBin) { $PostgresBin = Join-Path $root '.local/audit-postgres/pgsql/bin' }
if (!$Dotnet) { $Dotnet = Join-Path $root '.local/dotnet10/dotnet.exe' }
foreach ($tool in @('initdb.exe','pg_ctl.exe','psql.exe')) { if (!(Test-Path (Join-Path $PostgresBin $tool))) { throw "Missing PostgreSQL tool: $tool" } }
if (!(Test-Path (Join-Path $Frontend 'dist/index.html'))) { throw 'Build the frontend first.' }
$run = [IO.Path]::GetFullPath((Join-Path $root ('.local/customer-1-30-final-validation/browser-' + [Guid]::NewGuid().ToString('N'))))
$allowed = [IO.Path]::GetFullPath((Join-Path $root '.local/customer-1-30-final-validation')) + '\'
if (!$run.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unowned evidence path.' }
New-Item -ItemType Directory -Path $run | Out-Null
$copy = Join-Path $run 'source'; New-Item -ItemType Directory -Path $copy | Out-Null
# Copy source and test assets, including existing dirty source, without build caches or local credentials.
foreach ($dir in @('src','tests','scripts','.config')) {
    & robocopy (Join-Path $root $dir) (Join-Path $copy $dir) /E /XD bin obj .local /NFL /NDL /NJH /NJS /NP *> (Join-Path $run "copy-$($dir.Replace('.','')).log")
    if ($LASTEXITCODE -ge 8) { throw 'Source copy failed.' }
}
foreach ($pattern in @('GroupBuy.sln','Directory.*','global.json','NuGet.Config')) {
    Get-ChildItem -LiteralPath $root -File | Where-Object Name -Like $pattern | Copy-Item -Destination $copy
}
Copy-Item (Join-Path $root 'tests/CustomerJourneyHarness/Phase4BrowserHarness.cs') (Join-Path $copy 'tests/GroupBuy.IntegrationTests/Phase4BrowserHarness.cs')
$manifest = Get-ChildItem (Join-Path $copy 'src') -Recurse -File | ForEach-Object {
    $relative = $_.FullName.Substring($copy.Length + 1)
    if ((Get-FileHash $_.FullName).Hash -ne (Get-FileHash (Join-Path $root $relative)).Hash) { throw 'Source copy differs from canonical workspace.' }
    [pscustomobject]@{ path=$relative; sha256=(Get-FileHash $_.FullName).Hash }
}
$manifest | ConvertTo-Json | Set-Content (Join-Path $run 'source-manifest.json')
[pscustomobject]@{
    harnessSha256=(Get-FileHash (Join-Path $copy 'tests/GroupBuy.IntegrationTests/Phase4BrowserHarness.cs')).Hash
    frontendSpecSha256=(Get-FileHash (Join-Path $Frontend 'e2e/real/customer-final.spec.ts')).Hash
    frontendIndexSha256=(Get-FileHash (Join-Path $Frontend 'dist/index.html')).Hash
    frontendLockSha256=(Get-FileHash (Join-Path $Frontend 'package-lock.json')).Hash
} | ConvertTo-Json | Set-Content (Join-Path $run 'acceptance-manifest.json')
$saved = @{}; foreach ($k in @('DOTNET_ROOT','DOTNET_CLI_HOME','DOTNET_GCConserveMemory','GROUPBUY_TEST_LIFECYCLE_LOG','GROUPBUY_TEST_POSTGRES','GROUPBUY_TEST_PG_BIN','GROUPBUY_PHASE4_FRONTEND','GROUPBUY_PHASE4_EVIDENCE','ConnectionStrings__Database','PGPASSWORD','PGUSER','PGHOST','PGPORT','PGDATABASE')) { $saved[$k] = [Environment]::GetEnvironmentVariable($k) }
$data = Join-Path $run 'data'; $pwFile = Join-Path $run 'password.txt'
function Check([string]$name,[string[]]$arguments) {
    $ErrorActionPreference='Continue'; & $Dotnet @arguments *> (Join-Path $run "$name.log"); $code=$LASTEXITCODE; $ErrorActionPreference='Stop'
    Get-Content (Join-Path $run "$name.log") -Tail 12
    if ($code -ne 0) { throw "$name failed. Evidence: $run" }
}
function PgControl([string[]]$arguments) {
    $p = Start-Process (Join-Path $PostgresBin 'pg_ctl.exe') -ArgumentList $arguments -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $run 'pg-control.log') -RedirectStandardError (Join-Path $run 'pg-control-error.log')
    $handle=$p.Handle; if (!$p.WaitForExit(60000)) { throw 'Owned pg_ctl timed out.' }; $p.Refresh(); if ($p.ExitCode -ne 0) { throw 'Owned pg_ctl failed.' }
}
Add-Type -TypeDefinition @'
using System;
using System.Threading;
using System.Runtime.InteropServices;
public static class Phase4BrowserAwake {
    [DllImport("kernel32.dll", SetLastError=true)] private static extern uint SetThreadExecutionState(uint flags);
    public static Lease Acquire() { return new Lease(); }
    public sealed class Lease : IDisposable {
        private readonly ManualResetEventSlim ready = new ManualResetEventSlim(false);
        private readonly ManualResetEventSlim stop = new ManualResetEventSlim(false);
        private readonly Thread thread;
        private uint acquired;
        public Lease() {
            thread = new Thread(Run) { IsBackground=true, Name="Groudeal validation awake guard" };
            thread.Start();
            if (!ready.Wait(TimeSpan.FromSeconds(15)) || acquired == 0) {
                stop.Set(); throw new InvalidOperationException("Temporary awake guard could not be acquired.");
            }
        }
        private void Run() {
            acquired=SetThreadExecutionState(0x80000003u);
            ready.Set();
            try { stop.Wait(); }
            finally { SetThreadExecutionState(0x80000000u); }
        }
        public void Dispose() {
            stop.Set();
            if (thread.Join(TimeSpan.FromSeconds(15))) { ready.Dispose(); stop.Dispose(); }
        }
    }
}
'@
$awakeGuard = $null
Push-Location $copy
try {
    $awakeGuard = [Phase4BrowserAwake]::Acquire()
    $env:DOTNET_ROOT=Split-Path $Dotnet; $env:DOTNET_CLI_HOME=Join-Path $root '.local'; $env:DOTNET_GCConserveMemory='9'
    $env:GROUPBUY_TEST_LIFECYCLE_LOG=Join-Path $copy '.local/acceptance-host-lifecycle.jsonl'
    $env:GROUPBUY_PHASE4_FRONTEND=$Frontend; $env:GROUPBUY_PHASE4_EVIDENCE=$run
    $env:GROUPBUY_TEST_PG_BIN=$PostgresBin
    Check '01-restore' @('restore','GroupBuy.sln','--disable-parallel','-m:1')
    Check '02-build' @('build','tests/GroupBuy.IntegrationTests','-c','Release','--no-restore','-m:1','-p:UseSharedCompilation=false')
    $listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0); $listener.Start(); $port=$listener.LocalEndpoint.Port; $listener.Stop()
    if ($port -in @(5432,55432)) { throw 'Protected/default port refused.' }
    $bytes=New-Object byte[] 32; $rng=[Security.Cryptography.RandomNumberGenerator]::Create(); try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }; $password=[BitConverter]::ToString($bytes).Replace('-','')
    [IO.File]::WriteAllText($pwFile,$password)
    & (Join-Path $PostgresBin 'initdb.exe') -D $data -U phase4_fixture --auth-host=scram-sha-256 --auth-local=scram-sha-256 --pwfile=$pwFile --encoding=UTF8 --locale=C *> (Join-Path $run '03-initdb.log')
    if ($LASTEXITCODE -ne 0) { throw 'Fresh cluster initialization failed.' }; Remove-Item -LiteralPath $pwFile
    PgControl @('-D',('"'+$data+'"'),'-l',('"'+(Join-Path $run 'postgres.log')+'"'),'-o',('"-h 127.0.0.1 -p '+$port+'"'),'-w','start')
    $env:PGPASSWORD=$password; $env:PGUSER='phase4_fixture'; $env:PGHOST='127.0.0.1'; $env:PGPORT="$port"; $env:PGDATABASE='postgres'
    $identity = & (Join-Path $PostgresBin 'psql.exe') -X -At -v ON_ERROR_STOP=1 -c "SELECT current_database()||'|'||current_user||'|'||host(inet_server_addr())||'|'||inet_server_port()::text"
    if ($LASTEXITCODE -ne 0 -or $identity -ne "postgres|phase4_fixture|127.0.0.1|$port") { throw 'Actual cluster identity mismatch.' }
    $identity | Set-Content (Join-Path $run 'cluster-identity.txt')
    $env:GROUPBUY_TEST_POSTGRES="Host=127.0.0.1;Port=$port;Database=postgres;Username=phase4_fixture;Password=$password;Pooling=true"
    $env:ConnectionStrings__Database=$env:GROUPBUY_TEST_POSTGRES
    Check '04-browser' @('test','tests/GroupBuy.IntegrationTests','-c','Release','--no-build','--no-restore','--filter','FullyQualifiedName~Phase4CustomerBrowserAgainstPostgres','--logger','trx;LogFileName=browser.trx','--results-directory',$run,'--logger','console;verbosity=normal')
} finally {
    if (Test-Path -LiteralPath $pwFile) { Remove-Item -LiteralPath $pwFile }
    if (Test-Path (Join-Path $data 'postmaster.pid')) {
        if (![IO.Path]::GetFullPath($data).StartsWith($run+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing unowned cluster control.' }
        PgControl @('-D',('"'+$data+'"'),'-m','fast','-w','stop')
    }
    "Owned PostgreSQL PID file remaining: $(Test-Path (Join-Path $data 'postmaster.pid'))" | Set-Content (Join-Path $run 'cleanup.txt')
    foreach($name in @('acceptance-host-lifecycle.jsonl','registration-lifecycle.jsonl')) {
        $diagnostic=Join-Path $copy ('.local/'+$name)
        if(Test-Path -LiteralPath $diagnostic){Copy-Item -LiteralPath $diagnostic -Destination (Join-Path $run $name)}
    }
    foreach ($k in $saved.Keys) { [Environment]::SetEnvironmentVariable($k,$saved[$k]) }
    if ($awakeGuard) { $awakeGuard.Dispose() }
    Pop-Location
    Write-Output "Customer journey evidence: $run"
}
