param(
    [Parameter(Mandatory)][ValidateSet('MTSXLoader','AutoAddons','Countries','CountryEras','MarketEvents')][string]$Id,
    [Parameter(Mandatory)][string]$Player,
    [Parameter(Mandatory)][string]$Catalog,
    [Parameter(Mandatory)][string]$KeyName
)
$ErrorActionPreference='Stop'
$file=if($Id -eq 'MTSXLoader'){'Mgs.Player.dll'}elseif($Id -in "CountryEras","MarketEvents"){"$Id.mgs.dll"}else{"$Id.dll"}
$path=(Resolve-Path -LiteralPath (Join-Path $Player $file)).Path
$version=[version][Diagnostics.FileVersionInfo]::GetVersionInfo($path).FileVersion
$hash=(Get-FileHash -LiteralPath $path).Hash
$message="MTSX2 $Id $($version.ToString(3)) $hash"
$rsa=[Security.Cryptography.RSACng]::new([Security.Cryptography.CngKey]::Open($KeyName))
try {
    if($rsa.ToXmlString($false) -cne (Get-Content "$PSScriptRoot/PublicKey.xml" -Raw).Trim()){
        throw 'Release key mismatch'
    }
    $signature=$rsa.SignData([Text.Encoding]::ASCII.GetBytes($message),'SHA256',
        [Security.Cryptography.RSASignaturePadding]::Pkcs1)
} finally { $rsa.Dispose() }
$lines=@()
if(Test-Path -LiteralPath $Catalog){
    $lines=@(Get-Content -LiteralPath $Catalog | Where-Object {$_ -notlike "MTSX2 $Id *"})
}
$lines+="$message $([Convert]::ToBase64String($signature))"
$lines|Sort-Object|Set-Content -LiteralPath $Catalog -Encoding utf8NoBOM
Write-Output $message
