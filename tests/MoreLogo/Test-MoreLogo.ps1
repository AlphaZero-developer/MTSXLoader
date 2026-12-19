param(
    [Parameter(Mandatory)][string]$Game,
    [switch]$WithSdkMods,
    [switch]$Installed,
    [string]$MenuPlayer,
    [string]$RuntimeDirectory,
    [switch]$MenuOnline,
    [switch]$Campaign,
    [string]$ExtraMod,
    [string]$TestAssembly,
    [string]$CampaignChecks
)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$Game = (Resolve-Path -LiteralPath $Game).Path
$title = 'Mad Games Tycoon 2'
$source = Join-Path $Game "${title}_Data"
$mod = Join-Path $root 'examples/MoreLogo'
$projects = @($PSScriptRoot)
$modDll = Join-Path $mod 'bin/Release/net472/MoreLogo.mgs.dll'
if ($Installed) {
    $mods = Join-Path $Game 'mods'
    $modDll = Join-Path $mods 'MoreLogo/MoreLogo.mgs.dll'
    foreach ($path in $mods, "$mods/MoreLogo", $modDll) {
        if ((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Unexpected link: $path"
        }
    }
    foreach ($flag in "$mods/safe-mode.flag", "$mods/MoreLogo/disabled.flag",
        "$mods/MoreLogo/safe-mode.flag", "$modDll.disabled") {
        if (Test-Path -LiteralPath $flag) { throw "More Logo disabled by $flag" }
    }
    $state = Get-Content -LiteralPath "$Game/MgsNative/installed.json" -Raw | ConvertFrom-Json
    if ((Get-FileHash -LiteralPath "$source/Managed/Assembly-CSharp.dll").Hash -ne $state.Patched) {
        throw 'Game assembly does not match MTSXLoader installation'
    }
} else {
    $projects = @($mod, $PSScriptRoot)
}
if ($CampaignChecks) { $CampaignChecks = (Resolve-Path -LiteralPath $CampaignChecks).Path }
foreach ($dir in $projects) {
    dotnet build $dir -c Release "-p:MgtGame=$Game" "-p:ExtraChecks=$CampaignChecks" --nologo -v:q
    if ($LASTEXITCODE) { throw "Build failed in $dir" }
}
$cecil = Join-Path $root 'artifacts/player/Mono.Cecil.dll'
if (!(Test-Path -LiteralPath $cecil)) { $cecil = Join-Path $root 'player/Mono.Cecil.dll' }
Add-Type -Path $cecil
$run = Join-Path $root ('artifacts/logos-' + [guid]::NewGuid().ToString('N'))
$data = Join-Path $run "${title}_Data"
$exe = Join-Path $run "$title.exe"
$process = $null
$links = @()
$playerFiles = @("$title.exe",'UnityPlayer.dll','steam_api.dll','steam_appid.txt')
New-Item -ItemType Directory -Path $data,"$run/profile","$run/mods/MoreLogo","$run/MgsNative" |
    Out-Null
Write-Output $run
try {
    Copy-Item -LiteralPath "$source/Managed" -Destination "$data/Managed" -Recurse
    if ($RuntimeDirectory) {
        foreach ($file in 'Mgs.Player.dll','Mgs.ModApi.dll') {
            Copy-Item -LiteralPath "$RuntimeDirectory/$file" -Destination "$data/Managed/$file"
        }
    }
    if ($MenuPlayer) {
        Copy-Item -LiteralPath $MenuPlayer -Destination "$data/Managed/Mgs.Player.dll"
    }
    if ($TestAssembly) {
        Copy-Item -LiteralPath $TestAssembly -Destination "$data/Managed/Assembly-CSharp.dll"
    }
    & "$PSScriptRoot/Profile/Set-TestProfile.ps1" -Run $run -Campaign:$Campaign
    foreach ($file in $playerFiles) { Copy-Item -LiteralPath "$Game/$file" -Destination $run }
    foreach ($file in Get-ChildItem -LiteralPath $source -File) {
        $path = Join-Path $data $file.Name
        if ($file.Length -lt 1000000) { Copy-Item -LiteralPath $file.FullName $path }
        else { New-Item -ItemType HardLink -Path $path -Target $file.FullName | Out-Null }
    }
    foreach ($dir in Get-ChildItem -LiteralPath $source -Directory) {
        if ($dir.Name -eq 'Managed') { continue }
        $path = Join-Path $data $dir.Name
        $links += New-Item -ItemType Junction -Path $path -Target $dir.FullName
    }
    $links += New-Item -ItemType Junction -Path "$run/MonoBleedingEdge" `
        -Target "$Game/MonoBleedingEdge"
    Set-Content -LiteralPath "$run/MgsNative/installed.json" -Value '{}'
    New-Item -ItemType File -Path "$run/MgsNative/offline.flag" | Out-Null
    if ($ExtraMod) {
        $extra = Get-Item -LiteralPath $ExtraMod
        $folder = Join-Path "$run/mods" $extra.Name
        New-Item -Path $folder -ItemType Directory | Out-Null
        Get-ChildItem -LiteralPath $extra.FullName -File | Copy-Item -Destination $folder
    }
    if ($WithSdkMods) {
        $state = Get-Content -LiteralPath "$Game/MgsNative/installed.json" -Raw | ConvertFrom-Json
        foreach ($id in 'AutoAddons','Countries','CountryEras','BetterSpeed',
            'MarketEvents','Currencies') {
            $name = if ($id -in 'AutoAddons','Countries') { "$id.dll" } else { "$id.mgs.dll" }
            $key = "mods\$id\$name"
            $file = Join-Path $Game $key
            if ((Get-FileHash -LiteralPath $file).Hash -ne $state.Files.$key) {
                throw "Unexpected assembly $key"
            }
            New-Item -ItemType Directory -Path "$run/mods/$id" | Out-Null
            Copy-Item -LiteralPath $file -Destination "$run/mods/$id"
            if (Test-Path -LiteralPath "$Game/mods/$id/enabled.flag") {
                New-Item -ItemType File -Path "$run/mods/$id/enabled.flag" | Out-Null
            }
        }
    }
    $hash = (Get-FileHash -LiteralPath $modDll).Hash
    $copy = Copy-Item -LiteralPath $modDll -Destination "$run/mods/MoreLogo" -PassThru
    if ((Get-FileHash -LiteralPath $copy.FullName).Hash -ne $hash) {
        throw 'More Logo test copy differs from the original'
    }
    Write-Output "More Logo $modDll SHA256 $hash"
    if ($MenuPlayer) {
        foreach ($flag in 'probe','menu') { New-Item -ItemType File "$run/$flag.flag" | Out-Null }
        foreach ($id in 'EnginePort','PerkFilter') {
            $file = "$Game/mods/$id/$id.mgs.dll"
            if (Test-Path -LiteralPath $file) {
                New-Item -ItemType Directory "$run/mods/$id" | Out-Null
                Copy-Item -LiteralPath $file -Destination "$run/mods/$id"
            }
        }
        if ($MenuOnline) {
            $helper = 'MgsNative\MTSX.Update.exe'
            Copy-Item -LiteralPath "$Game/$helper" -Destination "$run/$helper"
            $files = @{}
            foreach ($rel in $helper,"${title}_Data\Managed\Mgs.Player.dll",
                "${title}_Data\Managed\Mgs.ModApi.dll") {
                $files[$rel] = (Get-FileHash -LiteralPath "$run/$rel").Hash
            }
            $patch = (Get-FileHash -LiteralPath "$data/Managed/Assembly-CSharp.dll").Hash
            @{Patched=$patch;Files=$files} | ConvertTo-Json | Set-Content "$run/MgsNative/installed.json"
            Remove-Item -LiteralPath "$run/MgsNative/offline.flag"
        }
        $process = Start-Process -FilePath $exe -WorkingDirectory $run -WindowStyle Hidden `
            -PassThru -ArgumentList '-batchmode -screen-width 1600 -screen-height 900 -logFile menu.log'
        if (!$process.WaitForExit(90000)) {
            if ($process.Path -eq $exe) { $process.Kill(); $process.WaitForExit() }
            throw 'Menu timeout'
        }
        Get-Content "$run/probe.txt"
        if (!(Select-String -Quiet -LiteralPath "$run/probe.txt" -Pattern '^COMPLETE$')) {
            throw 'Menu probe failed'
        }
        return
    }
    Copy-Item "$PSScriptRoot/bin/Release/net472/LogoProbe.mgs.dll" "$run/mods"
    $stages = if ($Campaign) { 'create', 'load', 'reload' } else { 'picker' }
    $save = Join-Path $run 'profile/savegame1.sav'
    foreach ($stage in $stages) {
        $argsList = "-batchmode -screen-width 1600 -screen-height 900 -logFile $stage.log"
        $argsList += " -logoStage $stage"
        $process = Start-Process -FilePath $exe -WorkingDirectory $run -WindowStyle Hidden `
            -PassThru -ArgumentList $argsList
        if (!$process.WaitForExit(120000)) {
            if ($process.Path -eq $exe) { $process.Kill(); $process.WaitForExit() }
            throw "More Logo probe timed out: $stage"
        }
        $journal = "$run/MgsDiagnostics/session.log"
        Copy-Item -LiteralPath $journal -Destination "$run/$stage-session.log"
        $log = Get-Content -LiteralPath $journal
        $log | Where-Object { $_ -match 'logo-probe:|mgs.more-logo:|SUMMARY|FAIL|REJECT|FAULT' }
        if ($process.ExitCode -or !($log -match 'logo-probe: COMPLETE') -or
            ($log -match 'FAIL|DISABLED|REJECT|FAULT') -or
            !($log -match 'SUMMARY errors=0 pending=0') -or
            (Select-String -Quiet -LiteralPath "$run/$stage.log" -Pattern 'Exception:')) {
            throw "More Logo probe failed: $stage, exit $($process.ExitCode)"
        }
        if ($Campaign) {
            if ($stage -eq 'create') { $savedHash = (Get-FileHash -LiteralPath $save).Hash }
            if ((Get-FileHash -LiteralPath $save).Hash -ne $savedHash) {
                throw 'Test save changed after loading'
            }
            Write-Output "$stage save SHA256 $savedHash"
        }
    }
} finally {
    $resolved = (Resolve-Path -LiteralPath $run).Path
    if ($resolved -eq $run -and (Split-Path $resolved) -eq (Join-Path $root 'artifacts') -and
        (Split-Path $resolved -Leaf) -match '^logos-[a-f0-9]{32}$' -and
        !($process -and !$process.HasExited)) {
        foreach ($link in $links) {
            if ($link.LinkType -eq 'Junction' -and $link.Parent.FullName -in $run,$data) {
                $link.Delete()
            }
        }
        if ((Resolve-Path -LiteralPath $data).Path -eq (Join-Path $resolved "${title}_Data") -and
            !(Get-ChildItem -LiteralPath $data -Recurse -Attributes ReparsePoint)) {
            Remove-Item -LiteralPath $data -Recurse -Force
        }
        foreach ($file in $playerFiles) {
            $target = Join-Path $run $file
            if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target }
        }
    }
}
