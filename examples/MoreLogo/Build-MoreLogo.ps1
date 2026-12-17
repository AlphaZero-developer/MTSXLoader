param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$Game = (Resolve-Path -LiteralPath $Game).Path
dotnet build $PSScriptRoot -c Release "-p:MgtGame=$Game" --nologo
if ($LASTEXITCODE) { throw 'More Logo build failed' }

$dll = Join-Path $PSScriptRoot 'bin/Release/net472/MoreLogo.mgs.dll'
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
$version = $assembly.GetName().Version.ToString(3)
$hashes = [Collections.Generic.HashSet[string]]::new()
if ($assembly.GetManifestResourceNames().Count -ne 100) { throw 'Expected 100 resources' }
foreach ($number in 1..100) {
    $name = 'Logos/{0:D3}.png' -f $number
    $file = Join-Path $PSScriptRoot $name
    $stream = $assembly.GetManifestResourceStream($name)
    if (!$stream) { throw "Missing $name" }
    try { $hash = (Get-FileHash -InputStream $stream).Hash }
    finally { $stream.Dispose() }
    if ($hash -ne (Get-FileHash -LiteralPath $file).Hash) { throw "Changed $name" }
    if (!$hashes.Add($hash)) { throw "Duplicate $name" }
}

$out = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$archive = Join-Path $out "MoreLogo-$version.zip"
$temp = "$archive.$([guid]::NewGuid().ToString('N')).tmp"
try {
    $zip = [IO.Compression.ZipFile]::Open($temp, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $entry = $zip.CreateEntry('MoreLogo/MoreLogo.mgs.dll')
        $entry.LastWriteTime = [DateTimeOffset]::new(1980, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
        $stream = $entry.Open()
        try { $stream.Write([IO.File]::ReadAllBytes($dll)) }
        finally { $stream.Dispose() }
    } finally { $zip.Dispose() }
    [IO.File]::Move($temp, $archive, $true)
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
Get-FileHash -LiteralPath $archive
