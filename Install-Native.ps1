param([Parameter(Mandatory)][string]$Game,[switch]$Apply,[switch]$Uninstall,[switch]$Upgrade)
$ErrorActionPreference='Stop'
$root=(Get-Item -LiteralPath $Game).FullName
$managed='Mad Games Tycoon 2_Data\Managed'
$original='6E7245D178C4C3213B45E627E89BD4A2051A172357BB439EDC2680892D5CFD8C'
$state=Join-Path $root 'MgsNative'
$manifest=Join-Path $state 'installed.json'
if ($Uninstall -and (Test-Path -LiteralPath "$state/MarketEvents/record.json")) {
    throw 'Remove MarketEvents first with Install-MarketEvents.ps1 -Game $Game -Uninstall -Apply'
}
$dll=Join-Path $root "$managed\Assembly-CSharp.dll"
$player=Join-Path $PSScriptRoot 'artifacts\player'
if(!(Test-Path "$player\Mgs.PlayerBuild.dll")){$player=Join-Path $PSScriptRoot 'player'}
$paths=@("$managed\Mgs.ModApi.dll","$managed\Mgs.Player.dll",'mods\AutoAddons\enabled.flag','mods\Countries\enabled.flag','MgsNative\MTSX.Update.exe',
    'mods\AutoAddons\AutoAddons.dll','mods\Countries\Countries.dll')
