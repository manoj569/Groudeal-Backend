$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$frontend=Join-Path (Split-Path -Parent $root) 'Group-Buying Frontend'
$assets=Join-Path $root '.local/first10-dev/assets'
New-Item -ItemType Directory -Force -Path $assets | Out-Null
if((Test-Path (Join-Path $assets 'sources.json')) -and @(0..8 | Where-Object {-not(Test-Path (Join-Path $assets (('{0:d2}' -f $_)+'.png')))}).Count -eq 0){'Using the nine already prepared local PNG assets.';return}
$oldTemp=$env:TEMP;$oldTmp=$env:TMP
try {
    $env:TEMP=Join-Path $root '.local/first10-dev/tmp';$env:TMP=$env:TEMP;New-Item -ItemType Directory -Force -Path $env:TEMP | Out-Null
    & node (Join-Path $PSScriptRoot 'prepare-first10-media.cjs') $frontend $assets
    if($LASTEXITCODE -ne 0){throw 'Local sample asset conversion failed; no external images were fetched.'}
} finally {$env:TEMP=$oldTemp;$env:TMP=$oldTmp}
