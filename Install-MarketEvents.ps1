param([Parameter(Mandatory)][string]$Game, [switch]$Apply, [switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $Game).FullName
$state = "$root/MgsNative"
$backup = "$state/MarketEvents"
$folder = "$root/mods/MarketEvents"
$mod = "$folder/MarketEvents.mgs.dll"
$assembly = "$root/Mad Games Tycoon 2_Data/Managed/Assembly-CSharp.dll"
$manifest = "$state/installed.json"
$stamp = "$state/patched.sha256"
$files = @($assembly, $stamp, $manifest)
function Get-MarketHash($Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash }
function Confirm-MarketState {
    if (!(Test-Path -LiteralPath $manifest)) { throw 'Install MTSXLoader first' }
    foreach ($path in @($backup, $folder, $mod, $stamp, $manifest, $assembly) +
        @(Get-ChildItem -LiteralPath $backup -ErrorAction SilentlyContinue | ForEach-Object FullName)) {
        $item = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if ($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Unexpected link: $path"
        }
    }
    & "$PSScriptRoot/Install-Native.ps1" -Game $root | Out-Null
    if ((Get-Content -LiteralPath $stamp -Raw).Trim() -ne (Get-MarketHash $assembly)) {
        throw 'Loader assembly hash mismatch'
    }
}
Confirm-MarketState
$before = @($files | ForEach-Object { Get-MarketHash $_ })
$info = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
$key = 'mods\MarketEvents\MarketEvents.mgs.dll'
$src = "$PSScriptRoot/examples/MarketEvents/bin/Release/net472/MarketEvents.mgs.dll"
if (!(Test-Path -LiteralPath $src)) { $src = "$PSScriptRoot/player/MarketEvents.mgs.dll" }
if (Test-Path -LiteralPath $backup) {
    $record = Get-Content -LiteralPath "$backup/record.json" -Raw | ConvertFrom-Json
    $expected = $info.Files.$key ?? $record.Mod
    if ($record.Patched -ne $before[0] -or $expected -ne (Get-MarketHash $mod)) {
        throw 'MarketEvents installation has changed'
    }
    foreach ($i in 0..2) {
        if ((Get-MarketHash "$backup/old$i") -ne $record.Original[$i]) { throw 'Backup mismatch' }
    }
    if (!$Uninstall) { Write-Output 'MarketEvents already installed'; return }
    Write-Output "Restore previous loader hook and remove $mod"
} else {
    if ($Uninstall) { throw 'No MarketEvents backup' }
    if (Test-Path -LiteralPath $folder) { throw "Conflict: $folder" }
    $digest = Get-MarketHash $src
    Write-Output "Install $mod ($digest) and add a weekly demand hook"
}
$files
if (!$Apply) { return }
$stage = Join-Path $state ('market-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
$done = 0
$moved = $false
$created = $false
try {
    if ($Uninstall) {
        Copy-Item "$backup/old0" "$stage/new0"
        Copy-Item "$backup/old1" "$stage/new1"
        $info.Files.PSObject.Properties.Remove($key)
        $info.Patched = $record.Original[0]
        if ($before[2] -eq $record.Manifest) { Copy-Item "$backup/old2" "$stage/new2" }
    } else {
        if (Test-Path "$PSScriptRoot/player/MarketBridge.dll") {
            dotnet "$PSScriptRoot/player/MarketBridge.dll" $assembly "$stage/new0"
        } else {
            dotnet run --project "$PSScriptRoot/tools/MarketEvents" -c Release -- $assembly "$stage/new0"
        }
        $info.Files | Add-Member -NotePropertyName $key -NotePropertyValue $digest
        if ($LASTEXITCODE) { throw 'Unsupported gameScript.SellGame' }
        $info.Patched = Get-MarketHash "$stage/new0"
        $info.Patched | Set-Content "$stage/new1" -Encoding ascii
        Copy-Item -LiteralPath $src -Destination "$stage/mod"
        if ((Get-MarketHash "$stage/mod") -ne $digest) { throw 'Mod changed' }
    }
    if (!(Test-Path "$stage/new2")) {
        $info | ConvertTo-Json -Depth 10 | Set-Content "$stage/new2" -Encoding utf8NoBOM
    }
    if (!$Uninstall) {
        @{ Original=$before; Patched=$info.Patched; Mod=$digest; Manifest=(Get-MarketHash "$stage/new2") } |
            ConvertTo-Json | Set-Content "$stage/record.json"
    }
    Confirm-MarketState
    if ($Uninstall) {
        if ((Get-MarketHash $mod) -ne $expected) { throw 'Mod changed' }
        [IO.File]::Move($mod, "$stage/mod")
        $moved = $true
    } else {
        New-Item -ItemType Directory -Path $folder | Out-Null
        $created = $true
    }
    foreach ($i in 0..2) {
        if ((Get-MarketHash $files[$i]) -ne $before[$i]) { throw 'Installation changed' }
        [IO.File]::Replace("$stage/new$i", $files[$i], "$stage/old$i")
        $done++
    }
    if (!$Uninstall) {
        [IO.File]::Move("$stage/mod", $mod)
        $moved = $true
    }
    Confirm-MarketState
    if (!$Uninstall) { [IO.Directory]::Move($stage, $backup) }
} catch {
    if ($moved -and !$Uninstall) { [IO.File]::Move($mod, "$stage/mod") }
    while ($done -gt 0) {
        $done--
        [IO.File]::Replace("$stage/old$done", $files[$done], "$stage/failed$done")
    }
    if ($moved -and $Uninstall) { [IO.File]::Move("$stage/mod", $mod) }
    if ($created -and !(Get-ChildItem $folder -Force)) { [IO.Directory]::Delete($folder) }
    throw
}
if ($Uninstall) {
    foreach ($file in 'old0','old1','old2','record.json') {
        Remove-Item -LiteralPath "$backup/$file"
    }
    foreach ($file in 'old0','old1','old2','mod') { Remove-Item -LiteralPath "$stage/$file" }
    foreach ($dir in $folder,$backup,$stage) {
        if (!(Get-ChildItem -LiteralPath $dir -Force)) { [IO.Directory]::Delete($dir) }
    }
}
Write-Output 'Verified MarketEvents transaction'