$adopt=$false
$eras='mods\CountryEras\CountryEras.mgs.dll'
$paths+=$eras
function Get-Digest([string]$File){(Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash}
function Assert-Closed {
    if(Get-Process 'Mad Games Tycoon 2' -ErrorAction SilentlyContinue){throw 'Close Mad Games Tycoon 2 first'}
}
Assert-Closed
if(!(Test-Path -LiteralPath "$root\Mad Games Tycoon 2.exe") -or
    (Get-Content -LiteralPath "$root\steam_appid.txt" -Raw).Trim() -ne '1342330'){throw 'Unexpected Steam game'}
foreach($rel in @('.','Mad Games Tycoon 2_Data',$managed,'mods','mods\AutoAddons','mods\Countries','mods\CountryEras',
    'MgsNative','MgsNative\patched.sha256','MgsNative\original.bin','MgsNative\installed.json',"$managed\Assembly-CSharp.dll")+$paths){
    $item=Get-Item -LiteralPath (Join-Path $root $rel) -Force -ErrorAction SilentlyContinue
    if($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Unexpected link $rel"}
}
$hash=Get-Digest $dll
if(Test-Path -LiteralPath $manifest){
    $info=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json
    if((Get-Digest "$state\original.bin") -ne $original){throw 'Backup mismatch'}
    if($hash -notin @($info.Patched,$original)){throw 'Game updated. No files replaced.'}
    if($Upgrade -and !$info.Files.$eras -and (Test-Path -LiteralPath "$root\$eras")){
        $old=Get-Digest "$root\$eras"
        if($old -in @('887BF0884091163DAB61E2B6018D97B62C91657F9B449A0297A5780958A1E110',
            (Get-Digest "$player\CountryEras.mgs.dll"))){
            $info.Files|Add-Member -NotePropertyName $eras -NotePropertyValue $old -Force
            $adopt=$true
        }
    }
    foreach($rel in $paths){
        $file=Join-Path $root $rel
        if($rel -eq $eras -and !$info.Files.$eras -and !$Upgrade){continue}
        if((Test-Path -LiteralPath $file) -and (Get-Digest $file) -ne $info.Files.$rel){
            throw "Modified after installation: $rel"
        }
    }
    if($Upgrade){
        if($Uninstall -or $hash -ne $info.Patched){throw 'Expected active installation'}
        $changed=@("$managed\Mgs.Player.dll",'MgsNative\MTSX.Update.exe',
            'mods\AutoAddons\AutoAddons.dll','mods\Countries\Countries.dll')
        if($info.Files.($changed[2]) -or $info.Files.($changed[3])){
            $changed=$changed[0..1]
        }
        if($adopt -or !$info.Files.$eras){$changed+=$eras}
        $api="$managed\Mgs.ModApi.dll"
        if($info.Files.$api -ne (Get-Digest "$player\Mgs.ModApi.dll")){$changed+=$api}
        $installed=[version](Get-Item "$root\$managed\Mgs.Player.dll").VersionInfo.FileVersion
        $candidate=[version](Get-Item "$player\Mgs.Player.dll").VersionInfo.FileVersion
        if($installed -gt $candidate){throw 'Installed loader is newer'}
        foreach($rel in $changed){
            $src=Join-Path $player (Split-Path $rel -Leaf)
            if(!(Test-Path -LiteralPath $src -PathType Leaf)){throw "Missing $src"}
            if($rel -ne $eras -and $rel.StartsWith('mods') -and !(Test-Path (Split-Path "$root\$rel"))){
                throw "Missing mod directory for $rel"
            }
        }
        Write-Output 'Update loader and install missing module layout'
        $changed
        if(!$Apply){return}
        Assert-Closed
        $backup=Join-Path $state ('migration-'+[guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $backup|Out-Null
        $added=@()
        $replaced=@()
        $create=$changed -contains $eras -and !(Test-Path "$root\mods\CountryEras")
        try {
            if($create){New-Item -ItemType Directory "$root\mods\CountryEras"|Out-Null}
            foreach($rel in $changed){
                $leaf=Split-Path $rel -Leaf
                $path=Join-Path $root $rel
                $temp=Join-Path $backup "$leaf.new"
                [IO.File]::Copy("$player\$leaf",$temp)
                $digest=Get-Digest $temp
                if($info.Files.$rel){
                    if((Get-Digest $path) -ne $info.Files.$rel){throw "Changed $rel"}
                    [IO.File]::Replace($temp,$path,"$backup\$leaf")
                    $replaced+=$rel
                }else{
                    [IO.File]::Move($temp,$path)
                    $added+=$rel
                }
                $info.Files|Add-Member -NotePropertyName $rel -NotePropertyValue $digest -Force
                if((Get-Digest $path) -ne $digest){throw "Write failed $rel"}
            }
            $info|ConvertTo-Json|Set-Content "$backup\new.json"
            Get-FileHash "$backup\new.json"|ConvertTo-Json|Set-Content "$backup\hash.json"
            Assert-Closed
            [IO.File]::Replace("$backup\new.json",$manifest,"$backup\installed.json")
        }catch{
            foreach($rel in $replaced){
                $leaf=Split-Path $rel -Leaf
                [IO.File]::Replace("$backup\$leaf","$root\$rel","$backup\$leaf.failed")
            }
            foreach($rel in $added){Remove-Item -LiteralPath "$root\$rel"}
            if($create){[IO.Directory]::Delete("$root\mods\CountryEras")}
            throw
        }
        Write-Output $backup
        return
    }
    if(!$Uninstall){
        if($hash -ne $info.Patched -or !(Test-Path "$root\$managed\Mgs.Player.dll") -or
            !(Test-Path "$root\$managed\Mgs.ModApi.dll")){throw 'Incomplete installation. Run -Uninstall -Apply first.'}
        Write-Output 'Already installed'
        return
    }
    Write-Output 'Restore original assembly and remove tracked SDK files. Keep custom mods.'
    if(!$Apply){return}
    if($hash -ne $original){
        $temp=Join-Path $state ([guid]::NewGuid().ToString())
        [IO.File]::Copy("$state\original.bin",$temp)
        [IO.File]::Replace($temp,$dll,"$state\removed.bin")
    }
    foreach($rel in $paths){
        if(!$info.Files.$rel){continue}
        $file=Join-Path $root $rel
        if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
    }
    foreach($name in 'removed.bin','patched.sha256','installed.json','original.bin'){
        $file=Join-Path $state $name
        if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
    }
    foreach($dir in 'mods\AutoAddons','mods\Countries','mods\CountryEras','mods','MgsNative'){
        $path=Join-Path $root $dir
        if((Test-Path -LiteralPath $path) -and !(Get-ChildItem -LiteralPath $path -Force)){
            [IO.Directory]::Delete($path)
        }
    }
    return
}
if($Uninstall -or $Upgrade){throw 'No tracked installation'}
if($hash -ne $original){throw 'Unsupported game assembly'}
foreach($rel in @('BepInEx','winhttp.dll','doorstop_config.ini','MelonLoader','MgsNative\original.bin','MgsNative\patched.sha256')+$paths){
    if(Test-Path -LiteralPath "$root\$rel"){throw "Conflict: $rel"}
}
Write-Output "RealismMod / Steam 20855306. Back up $dll under MgsNative and install SDK."
$paths
if(!$Apply){return}
$stage=Join-Path $root ('.mgs-'+[guid]::NewGuid().ToString('N'))
$added=@()
$dirs=@()
try {
    dotnet "$player\Mgs.PlayerBuild.dll" "$root\$managed" $stage play agents world
    if($LASTEXITCODE){throw 'Player build failed'}
    [IO.File]::Copy("$player\MTSX.Update.exe","$stage\MTSX.Update.exe")
    foreach($name in 'Countries.dll','AutoAddons.dll','CountryEras.mgs.dll'){
        [IO.File]::Copy("$player\$name","$stage\$name")
    }
    Assert-Closed
    if((Get-Digest $dll) -ne $original){throw 'Assembly changed'}
    foreach($rel in 'MgsNative','mods','mods\AutoAddons','mods\Countries','mods\CountryEras'){
        $path=Join-Path $root $rel
        if(!(Test-Path -LiteralPath $path)){
            New-Item -ItemType Directory -Path $path|Out-Null
            $dirs=@($path)+$dirs
        }
    }
    [IO.File]::Copy($dll,"$state\original.bin")
    $added+="$state\original.bin"
    $files=[ordered]@{}
    $patched=Get-Digest "$stage\Assembly-CSharp.dll"
    foreach($rel in $paths){
        $path=Join-Path $root $rel
        if($rel.EndsWith('.dll') -or $rel.EndsWith('.exe')){[IO.File]::Copy((Join-Path $stage (Split-Path $rel -Leaf)),$path)}
        else{[IO.File]::Open($path,'CreateNew').Dispose()}
        $added+=$path
        $files[$rel]=Get-Digest $path
    }
    $patched|Set-Content -LiteralPath "$state\patched.sha256" -Encoding ascii
    $added+="$state\patched.sha256"
    @{Original=$original;Patched=$patched;Files=$files}|ConvertTo-Json|Set-Content -LiteralPath $manifest
    $added+=$manifest
    Assert-Closed
    [IO.File]::Replace("$stage\Assembly-CSharp.dll",$dll,"$stage\before.bin")
    if((Get-Digest $dll) -ne $patched){throw 'Write verification failed'}
} catch {
    if(Test-Path -LiteralPath "$stage\before.bin"){
        [IO.File]::Replace("$stage\before.bin",$dll,"$stage\failed.bin")
    }
    foreach($path in $added){Remove-Item -LiteralPath $path}
    foreach($dir in $dirs){if(!(Get-ChildItem -LiteralPath $dir -Force)){[IO.Directory]::Delete($dir)}}
    throw
} finally {
    if(Test-Path -LiteralPath $stage){
        $resolved=(Resolve-Path -LiteralPath $stage).Path
        if((Split-Path $resolved) -eq $root -and (Split-Path $resolved -Leaf) -match '^\.mgs-[0-9a-f]{32}$'){
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
