param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Target)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $Target){throw 'Expected a new test directory'}
$managed='Mad Games Tycoon 2_Data\Managed'
New-Item -ItemType Directory -Path "$Target/$managed","$Target/MonoBleedingEdge" | Out-Null
foreach($file in 'Mad Games Tycoon 2.exe','UnityPlayer.dll','steam_appid.txt',
    "$managed/mscorlib.dll",'Mad Games Tycoon 2_Data/globalgamemanagers'){
    Copy-Item -LiteralPath "$Game/$file" -Destination "$Target/$file"
}
$original="$Game/MgsNative/original.bin"
if(!(Test-Path $original)){$original="$Game/$managed/Assembly-CSharp.dll"}
Copy-Item -LiteralPath $original -Destination "$Target/$managed/Assembly-CSharp.dll"
