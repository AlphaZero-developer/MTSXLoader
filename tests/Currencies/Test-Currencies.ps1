param([Parameter(Mandatory)][string]$Game, [switch]$Installed,
    [ValidateSet("host","client")][string]$Peer,[int]$Port,[switch]$Built)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$name = 'Mad Games Tycoon 2'
$Game = (Resolve-Path -LiteralPath $Game).Path
$source = Join-Path $Game ("${name}_Data")
$player = Join-Path $root 'artifacts/player'
if (!(Test-Path "$player/Mgs.PlayerBuild.dll")) { $player = Join-Path $root 'player' }
$mod = Join-Path $root 'examples/Currencies'
$checks = $PSScriptRoot
$probe = "CurrencyProbe"
foreach ($dir in $mod, $checks) {
    if ($Built) { break }
    dotnet build $dir -c Release "-p:MgtGame=$Game" --nologo
    if ($LASTEXITCODE) { throw "Build failed in $dir" }
}
$run = Join-Path $root ('artifacts/currency-' + [guid]::NewGuid().ToString('N'))
$data = Join-Path $run "${name}_Data"
$exe = Join-Path $run "$name.exe"
$process = $null
$links = @()
New-Item -ItemType Directory -Path $data -Force | Out-Null
Write-Output $run
try {
    $assembly = "$data/Managed/Assembly-CSharp.dll"
    Copy-Item -LiteralPath "$source/Managed" -Destination "$data/Managed" -Recurse
    if (!$Installed) { Copy-Item "$player/Mgs.Player.dll" "$data/Managed" -Force }
    if ($Peer) { @($Peer,$Port) | Set-Content "$run/network.txt" -Encoding ascii }
    Add-Type -Path "$player/Mono.Cecil.dll"
    $module = [Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new(
        [IO.File]::ReadAllBytes($assembly)))
    try {
        foreach ($guard in 'settingsScript.SaveSettings','savegameScript.Save','mainScript.RenameOldSaves') {
            $type, $method = $guard.Split('.')
            $target = $module.GetType($type).Methods.Where({$_.Name -eq $method})
            if ($target.Count -ne 1 -or $target[0].ReturnType.FullName -ne 'System.Void') {
                throw "Unexpected signature: $guard"
            }
            $target[0].Body.Instructions.Insert(0,
                [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ret))
        }
        $module.Write($assembly)
    } finally { $module.Dispose() }
    foreach ($file in "$name.exe",'UnityPlayer.dll','steam_api.dll','steam_appid.txt') {
    Copy-Item -LiteralPath (Join-Path $Game $file) -Destination $run
    }
    foreach ($file in Get-ChildItem -LiteralPath $source -File) {
        $target = Join-Path $data $file.Name
        if ($file.Length -lt 1000000) { Copy-Item -LiteralPath $file.FullName $target }
        else { New-Item -ItemType HardLink -Path $target -Target $file.FullName | Out-Null }
    }
    foreach ($folder in Get-ChildItem -LiteralPath $source -Directory) {
        if ($folder.Name -eq 'Managed') { continue }
        $links += New-Item -ItemType Junction -Path (Join-Path $data $folder.Name) `
            -Target $folder.FullName
    }
    $links += New-Item -ItemType Junction -Path "$run/MonoBleedingEdge" `
        -Target "$Game/MonoBleedingEdge"
    New-Item -ItemType Directory "$run/MgsNative","$run/mods/Currencies" | Out-Null
    Set-Content -LiteralPath "$run/MgsNative/installed.json" -Value '{}'
    New-Item -ItemType File "$run/MgsNative/offline.flag" | Out-Null
    $dll = "$mod/bin/Release/net472/Currencies.mgs.dll"
    if ($Installed) { $dll = "$Game/mods/Currencies/Currencies.mgs.dll" }
    foreach ($id in 'AutoAddons','Countries','MarketEvents','CountryEras','BetterSpeed') {
        $leaf = if ($id -in 'AutoAddons','Countries') { "$id.dll" } else { "$id.mgs.dll" }
        if (Test-Path "$Game/mods/$id/$leaf") {
            New-Item -ItemType Directory "$run/mods/$id" | Out-Null
            Copy-Item "$Game/mods/$id/$leaf" "$run/mods/$id"
            New-Item -ItemType File "$run/mods/$id/enabled.flag" | Out-Null
        }
    }
    Copy-Item $dll "$run/mods/Currencies"
    Copy-Item "$checks/bin/Release/net472/$probe.mgs.dll" "$run/mods"
    $arguments = '-batchmode -logFile probe.log'
    $process = Start-Process -FilePath $exe -WorkingDirectory $run -WindowStyle Hidden `
        -PassThru -ArgumentList $arguments
    if (!$process.WaitForExit(90000)) {
        if ($process.Path -eq $exe) { $process.Kill(); $process.WaitForExit() }
        throw 'Currency probe timed out'
    }
    $log = Get-Content -LiteralPath "$run/MgsDiagnostics/session.log"
    $log
    if ($process.ExitCode -or !($log -match 'currency-probe: COMPLETE') -or
        ($log -match 'FAIL|Disabled|REJECT|FAULT') -or
        (Select-String -Quiet -Path "$run/probe.log" -Pattern 'Exception:')) {
        throw "Currency probe failed, exit $($process.ExitCode)"
    }
} finally {
    $resolved = (Resolve-Path -LiteralPath $run).Path
    if ($resolved -eq $run -and (Split-Path $resolved) -eq (Join-Path $root 'artifacts') -and
        (Split-Path $resolved -Leaf) -match '^currency-[a-f0-9]{32}$' -and
        !($process -and !$process.HasExited)) {
        foreach ($link in $links) {
            if ($link.LinkType -eq 'Junction' -and $link.Parent.FullName -in $run,$data) {
                $link.Delete()
            }
        }
        if (!(Get-ChildItem -LiteralPath $data -Attributes ReparsePoint)) {
            Remove-Item -LiteralPath $data -Recurse -Force
        }
        foreach ($file in "$name.exe",'UnityPlayer.dll','steam_api.dll','steam_appid.txt') {
            $target = Join-Path $run $file
            if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target }
        }
    }
}
