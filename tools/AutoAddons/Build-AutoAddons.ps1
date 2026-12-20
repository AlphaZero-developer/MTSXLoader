param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$gameRoot = (Resolve-Path -LiteralPath $Game).Path
$project = Join-Path $root 'src/Runtime/Player/Addons'
dotnet build $project -c Release "-p:MgtGame=$gameRoot" --nologo -v:q
if ($LASTEXITCODE) { throw 'AutoAddons build failed' }
$dir = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$zip = Join-Path $dir 'AutoAddons-1.1.0.zip'
$dll = Join-Path $project 'bin/Release/net472/AutoAddons.dll'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$temp = Join-Path $dir ([guid]::NewGuid().ToString('N') + '.zip')
$archive = [IO.Compression.ZipFile]::Open($temp, 'Create')
try {
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $archive, $dll, 'mods/AutoAddons/AutoAddons.dll') | Out-Null
} finally { $archive.Dispose() }
Move-Item -LiteralPath $temp -Destination $zip -Force
Get-FileHash -LiteralPath $zip
