param([Parameter(Mandatory)][string]$Game, [switch]$Preview, [switch]$Installed,
    [switch]$Solo,[switch]$WithoutEras,[switch]$Candidate)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$name = 'Mad Games Tycoon 2'
$Game = (Resolve-Path -LiteralPath $Game).Path
$source = Join-Path $Game ("${name}_Data")
$player = Join-Path $root 'artifacts/player'
if (!(Test-Path "$player/Mgs.PlayerBuild.dll")) { $player = Join-Path $root 'player' }
$mod = Join-Path $root 'examples/CountryEras'
$checks = if ($Solo) { "$root/tests/SoloCountries" } else { $PSScriptRoot }
$probe = if ($Solo) { "SoloProbe" } else { "CountryErasProbe" }
foreach ($dir in $mod, $checks) {
    dotnet build $dir -c Release "-p:MgtGame=$Game" --nologo
    if ($LASTEXITCODE) { throw "Build failed in $dir" }
}
$run = Join-Path $root ('artifacts/eras-' + [guid]::NewGuid().ToString('N'))
$data = Join-Path $run "${name}_Data"
$exe = Join-Path $run "$name.exe"
$process = $null
$links = @()
New-Item -ItemType Directory -Path $data -Force | Out-Null
Write-Output $run
try {
    dotnet "$player/Mgs.PlayerBuild.dll" "$source/Managed" "$data/Managed" probe agents world
    if ($LASTEXITCODE) { throw 'SDK probe build failed' }
    if ($Installed) {
        foreach ($dll in 'Mgs.Player.dll','Mgs.ModApi.dll') {
            Copy-Item -LiteralPath "$source/Managed/$dll" -Destination "$data/Managed" -Force
        }
    }
    # The SDK blocks normal saves. Also skip migration of legacy player files in this session.
    Add-Type -Path "$player/Mono.Cecil.dll"
    $assembly = "$data/Managed/Assembly-CSharp.dll"
    $module = [Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new(
        [IO.File]::ReadAllBytes($assembly)))
    $rename = $module.GetType('mainScript').Methods.Where({$_.Name -eq 'RenameOldSaves'})
    if ($rename.Count -ne 1) { throw 'Unexpected mainScript.RenameOldSaves' }
    $rename[0].Body.Instructions.Insert(0,
        [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ret))
    $module.Write($assembly)
    $module.Dispose()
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
    $eras = if ($Installed -and !$Candidate) { "$Game/mods/CountryEras/CountryEras.mgs.dll" }
        else { "$mod/bin/Release/net472/CountryEras.mgs.dll" }
    if (!$WithoutEras) { Copy-Item -LiteralPath $eras -Destination "$run/mods/CountryEras" }
    Copy-Item "$checks/bin/Release/net472/$probe.mgs.dll" "$run/mods"
    $arguments = '-batchmode -nographics -logFile probe.log'
    if ($Preview) {
        New-Item -ItemType File "$run/preview.flag" | Out-Null
        $arguments = '-batchmode -logFile probe.log'
    }
    $process = Start-Process -FilePath $exe -WorkingDirectory $run -WindowStyle Hidden `
        -PassThru -ArgumentList $arguments
    if (!$process.WaitForExit(45000)) {
        if ($process.Path -eq $exe) { $process.Kill(); $process.WaitForExit() }
        throw 'Country probe timed out'
    }
    $log = Get-Content -LiteralPath "$run/MgsDiagnostics/session.log"
    $log
    if ($process.ExitCode -or !($log -match 'eras-probe: COMPLETE') -or
        ($log -match 'FAIL|Disabled|REJECT|FAULT') -or
        (Select-String -Quiet -Path "$run/probe.log" -Pattern 'Exception:')) {
        throw 'Country probe failed'
    }
} finally {
    $resolved = (Resolve-Path -LiteralPath $run).Path
    if ($resolved -eq $run -and (Split-Path $resolved) -eq (Join-Path $root 'artifacts') -and
        (Split-Path $resolved -Leaf) -match '^eras-[a-f0-9]{32}$' -and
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
