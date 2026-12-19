param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
$gameRoot=(Resolve-Path -LiteralPath $Game).Path
Set-Location $root
New-Item -ItemType Directory -Force -Path "$Stage/Bridge","$Stage/packages",
    'tools/Installer/Bridge/obj' | Out-Null
$code = "using Mono.Cecil;`nusing Mono.Cecil.Cil;`nusing Mono.Cecil.Rocks;`nusing static Mono.Cecil.Cil.OpCodes;`ninternal static class Hooks {"
foreach($name in 'Market','Economy'){
    $dir=if($name -eq 'Market'){'MarketEvents'}else{'Economy'}
    $body=Get-Content "tools/$dir/Program.cs" | Select-Object -Skip 4
    $code+="`ninternal static void $name(string[] args) {`n"+($body -join "`n")+"`n}"
}
Set-Content tools/Installer/Bridge/obj/Hooks.g.cs ($code+"`n}") -Encoding utf8
function Build-Assembly($project){
    dotnet build $project -c Release "-p:MgtGame=$gameRoot" -v:q --nologo
    if($LASTEXITCODE){throw "Build failed $project"}
}
Build-Assembly tools/Installer/Bridge
Build-Assembly src/Runtime/Player
$bin='bin/Release/net472'
Copy-Item tools/Installer/Bridge/$bin/Bridge.exe*,tools/Installer/Bridge/$bin/Mono.Cecil*.dll,
    src/Runtime/Player/$bin/Mgs.Player.dll,src/Runtime/Player/$bin/Mgs.ModApi.dll "$Stage/Bridge"
Copy-Item docs/Mono.Cecil-LICENSE.txt,docs/flag-icons-LICENSE.txt,docs/Unicode-LICENSE.txt $Stage
$catalog=@()
$managed='Mad Games Tycoon 2_Data\Managed'
function Add-Component($id,$title,$path,$key,$extra=@()){
    $file=Get-Item -LiteralPath $path
    $v=[version]$file.VersionInfo.FileVersion
    $items=@()
    foreach($part in @($file.Name)+$extra){
        $src=Join-Path $file.Directory $part
        $rel=if($part -eq $file.Name){$key}else{"mods\$id\$part"}
        $hash=(Get-FileHash $src).Hash
        $items+=@{key=$rel;hash=$hash;size=(Get-Item $src).Length}
        if(!$key.StartsWith($managed)){Copy-Item $src "$Stage/packages/$hash"}
    }
    $channel=if($id -eq 'Competition'){'alpha'}else{'stable'}
    $script:catalog+=@{id=$id;title=$title;version=$v.ToString(3);files=$items;channel=$channel}
}
Add-Component MTSXLoader 'Загрузчик и меню управления модами' "$Stage/Bridge/Mgs.Player.dll" "$managed\Mgs.Player.dll"
Add-Component Mgs.ModApi 'Общий интерфейс для модов' "$Stage/Bridge/Mgs.ModApi.dll" "$managed\Mgs.ModApi.dll"
Add-Component MTSXUpdater 'Проверка подписанных обновлений' "tools/Updater/$bin/MTSX.Update.exe" 'MgsNative\MTSX.Update.exe'
$mods=[ordered]@{
 AutoAddons='Автоматическая очередь дополнений'
 Countries='Дополнительные страны и флаги'
 CountryEras='Исторические изменения стран'
 MarketEvents='Кризисы и изменения спроса на игры'
 BetterSpeed='Дополнительные скорости игры'
 Currencies='Отображение сумм в разных валютах'
 MoreLogo='Сто новых логотипов студий'
 EnginePort='Перенос игровых движков'
 PerkFilter='Фильтры навыков при найме'
 LiveMarket='Реальные игры и серии на рынке'
 Competition='Конкуренция за спрос и аналитика продаж'
 MoreEvents='50 событий в одиночной кампании'
}
foreach($id in $mods.Keys){
    $folder=switch($id){AutoAddons{'src/Runtime/Player/Addons'} Countries{'src/Runtime/Player/Countries'} default{"examples/$id"}}
    Build-Assembly $folder
    $dll=if($id -in 'AutoAddons','Countries'){"$id.dll"}else{"$id.mgs.dll"}
    $extra=@()
    if($id -eq 'LiveMarket'){$extra=@('games.txt','series.txt')}
    if($id -eq 'Competition'){$extra=@('Competition.ini')}
    Add-Component $id $mods[$id] "$folder/$bin/$dll" "mods\$id\$dll" $extra
}
$repo='AlphaZero-developer/MTSXLoader'
$ids='AutoAddons','Countries','BetterSpeed','CountryEras','PerkFilter','EnginePort'
$lines=Get-Content "$PSScriptRoot/updates.txt" | & "$Stage/Bridge/Bridge.exe" updates @ids
if($LASTEXITCODE -or $lines.Count -ne $ids.Count){throw 'Invalid signed feed'}
$lines | Set-Content "$Stage/updates.txt" -Encoding ascii
foreach($line in $lines){
    $tag,$id,$v,$hash,$sig=$line.Split(' ')
    $c=$catalog|Where-Object id -eq $id
    if($c.version -ne $v){continue}
    $file=$c.files[0]
    $name=Split-Path $file.key -Leaf
    $cache="$root/artifacts/$hash.asset"
    if(!(Test-Path -LiteralPath $cache)){
        Invoke-WebRequest "https://github.com/$repo/releases/download/$id-v$v/$name" -OutFile $cache
    }
    if((Get-FileHash $cache).Hash -ne $hash){throw "Invalid release $id"}
    Remove-Item -LiteralPath "$Stage/packages/$($file.hash)"
    Copy-Item $cache "$Stage/packages/$hash"
    $file.hash=$hash
    $file.size=(Get-Item $cache).Length
    $file.remote=$true
}
foreach($c in $catalog){
    if($c.files.Count -lt 2){continue}
    $archive="$Stage/packages/$($c.id).zip"
    $zip=[IO.Compression.ZipFile]::Open($archive,'Create')
    try{
        foreach($file in $c.files){
            $source="$Stage/packages/$($file.hash)"
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip,$source,$file.key.Replace('\','/'))|Out-Null
        }
    }finally{$zip.Dispose()}
    $digest=(Get-FileHash $archive).Hash
    Move-Item -LiteralPath $archive -Destination "$Stage/packages/$digest"
    foreach($file in $c.files){
        Remove-Item -LiteralPath "$Stage/packages/$($file.hash)"
        $file.archive=$digest
    }
}
ConvertTo-Json -InputObject $catalog -Depth 6 | Set-Content "$Stage/catalog.json" -Encoding utf8NoBOM
$rsa=[Security.Cryptography.RSA]::Create(3072)
try{
    if($env:MTSX_SIGNING_PEM){$rsa.ImportFromPem([IO.File]::ReadAllText($env:MTSX_SIGNING_PEM))}
    [IO.File]::WriteAllText("$Stage/key.xml",$rsa.ToXmlString($false))
    $sig=$rsa.SignData([IO.File]::ReadAllBytes("$Stage/catalog.json"),
        [Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
    [IO.File]::WriteAllBytes("$Stage/catalog.sig",$sig)
}finally{$rsa.Dispose()}
