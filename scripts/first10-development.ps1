param([ValidateSet('Start','Stop','Status','Reset')][string]$Action='Start',[switch]$RefreshCampaigns,[switch]$SkipBuild,[string]$ConfirmReset='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$local=Join-Path $root '.local';$dev=Join-Path $local 'first10-dev';$settings=Join-Path $dev 'settings.json';$data=Join-Path $dev 'pgdata'
$bin=Join-Path $local 'audit-postgres/pgsql/bin';$dotnet=Join-Path $local 'dotnet10/dotnet.exe'
$dll=Join-Path $root 'src/GroupBuy.API/bin/Debug/net10.0/GroupBuy.API.dll'
foreach($path in @($dev,$data,$settings)){if(-not ([IO.Path]::GetFullPath($path)).StartsWith($local+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid development path'}}
if((Test-Path $dev) -and ((Get-Item -LiteralPath $dev).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Development root cannot be a link'}
function Pg([string]$Verb) {
    $pgArguments=@('-D',('"'+$data+'"'),'-w');if($Verb -eq 'start'){$pgArguments+=@('-l',('"'+(Join-Path $dev 'postgres.log')+'"'),'start')}else{$pgArguments+=@('-m','fast','stop')}
    $p=Start-Process -FilePath (Join-Path $bin 'pg_ctl.exe') -ArgumentList $pgArguments -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $dev 'pg-control.log') -RedirectStandardError (Join-Path $dev 'pg-control-error.log')
    $handle=$p.Handle;if(-not $p.WaitForExit(60000)){throw 'Owned PostgreSQL control timed out'};$p.Refresh();if($p.ExitCode -ne 0){throw 'Owned PostgreSQL control failed; inspect local logs'}
}
function OwnedApi {
    $pidFile=Join-Path $dev 'api.pid';if(-not(Test-Path $pidFile)){return $null}
    $apiNumber=0;if(-not[int]::TryParse((Get-Content $pidFile -Raw).Trim(),[ref]$apiNumber)){throw 'Invalid owned PID file'}
    $p=Get-CimInstance Win32_Process -Filter "ProcessId=$apiNumber"
    if($p -and ($p.Name -ne 'dotnet.exe' -or $p.CommandLine -notlike "*$settings*" -or $p.CommandLine -notlike '*--dev-operation run*')){throw 'PID now belongs to another process; refusing to stop it'}
    return $p
}
function StopOwned {
    $p=OwnedApi;if($p){Stop-Process -Id $p.ProcessId; 'Stopped owned development API.'}
    if(Test-Path (Join-Path $dev 'api.pid')){Remove-Item -LiteralPath (Join-Path $dev 'api.pid')}
    if(Test-Path (Join-Path $data 'postmaster.pid')){
        $lines=Get-Content (Join-Path $data 'postmaster.pid')
        if($lines.Count -lt 4 -or [IO.Path]::GetFullPath($lines[1]) -ne [IO.Path]::GetFullPath($data)){throw 'Refusing unowned PostgreSQL shutdown'}
        $server=Get-CimInstance Win32_Process -Filter ("ProcessId="+[int]$lines[0])
        if($server){if($server.Name -ne 'postgres.exe' -or $server.CommandLine.Replace('/','\') -notlike "*$data*"){throw 'PostgreSQL PID belongs to an unrelated process; no shutdown performed'};Pg 'stop';'Stopped owned development PostgreSQL; data retained.'}
    }
}
function Health {
    $h=Invoke-RestMethod 'http://127.0.0.1:5028/health/development' -TimeoutSec 10
    if($h.status -ne 'isolated_development_ready' -or $h.database -ne 'groudeal_first10_dev' -or $h.role -ne 'gd_first10_runtime' -or $h.pendingMigrations -ne 0 -or $h.workersEnabled -or $h.checkoutEnabled){throw 'Development health identity mismatch'}
    return $h
}
function ApiProcess([string]$Operation,[switch]$Background) {
    # Environment changes are process-local and restored immediately. No ambient
    # database/provider credentials or launch-profile overrides reach the child.
    $previous=@{};foreach($v in [Environment]::GetEnvironmentVariables('Process').GetEnumerator()){$previous[$v.Key]=$v.Value}
    try {
        foreach($key in $previous.Keys){[Environment]::SetEnvironmentVariable($key,$null,'Process')}
        $profileRoot=Join-Path $dev 'profile';$roaming=Join-Path $profileRoot 'AppData/Roaming';$applicationLocal=Join-Path $profileRoot 'AppData/Local'
        New-Item -ItemType Directory -Force -Path $profileRoot,$roaming,$applicationLocal | Out-Null
        $clean=@{SystemRoot=$previous['SystemRoot'];WINDIR=$previous['WINDIR'];ComSpec=$previous['ComSpec'];PATH=((Split-Path $dotnet)+';'+$previous['SystemRoot']+'\System32');TEMP=(Join-Path $dev 'tmp');TMP=(Join-Path $dev 'tmp');DOTNET_ROOT=(Split-Path $dotnet);DOTNET_CLI_HOME=$local;ASPNETCORE_ENVIRONMENT='Development';DOTNET_ENVIRONMENT='Development';USERPROFILE=$profileRoot;LOCALAPPDATA=$applicationLocal;APPDATA=$roaming;DOTNET_CLI_TELEMETRY_OPTOUT='1'}
        foreach($key in $clean.Keys){[Environment]::SetEnvironmentVariable($key,$clean[$key],'Process')}
        $arguments='"'+$dll+'" --local-development "'+$settings+'" --dev-operation '+$Operation
        $p=Start-Process -FilePath $dotnet -ArgumentList $arguments -WorkingDirectory $root -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $dev ($Operation+'.log')) -RedirectStandardError (Join-Path $dev ($Operation+'-error.log'))
    } finally {foreach($key in $clean.Keys){[Environment]::SetEnvironmentVariable($key,$null,'Process')};foreach($key in $previous.Keys){[Environment]::SetEnvironmentVariable($key,$previous[$key],'Process')}}
    if($Background){$p.Id | Set-Content (Join-Path $dev 'api.pid');return}
    $handle=$p.Handle;if(-not $p.WaitForExit(180000)){Stop-Process -Id $p.Id;throw "Owned development $Operation timed out"};$p.Refresh();if($p.ExitCode -ne 0){throw "Development $Operation failed; inspect .local/first10-dev/$Operation-error.log (credentials withheld)."}
}
if($Action -eq 'Reset') {
    if($ConfirmReset -ne 'RESET GROUDEAL FIRST10 DEV'){throw 'Reset requires -ConfirmReset "RESET GROUDEAL FIRST10 DEV"; no data changed.'}
    if(Test-Path $dev){StopOwned;$archive=[IO.Path]::GetFullPath((Join-Path $local ('first10-dev-archived-'+[Guid]::NewGuid().ToString('N'))));if(-not $archive.StartsWith($local+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Unsafe archive target'};Move-Item -LiteralPath $dev -Destination $archive;'Owned development data archived; run Start for a new fixture.'};return
}
if($Action -eq 'Stop'){if(Test-Path $dev){StopOwned};return}
if($Action -eq 'Status'){if(OwnedApi){Health | Select-Object status,database,role,pendingMigrations,workersEnabled,checkoutEnabled}else{'Development API is stopped; no services changed.'};return}
foreach($file in @($dotnet,(Join-Path $bin 'initdb.exe'),(Join-Path $bin 'pg_ctl.exe'))){if(-not(Test-Path $file)){throw "Required local executable is unavailable: $file"}}
if(OwnedApi){if($RefreshCampaigns){$p=OwnedApi;Stop-Process -Id $p.ProcessId;Remove-Item -LiteralPath (Join-Path $dev 'api.pid')}else{Health | Select-Object status,database,role,pendingMigrations;'Already running; no duplicate seed or process created.';return}}
$probe=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,5028)
try{$probe.Start()}catch{$owners=Get-NetTCPConnection -LocalPort 5028 -State Listen -ErrorAction SilentlyContinue | Select-Object -ExpandProperty OwningProcess;throw "Port 5028 is occupied (PID $owners); no unrelated process was stopped."}finally{$probe.Stop()}
New-Item -ItemType Directory -Force -Path $dev,(Join-Path $dev 'tmp'),(Join-Path $dev 'assets'),(Join-Path $dev 'keys') | Out-Null
if(-not(Test-Path $settings)) {
    if(Test-Path (Join-Path $data 'PG_VERSION')){throw 'Existing data without owned settings; refusing initialization'}
    $listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0);$listener.Start();$pgPort=$listener.LocalEndpoint.Port;$listener.Stop();if($pgPort -in @(5432,55432,5028)){throw 'Excluded PostgreSQL port'}
    function Secret { $bytes=New-Object byte[] 32;$r=[Security.Cryptography.RandomNumberGenerator]::Create();try{$r.GetBytes($bytes)}finally{$r.Dispose()};return [BitConverter]::ToString($bytes).Replace('-','') }
    $ownerPassword=Secret;$runtimePassword=Secret;$cluster=[Guid]::NewGuid().ToString('N')
    $config=@{LocalDevelopment=@{Enabled=$true;ClusterId=$cluster;DataDirectory=$data;AccountPassword=('Aa1!'+(Secret));RefreshCampaigns=$false};ConnectionStrings=@{DevelopmentOwner="Host=127.0.0.1;Port=$pgPort;Database=groudeal_first10_dev;Username=gd_first10_bootstrap;Password=$ownerPassword";Database="Host=127.0.0.1;Port=$pgPort;Database=groudeal_first10_dev;Username=gd_first10_runtime;Password=$runtimePassword"};AllowedHosts='localhost;127.0.0.1';Jwt=@{SigningKey=(Secret);Issuer='groudeal-isolated-development';Audience='groudeal-isolated-client';ExpiryMinutes=30};Operations=@{ReadOnlyVerificationMode=$false;ConfirmationMinutes=60;PickupHours=48};Pilot=@{Enabled=$true;Approved=$false;ServiceAreas=@(@{Id='pune-central';Name='Pune Central';PostalCodes=@('411001')},@{Id='dev-test-west';Name='DEV Synthetic West';PostalCodes=@('411099')})};Payments=@{Enabled=$true;Provider='Sandbox';SandboxEnabled=$true;SandboxWebhookSecret=(Secret)};PhonePe=@{Enabled=$false};Commerce=@{InstantCheckoutEnabled=$false};Media=@{Enabled=$true};DataProtection=@{Persistence='FileSystem';KeyPath=(Join-Path $dev 'keys')};Cors=@{Origins=@('http://localhost:5173','http://127.0.0.1:5173')};Logging=@{LogLevel=@{Default='Warning'}}}
    $config | ConvertTo-Json -Depth 9 | Set-Content -LiteralPath $settings
    # Only this user's ignored development directory holds generated secrets.
    $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    & icacls $dev /inheritance:r /grant:r "*$($sid):(OI)(CI)F" *> (Join-Path $dev 'acl.log');if($LASTEXITCODE -ne 0){throw 'Could not protect development credentials'}
    $pw=Join-Path $dev 'init-password.tmp';[IO.File]::WriteAllText($pw,$ownerPassword)
    try {& (Join-Path $bin 'initdb.exe') -D $data -U gd_first10_bootstrap --auth-host=scram-sha-256 --auth-local=scram-sha-256 --pwfile=$pw --encoding=UTF8 --locale=C *> (Join-Path $dev 'initdb.log');if($LASTEXITCODE -ne 0){throw 'Owned PostgreSQL initialization failed'}} finally {Remove-Item -LiteralPath $pw -ErrorAction SilentlyContinue}
    Add-Content -LiteralPath (Join-Path $data 'postgresql.conf') -Value "`nlisten_addresses='127.0.0.1'`nport=$pgPort`ncluster_name='groudeal_first10_$cluster'"
}
$cfg=Get-Content $settings -Raw | ConvertFrom-Json
if($cfg.LocalDevelopment.DataDirectory -ne $data -or $cfg.ConnectionStrings.DevelopmentOwner -notmatch '^Host=127\.0\.0\.1;Port=[0-9]+;Database=groudeal_first10_dev;Username=gd_first10_bootstrap;'){throw 'Unowned development settings'}
$cfg.LocalDevelopment.RefreshCampaigns=[bool]$RefreshCampaigns;$cfg | ConvertTo-Json -Depth 9 | Set-Content -LiteralPath $settings
$pgRunning=$false;$pgPidFile=Join-Path $data 'postmaster.pid'
if(Test-Path $pgPidFile) {
    $pidLines=Get-Content -LiteralPath $pgPidFile
    if($pidLines.Count -lt 4 -or [IO.Path]::GetFullPath($pidLines[1]) -ne [IO.Path]::GetFullPath($data)){throw 'Unowned PostgreSQL PID file'}
    $pgProcess=Get-CimInstance Win32_Process -Filter ("ProcessId="+[int]$pidLines[0])
    if($pgProcess -and $pgProcess.Name -eq 'postgres.exe' -and $pgProcess.CommandLine.Replace('/','\') -like "*$data*"){$pgRunning=$true}
    else {
        $occupied=@([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners() | Where-Object {$_.Port -eq [int]$pidLines[3]})
        if($occupied.Count){throw 'Expected PostgreSQL port is occupied by an unverified process; refusing recovery'}
        # Only the validated owned data-directory lock is removed, never a process.
        Remove-Item -LiteralPath $pgPidFile
    }
}
if(-not $pgRunning){Pg 'start'}
if(-not $SkipBuild) {
    $prior=@{};foreach($key in @('DOTNET_ROOT','DOTNET_CLI_HOME','TEMP','TMP','NuGetAudit')){$prior[$key]=[Environment]::GetEnvironmentVariable($key)}
    try{$env:DOTNET_ROOT=Split-Path $dotnet;$env:DOTNET_CLI_HOME=$local;$env:TEMP=Join-Path $dev 'tmp';$env:TMP=$env:TEMP;$env:NuGetAudit='false'
        & $dotnet restore (Join-Path $root 'GroupBuy.sln') --disable-parallel -m:1 *> (Join-Path $dev 'restore.log');if($LASTEXITCODE -ne 0){throw 'Restore failed'}
        & $dotnet build (Join-Path $root 'GroupBuy.sln') --no-restore -m:1 -p:UseSharedCompilation=false *> (Join-Path $dev 'build.log');if($LASTEXITCODE -ne 0){throw 'Build failed'}
    }finally{foreach($key in $prior.Keys){[Environment]::SetEnvironmentVariable($key,$prior[$key])}}
}
& (Join-Path $PSScriptRoot 'prepare-first10-development-media.ps1')
ApiProcess 'prepare';ApiProcess 'seed';ApiProcess 'run' -Background
$ready=$false;for($i=0;$i -lt 40;$i++){try{[void](Health);$ready=$true;break}catch{Start-Sleep -Milliseconds 500}}
if(-not $ready){throw 'Development host did not become ready; inspect local run logs'}
$developmentHome=Invoke-RestMethod 'http://127.0.0.1:5028/api/v1/discovery/home?postalCode=411001' -TimeoutSec 15
if($developmentHome.trendingDeals.Count -lt 1){throw 'Development home is not populated'}
'Isolated populated backend running at http://127.0.0.1:5028; use PIN 411001 or synthetic test PIN 411099. Credentials remain in ignored protected settings.json.'
