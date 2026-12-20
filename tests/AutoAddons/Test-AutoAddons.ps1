param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$project = Join-Path $root 'src/Runtime/Player/Addons'
dotnet build $project -c Release "-p:MgtGame=$Game" --nologo -v:q
if ($LASTEXITCODE) { throw 'AutoAddons build failed' }
$prepare = {
    param($run, $stage)
    if ($stage -eq 'create') {
        $dest = New-Item -ItemType Directory -Path "$run/mods/AutoAddons"
        Copy-Item "$project/bin/Release/net472/AutoAddons.dll" $dest.FullName
    }
}.GetNewClosure()
& "$root/tests/MoreLogo/Test-MoreLogo.ps1" -Game $Game -Campaign -CampaignChecks $PSScriptRoot `
    -BeforeStage $prepare
