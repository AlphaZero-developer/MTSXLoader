param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference='Stop'
$env:MgtGame=(Resolve-Path -LiteralPath $Game).Path
function Invoke-Build {
    & dotnet @args
    if($LASTEXITCODE){throw "Build failed $args"}
}
Push-Location $PSScriptRoot
try {
    Invoke-Build publish tools/Player -c Release -o player
    Invoke-Build build tools/Updater -c Release
    Invoke-Build publish tools/MarketEvents -c Release -o player
    Invoke-Build build examples/Currencies -c Release
    Copy-Item examples/Currencies/bin/Release/net472/Currencies.mgs.dll player -Force
    Invoke-Build build examples/BetterSpeed -c Release
    Copy-Item examples/BetterSpeed/bin/Release/net472/BetterSpeed.mgs.dll player -Force
    Invoke-Build build examples/MarketEvents -c Release
    Copy-Item examples/MarketEvents/bin/Release/net472/MarketEvents.mgs.dll player -Force
    Invoke-Build build src/Runtime/Player -c Release
    Invoke-Build build src/Runtime/Player/Addons -c Release
    Invoke-Build build src/Runtime/Player/Countries -c Release
    Invoke-Build build examples/CountryEras -c Release
    Copy-Item examples/CountryEras/bin/Release/net472/CountryEras.mgs.dll player -Force
    Copy-Item src/Runtime/Player/Addons/bin/Release/net472/AutoAddons.dll player -Force
    Copy-Item src/Runtime/Player/Countries/bin/Release/net472/Countries.dll player -Force
    Invoke-Build build src/Runtime/Player -c Release "-p:LegacyDirectory=$PSScriptRoot/player"
    Copy-Item src/Runtime/Player/bin/Release/net472/Mgs.*.dll player -Force
    Copy-Item tools/Updater/bin/Release/net472/MTSX.Update.exe player -Force
} finally { Pop-Location }
