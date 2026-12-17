param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$installer = "$root/Install-MarketEvents.ps1"
$dir = Join-Path $root ("artifacts/market-install-" + [guid]::NewGuid().ToString('N'))
$paths = @('Mad Games Tycoon 2_Data/Managed/Assembly-CSharp.dll','MgsNative/installed.json',
    'MgsNative/original.bin','MgsNative/patched.sha256','steam_appid.txt',
    'Mad Games Tycoon 2_Data/Managed/Mgs.Player.dll','Mad Games Tycoon 2_Data/Managed/Mgs.ModApi.dll')
foreach ($rel in $paths) {
    New-Item -ItemType Directory -Force (Split-Path "$dir/$rel") | Out-Null
    Copy-Item -LiteralPath "$Game/$rel" -Destination "$dir/$rel"
}
if (Test-Path "$Game/MgsNative/MarketEvents/record.json") {
    $backup = "$Game/MgsNative/MarketEvents"
    Copy-Item "$backup/old0" "$dir/$($paths[0])" -Force
    Copy-Item "$backup/old1" "$dir/MgsNative/patched.sha256" -Force
    $info = Get-Content "$dir/MgsNative/installed.json" -Raw | ConvertFrom-Json
    $info.Files.PSObject.Properties.Remove('mods\MarketEvents\MarketEvents.mgs.dll')
    $info.Patched = (Get-FileHash "$backup/old0").Hash
    $info | ConvertTo-Json -Depth 10 | Set-Content "$dir/MgsNative/installed.json"
}
$expected = @{}
foreach ($rel in $paths) { $expected[$rel] = (Get-FileHash "$dir/$rel").Hash }
New-Item -ItemType File "$dir/Mad Games Tycoon 2.exe" | Out-Null
New-Item -ItemType Directory "$dir/mods" | Out-Null
function Get-MarketSnapshot {
    (Get-ChildItem -LiteralPath $dir -File -Recurse | Sort-Object FullName |
        ForEach-Object { $_.FullName + (Get-FileHash -LiteralPath $_.FullName).Hash }) -join '|'
}
$initial = Get-MarketSnapshot
& $installer -Game $dir
if ($initial -ne (Get-MarketSnapshot)) { throw 'Preview changed files' }
New-Item -ItemType Directory "$dir/mods/MarketEvents" | Out-Null
try { & $installer -Game $dir -Apply; throw 'Missed conflict' }
catch { if ($_.Exception.Message -notlike 'Conflict:*') { throw } }
[IO.Directory]::Delete("$dir/mods/MarketEvents")
$locked = [IO.File]::OpenRead("$dir/MgsNative/installed.json")
try {
    try { & $installer -Game $dir -Apply; throw 'Expected write failure' }
    catch { if ($_.Exception.Message -notlike '*Replace*') { throw } }
} finally { $locked.Dispose() }
foreach ($rel in $paths) {
    if ($expected[$rel] -ne (Get-FileHash "$dir/$rel").Hash) {
        throw "Failed to restore $rel"
    }
}
if (Test-Path "$dir/mods/MarketEvents") { throw 'Partial mod' }
$before = Get-MarketSnapshot
& $installer -Game $dir -Apply
$installed = Get-MarketSnapshot
& $installer -Game $dir -Apply
if ($installed -ne (Get-MarketSnapshot)) { throw 'Non-idempotent installation' }
& $installer -Game $dir -Uninstall -Apply
if ($before -ne (Get-MarketSnapshot)) { throw 'Rollback mismatch' }
'PASS preview, conflict, failed write, reinstallation and rollback'
