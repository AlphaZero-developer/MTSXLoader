param([Parameter(Mandatory)][string]$Game, [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Catalog, [Parameter(Mandatory)][string]$OldMod)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$dir = Join-Path $root ("artifacts/speed-upgrade-" + [guid]::NewGuid().ToString('N'))
$state = "$dir/MgsNative"
$managed = 'Mad Games Tycoon 2_Data/Managed'
$key = 'mods\BetterSpeed\BetterSpeed.mgs.dll'
$target = "$dir/$key"
$next = "$Package/player/BetterSpeed.mgs.dll"
foreach ($rel in "$managed/Assembly-CSharp.dll","$managed/Mgs.Player.dll","$managed/Mgs.ModApi.dll",
    'MgsNative/installed.json','MgsNative/MTSX.Update.exe') {
    New-Item -ItemType Directory -Force (Split-Path "$dir/$rel") | Out-Null
    Copy-Item -LiteralPath "$Game/$rel" -Destination "$dir/$rel"
}
New-Item -ItemType Directory (Split-Path $target) | Out-Null
Copy-Item $OldMod $target
New-Item -ItemType File "$dir/speed-upgrade-test.flag" | Out-Null
$info = Get-Content "$state/installed.json" -Raw | ConvertFrom-Json
$info.Files.PSObject.Properties.Remove($key)
$info | ConvertTo-Json -Depth 10 | Set-Content "$state/installed.json"
dotnet build $PSScriptRoot -c Release -v:q
if ($LASTEXITCODE) { throw 'Check build failed' }
Copy-Item "$PSScriptRoot/bin/Release/net472/Check.exe" $state
& "$state/Check.exe" --speed $Catalog $next
if ($LASTEXITCODE) { throw 'Speed upgrade failed' }
$updated = Get-Content "$state/installed.json" -Raw | ConvertFrom-Json
if ($updated.Files.$key -ne (Get-FileHash $next).Hash -or
    (Get-FileHash $target).Hash -ne $updated.Files.$key -or
    (Get-FileHash "$state/BetterSpeed.previous.dll").Hash -ne (Get-FileHash $OldMod).Hash) {
    throw 'Unexpected hashes after upgrade'
}
Write-Output 'PASS standalone BetterSpeed migration and backup'
