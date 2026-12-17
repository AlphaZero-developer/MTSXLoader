param([Parameter(Mandatory)][string]$Game, [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Catalog)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$dir = Join-Path $root ("artifacts/market-upgrade-" + [guid]::NewGuid().ToString('N'))
$state = "$dir/MgsNative"
$managed = 'Mad Games Tycoon 2_Data/Managed'
$key = 'mods\MarketEvents\MarketEvents.mgs.dll'
$target = "$dir/$key"
$next = "$Package/player/MarketEvents.mgs.dll"
$record = Get-Content "$Game/MgsNative/MarketEvents/record.json" -Raw | ConvertFrom-Json
$old = "$Game/$key"
if ((Get-FileHash $old).Hash -ne $record.Mod) { $old = "$Game/MgsNative/MarketEvents.previous.dll" }
if ((Get-FileHash $old).Hash -ne $record.Mod) { throw 'Expected initial MarketEvents build' }
foreach ($rel in "$managed/Assembly-CSharp.dll","$managed/Mgs.Player.dll","$managed/Mgs.ModApi.dll",
    'steam_appid.txt','MgsNative/installed.json','MgsNative/original.bin','MgsNative/patched.sha256',
    'MgsNative/MTSX.Update.exe','MgsNative/MarketEvents/record.json',
    'MgsNative/MarketEvents/old0','MgsNative/MarketEvents/old1','MgsNative/MarketEvents/old2') {
    New-Item -ItemType Directory -Force (Split-Path "$dir/$rel") | Out-Null
    Copy-Item -LiteralPath "$Game/$rel" -Destination "$dir/$rel"
}
New-Item -ItemType Directory (Split-Path $target) | Out-Null
Copy-Item $old $target
New-Item -ItemType File "$dir/Mad Games Tycoon 2.exe","$dir/market-upgrade-test.flag" | Out-Null
$info = Get-Content "$state/installed.json" -Raw | ConvertFrom-Json
$info.Files.PSObject.Properties.Remove($key)
$info | ConvertTo-Json -Depth 10 | Set-Content "$state/installed.json"
& "$Package/Install-Native.ps1" -Game $dir -Upgrade -Apply
dotnet build $PSScriptRoot -c Release -v:q
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item "$PSScriptRoot/bin/Release/net472/Check.exe" $state
& "$state/Check.exe" --market $Catalog $next
if ($LASTEXITCODE) { throw 'Upgrade failed' }
$updated = Get-Content "$state/installed.json" -Raw | ConvertFrom-Json
if ($updated.Files.$key -ne (Get-FileHash $next).Hash -or
    (Get-FileHash $target).Hash -ne $updated.Files.$key -or
    (Get-FileHash "$state/MarketEvents.previous.dll").Hash -ne $record.Mod) {
    throw 'Unexpected hashes after upgrade'
}
& "$Package/Install-MarketEvents.ps1" -Game $dir -Uninstall -Apply
$after = Get-Content "$state/installed.json" -Raw | ConvertFrom-Json
if ($after.Files.$key -or (Test-Path $target) -or $after.Patched -ne $record.Original[0] -or
    $after.Files.'MgsNative\MTSX.Update.exe' -ne $updated.Files.'MgsNative\MTSX.Update.exe') {
    throw 'Unexpected rollback'
}
'PASS upgrade from standalone 1.0.0, backup and rollback'
