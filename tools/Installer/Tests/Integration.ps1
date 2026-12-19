param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Stage,[string]$Previous)
$ErrorActionPreference='Stop'
$env:MTSX_TEST='1'
$Stage=(Resolve-Path $Stage).Path
$dir=Join-Path ([IO.Path]::GetTempPath()) ('MTSX-тест 例 '+[guid]::NewGuid().ToString('N'))
& "$PSScriptRoot/Fixture.ps1" -Game $Game -Target $dir
$asm="$dir/Mad Games Tycoon 2_Data/Managed/Assembly-CSharp.dll"
$original=(Get-FileHash $asm).Hash
$exe=Join-Path $Stage 'mtsx-core.exe'
$sw=[Diagnostics.Stopwatch]::StartNew()
function Assert-True($ok,$msg){
    if(!$ok){throw "Check failed $msg"}
    Write-Output "PASS $msg" | Out-Host
}
function Invoke-Core($cmd,$mode='install',$ids=@(),$token='',[switch]$Fail,[switch]$Cancel){
    $json=@{cmd=$cmd;root=$dir;mode=$mode;ids=@($ids);token=$token}|ConvertTo-Json -Compress
    $inputLines=@($json)
    if($Cancel){$inputLines+='cancel'}
    $o=$inputLines| & $exe | Select-Object -Last 1|ConvertFrom-Json
    if($Fail){Assert-True ($o.error -and $LASTEXITCODE) "$cmd rejected ($($o.error))";return}
    if($LASTEXITCODE -or !$o.result){throw "$cmd $mode $($o.error)"}
    $o.result
}
function Invoke-Change($mode,$ids=@()){
    $plan=Invoke-Core preview $mode $ids
    $result=Invoke-Core apply $mode $ids $plan.token
    Assert-True $result.done "$mode $($ids -join ' ') files=$($plan.changes.Count)"
    $result
}
Push-Location $Stage
try{
    $catalog=Get-Content catalog.json -Raw|ConvertFrom-Json
    $mods=(Invoke-Core list)
    $alpha=@($mods|Where-Object {$_.item.channel -eq 'alpha'})
    Assert-True ($alpha.Count -eq 1 -and $alpha[0].item.id -eq 'Competition') 'Competition alpha'
    $ids=@($catalog|Select-Object -Skip 3|ForEach-Object id)
    Assert-True ((Invoke-Core inspect).games[0].error -eq $null) 'Unicode game path'
    Set-Content "$dir/steam_appid.txt" '1234'
    Invoke-Core preview -Fail
    Set-Content "$dir/steam_appid.txt" '1342330'
    $byte=[IO.File]::ReadAllBytes($asm)[0]
    $file=[IO.File]::OpenWrite($asm)
    $file.WriteByte(1);$file.Dispose()
    Invoke-Core preview -Fail
    $file=[IO.File]::OpenWrite($asm);$file.WriteByte($byte);$file.Dispose()
    New-Item "$dir/BepInEx" -ItemType Directory|Out-Null
    Invoke-Core preview -Fail
    [IO.Directory]::Delete("$dir/BepInEx")
    $f=[IO.File]::Open($asm,'Open','Read','None')
    try{Invoke-Core preview -Fail}finally{$f.Dispose()}
    $plan=Invoke-Core preview
    Invoke-Core apply install @() $plan.token -Fail -Cancel
    Assert-True ((Get-FileHash $asm).Hash -eq $original -and !(Test-Path "$dir/MgsNative/installed.json")) 'cancel'
    $first=Invoke-Change install
    Assert-True ($first.game.installed -and !$first.game.error) 'first install'
    Invoke-Core apply install @() $plan.token -Fail
    Assert-True ((Invoke-Core preview).changes.Count -eq 0) 'idempotent'
    if($Previous){
        $key='Mad Games Tycoon 2_Data\Managed\Mgs.Player.dll'
        $manifest="$dir/MgsNative/installed.json"
        $state=Get-Content $manifest -Raw|ConvertFrom-Json
        $zip=[IO.Compression.ZipFile]::OpenRead($Previous)
        try{
            [IO.Compression.ZipFileExtensions]::ExtractToFile(
                $zip.GetEntry('Mgs.Player.dll'),"$dir/$key",$true)
        }finally{$zip.Dispose()}
        $state.Files.$key=(Get-FileHash "$dir/$key").Hash
        $state|ConvertTo-Json -Depth 6|Set-Content $manifest
        $result=Invoke-Change update
        Assert-True ($result.game.version -eq $catalog[0].version) 'upgrade old player'
    }
    $result=Invoke-Change install @('CountryEras')
    Assert-True (Test-Path "$dir/mods/Countries/Countries.dll") 'dependency'
    Invoke-Core preview remove @('Countries') -Fail
    $result=Invoke-Change install $ids
    Assert-True ($result.list.Where({$_.installed}).Count -eq $catalog.Count) 'all components'
    Assert-True ((Test-Path "$dir/mods/LiveMarket/series.txt") -and
        (Test-Path "$dir/mods/LiveMarket/games.txt")) 'additional assets'
    $live="$dir/mods/LiveMarket/games.txt"
    Add-Content $live 'User content'
    $result=Invoke-Change remove @('LiveMarket')
    Assert-True ((Test-Path $live) -and !(Test-Path "$dir/mods/LiveMarket/LiveMarket.mgs.dll")) 'preserve edits'
    $result=Invoke-Change undo
    Assert-True (Test-Path "$dir/mods/LiveMarket/LiveMarket.mgs.dll") 'undo'
    $lost="$dir/mods/BetterSpeed/BetterSpeed.mgs.dll"
    [IO.File]::Delete($lost)
    $result=Invoke-Change repair @('BetterSpeed')
    Assert-True (Test-Path $lost) 'repair missing DLL'
    Add-Content $lost 'damaged'
    $modified=(Get-FileHash $lost).Hash
    $result=Invoke-Change install @('BetterSpeed')
    Assert-True ((Get-FileHash $lost).Hash -eq $modified) 'normal mode protects changed DLL'
    $result=Invoke-Change repair @('BetterSpeed')
    Assert-True ((Get-FileHash $lost).Hash -ne $modified) 'repair changed DLL'
    Set-Content "$dir/mods/custom.txt" 'untouched'
    $result=Invoke-Change uninstall
    Assert-True (!(Test-Path "$dir/MgsNative/installed.json") -and
        (Get-FileHash $asm).Hash -eq $original -and (Test-Path "$dir/mods/custom.txt") -and
        (Test-Path $live)) 'restore original and preserve user files'
    Write-Output "Test time $($sw.Elapsed.TotalSeconds) s"
}finally{
    Pop-Location
    $temp=[IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($dir)) -eq $temp.TrimEnd('\') -and
        (Split-Path $dir -Leaf) -match '^MTSX-тест 例 [0-9a-f]{32}$'){
        Remove-Item -LiteralPath $dir -Recurse -Force
    }
}
