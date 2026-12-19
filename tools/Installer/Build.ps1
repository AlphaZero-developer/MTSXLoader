param(
 [Parameter(Mandatory)][string]$Game,
 [string]$Redist,
 [switch]$Audit
)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
$Game=(Resolve-Path -LiteralPath $Game).Path
Set-Location $root
$art="$root/artifacts"
$work="$art/installer-$([guid]::NewGuid().ToString('N'))"
$stage="$work/app"
& "$PSScriptRoot/Prepare.ps1" -Game $Game -Stage $stage
cargo build --manifest-path "$PSScriptRoot/Core/Cargo.toml" --locked --release
if($LASTEXITCODE){throw 'Core build failed'}
Copy-Item "$PSScriptRoot/Core/target/release/mtsx-core.exe" $stage
dotnet clean "$PSScriptRoot/UI" -c Release -v:q
if($LASTEXITCODE){throw 'WinUI clean failed'}
dotnet publish "$PSScriptRoot/UI" -c Release -o "$work/ui" -p:PublishTrimmed=true -p:TrimMode=partial -p:Audit=$($Audit.IsPresent)
if($LASTEXITCODE){throw 'WinUI publish failed'}
$deps=Get-Content "$work/ui/MTSX.deps.json" -Raw
foreach($dll in Get-ChildItem "$work/ui" -Filter 'System*.dll'){
    if(!$deps.Contains($dll.Name)){throw "Runtime dependency missing from .deps.json $($dll.Name)"}
}
Copy-Item "$PSScriptRoot/UI/bin/Release/*/win-x64/*.xbf","$PSScriptRoot/UI/bin/Release/*/win-x64/MTSX.pri" $stage
foreach($file in Get-ChildItem "$work/ui" -File -Recurse){
    if($file.Name -match '(?i)webview2|^onnxruntime|^DirectML|\.pdb$'){continue}
    $dest=Join-Path $stage ([IO.Path]::GetRelativePath("$work/ui",$file.FullName))
    [IO.Directory]::CreateDirectory((Split-Path $dest))|Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $dest
}
if(!$Redist){
    $path='C:/Program Files (x86)/Microsoft Visual Studio/2022/*/VC/Redist/MSVC/*/x64/Microsoft.VC143.CRT'
    $Redist=(Resolve-Path $path | Sort-Object Path -Descending | Select-Object -First 1).Path
}
Copy-Item "$Redist/*.dll" $stage
if($Audit){
    Set-Content "$art/installer-audit.path" $stage
    return
}
Set-Content "$art/installer-release.path" $stage
& "$PSScriptRoot/Bundle.ps1" -Stage $stage -Out $art
