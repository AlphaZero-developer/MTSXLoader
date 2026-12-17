param([Parameter(Mandatory)][string]$Game, [switch]$Installed,
    [switch]$WithoutEras,[switch]$Baseline,
    [ValidateSet('host','client')][string]$Peer,[int]$Port,[switch]$Built,
    [string]$OldHelper,[string]$Catalog,[string]$LegacyPlayer)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$name = 'Mad Games Tycoon 2'
$Game = (Resolve-Path -LiteralPath $Game).Path
$source = Join-Path $Game ("${name}_Data")
$player = Join-Path $root 'artifacts/player'
if (!(Test-Path "$player/Mgs.PlayerBuild.dll")) { $player = Join-Path $root 'player' }
$mod = Join-Path $root 'examples/MarketEvents'
$checks = $PSScriptRoot
$probe = "MarketProbe"
foreach ($dir in $mod, $checks) {
    if ($Built) { break }
    dotnet build $dir -c Release "-p:MgtGame=$Game" --nologo
    if ($LASTEXITCODE) { throw "Build failed in $dir" }
}
$run = Join-Path $root ('artifacts/market-' + [guid]::NewGuid().ToString('N'))
$data = Join-Path $run "${name}_Data"
$exe = Join-Path $run "$name.exe"
$process = $null
$links = @()
New-Item -ItemType Directory -Path $data -Force | Out-Null
Write-Output $run
try {
    $assembly = "$data/Managed/Assembly-CSharp.dll"
    if ($Installed) {
        Copy-Item -LiteralPath "$source/Managed" -Destination "$data/Managed" -Recurse
    } else {
        dotnet "$player/Mgs.PlayerBuild.dll" "$source/Managed" "$data/Managed" probe agents world
        if ($LASTEXITCODE) { throw 'SDK probe build failed' }
        dotnet run --project "$root/tools/MarketEvents" -c Release -- $assembly "$assembly.new"
        if ($LASTEXITCODE) { throw 'Bridge failed' }
        [IO.File]::Move("$assembly.new",$assembly,$true)
    }
    # Disable profile writes only in the isolated copy. Leave SellGame as installed.
    Add-Type -Path "$player/Mono.Cecil.dll"
    $module = [Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new(
        [IO.File]::ReadAllBytes($assembly)))
    try {
        if ('MgsWeeklyDemand' -notin $module.GetType('gameScript').Fields.Name) {
            throw 'Missing demand hook'
        }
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
    New-Item -ItemType Directory "$run/MgsNative","$run/mods/CountryEras" | Out-Null
    Set-Content -LiteralPath "$run/MgsNative/installed.json" -Value '{}'
    New-Item -ItemType File "$run/MgsNative/offline.flag" | Out-Null
    foreach ($feature in 'Countries','AutoAddons') {
        New-Item -ItemType Directory "$run/mods/$feature" | Out-Null
        New-Item -ItemType File "$run/mods/$feature/enabled.flag" | Out-Null
        $dll = if ($Installed) { "$Game/mods/$feature/$feature.dll" }
            else { "$player/$feature.dll" }
        if (Test-Path -LiteralPath $dll) {
            Copy-Item -LiteralPath $dll -Destination "$run/mods/$feature"
        }
    }
    $events = "$mod/bin/Release/net472/MarketEvents.mgs.dll"
    if ($Installed) { $events = "$Game/mods/MarketEvents/MarketEvents.mgs.dll" }
    New-Item -ItemType Directory "$run/mods/MarketEvents" | Out-Null
    if ($Baseline) { New-Item -ItemType File "$run/baseline.flag" | Out-Null }
    else { Copy-Item $events "$run/mods/MarketEvents" }
    $eras = "$Game/mods/CountryEras/CountryEras.mgs.dll"
    if (!$Installed -and (Test-Path "$player/CountryEras.mgs.dll")) {
        $eras = "$player/CountryEras.mgs.dll"
    }
    if (!$WithoutEras) { Copy-Item -LiteralPath $eras -Destination "$run/mods/CountryEras" }
    Copy-Item "$checks/bin/Release/net472/$probe.mgs.dll" "$run/mods"
    if ($Peer) { @($Peer, $Port) | Set-Content "$run/network.txt" -Encoding ascii }
    if ($LegacyPlayer) {
        Copy-Item $LegacyPlayer "$run/MgsNative/previous.dll"
        $files = @{ 'Mad Games Tycoon 2_Data\Managed\Mgs.Player.dll' =
            (Get-FileHash "$data/Managed/Mgs.Player.dll").Hash }
        foreach ($id in 'AutoAddons','Countries') {
            $marker = "mods\$id\enabled.flag"
            $files[$marker] = (Get-FileHash "$run/$marker").Hash
            Remove-Item -LiteralPath "$run/mods/$id/$id.dll"
        }
        @{ Files=$files } | ConvertTo-Json | Set-Content "$run/MgsNative/installed.json"
    }
    if ($OldHelper) {
        $test = New-Item -ItemType Directory "$run/updater-test"
        $updater = "$root/tests/Updater"
        dotnet build $updater -c Release -v:q
        if ($LASTEXITCODE) { throw 'Updater checks build failed' }
        Copy-Item $OldHelper "$test/old.exe"
        Copy-Item "$player/MTSX.Update.exe" "$test/new.exe"
        & "$updater/bin/Release/net472/Check.exe" --stage $Catalog "$test/new.exe" $test
        if ($LASTEXITCODE) { throw 'Staging failed' }
    }
    $arguments = '-batchmode -logFile probe.log'
    $process = Start-Process -FilePath $exe -WorkingDirectory $run -WindowStyle Hidden `
        -PassThru -ArgumentList $arguments
    if (!$process.WaitForExit(90000)) {
        if ($process.Path -eq $exe) { $process.Kill(); $process.WaitForExit() }
        throw 'Market probe timed out'
    }
    $log = Get-Content -LiteralPath "$run/MgsDiagnostics/session.log"
    if ($LegacyPlayer -and !($log -match 'MENU .*AutoAddons .*Countries ')) {
        throw 'Missing 0.21 modules'
    }
    $log
    if ($process.ExitCode -or !($log -match 'market-probe: COMPLETE') -or
        ($log -match 'FAIL|Disabled|REJECT|FAULT') -or
        (Select-String -Quiet -Path "$run/probe.log" -Pattern 'Exception:')) {
        throw "Market probe failed, exit $($process.ExitCode)"
    }
} finally {
    $resolved = (Resolve-Path -LiteralPath $run).Path
    if ($resolved -eq $run -and (Split-Path $resolved) -eq (Join-Path $root 'artifacts') -and
        (Split-Path $resolved -Leaf) -match '^market-[a-f0-9]{32}$' -and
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
