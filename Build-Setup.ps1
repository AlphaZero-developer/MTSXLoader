param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $gamePath = (Resolve-Path -LiteralPath $Game).Path
    foreach ($project in 'tools/Setup','tests/Setup','src/Runtime/Player',
        'src/Runtime/Player/Addons','src/Runtime/Player/Countries','examples/CountryEras') {
        dotnet build $project -c Release "-p:MgtGame=$gamePath" -v:q
        if ($LASTEXITCODE) { throw "Build failed: $project" }
    }
    $base = 'tools/Setup/bin/Release/net472'
    $test = 'tests/Setup/bin/Release/net472'
    $runtime = 'src/Runtime/Player'
    $modules = @("$runtime/bin/Release/net472/Mgs.Player.dll",
        "$runtime/bin/Release/net472/Mgs.ModApi.dll",
        "$runtime/Addons/bin/Release/net472/AutoAddons.dll",
        "$runtime/Countries/bin/Release/net472/Countries.dll",
        'examples/CountryEras/bin/Release/net472/CountryEras.mgs.dll',
        'tools/Updater/bin/Release/net472/MTSX.Update.exe')
    Copy-Item -LiteralPath $modules -Destination $test -Force
    & "$test/SetupTests.exe" $gamePath
    if ($LASTEXITCODE) { throw 'Setup tests failed' }
    $out = "artifacts/setup-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $out | Out-Null
    Copy-Item -LiteralPath $modules -Destination $out
    Copy-Item "$base/Mgs.Setup.exe","$base/Mgs.Setup.exe.config","$base/Mono.Cecil*.dll",
        docs/Mono.Cecil-LICENSE.txt,docs/flag-icons-LICENSE.txt,docs/Unicode-LICENSE.txt,
        docs/Setup.md -Destination $out
    Compress-Archive "$out/*" -DestinationPath artifacts/MGS-Setup-0.29.0.zip -Force
    Write-Output (Resolve-Path -LiteralPath $out).Path
} finally { Pop-Location }
