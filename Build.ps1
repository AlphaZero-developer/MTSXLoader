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
    Invoke-Build build src/Runtime/Player -c Release
    Copy-Item src/Runtime/Player/bin/Release/net472/Mgs.*.dll player -Force
    Copy-Item tools/Updater/bin/Release/net472/MTSX.Update.exe player -Force
} finally { Pop-Location }
