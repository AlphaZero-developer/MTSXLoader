param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$Game = (Resolve-Path -LiteralPath $Game).Path
$data = Join-Path $Game 'Mad Games Tycoon 2_Data'
dotnet run --project "$root/tests/LiveMarket/Catalog" -c Release -- "$data/RealismMod"
if ($LASTEXITCODE) { throw 'Catalog validation failed' }
dotnet build $PSScriptRoot -c Release "-p:MgtGame=$Game" --nologo
if ($LASTEXITCODE) { throw 'LiveMarket build failed' }

$stage = Join-Path $root ('artifacts/live-market-' + [guid]::NewGuid().ToString('N'))
$folder = Join-Path $stage 'LiveMarket'
New-Item -ItemType Directory -Path $folder | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/bin/Release/net472/LiveMarket.mgs.dll",
    "$PSScriptRoot/games.txt","$PSScriptRoot/series.txt" -Destination $folder
Copy-Item -LiteralPath "$root/docs/LiveMarket.md" -Destination $stage
$zip = Join-Path $root 'artifacts/LiveMarket-1.1.0.zip'
Compress-Archive -LiteralPath $folder,"$stage/LiveMarket.md" -DestinationPath "$stage/package.zip"
Move-Item -LiteralPath "$stage/package.zip" -Destination $zip -Force
Get-FileHash -LiteralPath $zip
