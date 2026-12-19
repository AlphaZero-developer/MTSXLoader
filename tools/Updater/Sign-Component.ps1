param(
    [Parameter(Mandatory)][ValidateSet('MTSXLoader','AutoAddons','Countries','CountryEras',
        'MarketEvents','BetterSpeed','Currencies','PerkFilter','EnginePort','LiveMarket',
        'MTSXUpdater')][string]$Id,
    [Parameter(Mandatory)][string]$Player,
    [Parameter(Mandatory)][string]$Catalog,
    [Parameter(Mandatory)][string]$KeyName
)
$ErrorActionPreference='Stop'
$file = switch ($Id) {
    'MTSXLoader' { 'Mgs.Player.dll' }
    'MTSXUpdater' { 'MTSX.Update.exe' }
    { $_ -in 'CountryEras','MarketEvents','BetterSpeed','Currencies','PerkFilter','EnginePort',
        'LiveMarket' } {
        "$Id.mgs.dll"
    }
    default { "$Id.dll" }
}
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
    if ($Id -eq 'MTSXLoader') {
        $legacy = "MTSX1 $($version.ToString(3)) $hash"
        $proof = $rsa.SignData([Text.Encoding]::ASCII.GetBytes($legacy),'SHA256',
            [Security.Cryptography.RSASignaturePadding]::Pkcs1)
        Write-Output "$legacy $([Convert]::ToBase64String($proof))"
    }
} finally { $rsa.Dispose() }
$lines=@()
if(Test-Path -LiteralPath $Catalog){
    $lines=@(Get-Content -LiteralPath $Catalog | Where-Object {$_ -notlike "MTSX2 $Id *"})
}
$lines+="$message $([Convert]::ToBase64String($signature))"
$lines|Sort-Object|Set-Content -LiteralPath $Catalog -Encoding utf8NoBOM
Write-Output $message
