param([string]$Destination)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
if(!$Destination){$Destination=Join-Path $root 'artifacts/MTSXInstaller-source.zip'}
$trees='tools/Installer','src/Runtime','src/Content','tools/Updater','docs/Installer',
    'examples/BetterSpeed','examples/CountryEras','examples/MarketEvents','examples/MoreLogo',
    'examples/LiveMarket','examples/EnginePort','examples/PerkFilter','examples/Competition',
    'examples/Currencies','examples/MoreEvents'
$files=@('tools/Player/PatchBuilder.cs','tools/Player/AddonPatch.cs','tools/Player/AgentRolls.cs',
    'tools/Player/CountryPatch.cs','tools/MarketEvents/Program.cs','tools/Economy/Program.cs',
    'docs/Mono.Cecil-LICENSE.txt','docs/flag-icons-LICENSE.txt','docs/Unicode-LICENSE.txt',
    'docs/MTSXInstaller.md','docs/MTSXInstaller.en.md')
foreach($tree in $trees){
    $files+=Get-ChildItem (Join-Path $root $tree) -File -Recurse|Where-Object {
        $_.FullName -notmatch '\\(bin|obj|target|\.git)\\' -and (
        $_.Extension -in '.cs','.csproj','.props','.rs','.toml','.xaml','.manifest','.png' -or
        ($tree -eq 'tools/Installer' -and $_.Extension -in '.ps1','.lock','.txt','.md') -or
        ($tree -eq 'docs/Installer' -and $_.Name -in 'Results.md','Localization.md') -or
        $_.Name -in 'PublicKey.xml','Flags.bin','Names.tsv','games.txt','series.txt','Rates.txt',
            'Competition.ini')
    }|ForEach-Object {[IO.Path]::GetRelativePath($root,$_.FullName).Replace('\','/')}
}
$tmp=$Destination+'.'+[guid]::NewGuid().ToString('N')
$zip=[IO.Compression.ZipFile]::Open($tmp,'Create')
try{
    foreach($path in $files|Sort-Object -Unique){
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $zip,(Join-Path $root $path),$path)|Out-Null
    }
}finally{$zip.Dispose()}
Move-Item -LiteralPath $tmp -Destination $Destination -Force
Get-FileHash $Destination
