$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
function Read-Locale([string]$name){
    $table=[Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach($group in 'Interface','Backend'){
        foreach($line in Get-Content "$root/UI/Strings/$name/$group.txt" -Encoding utf8){
            $parts=$line.Split('=',2)
            if($parts.Length -ne 2 -or !$parts[1].Trim()){throw "Empty entry $name/$line"}
            $table.Add($parts[0],$parts[1])
            [void][Text.CompositeFormat]::Parse($parts[1])
        }
    }
    return $table
}
function Get-Fields([string]$value){
    return ([regex]::Matches($value,'\{\d+[^}]*\}').Value|Sort-Object) -join ','
}
$en=Read-Locale en
$ru=Read-Locale ru
if($en.Count -ne $ru.Count){throw 'Different key counts'}
foreach($key in $en.Keys){
    if(!$ru.ContainsKey($key)){throw "Missing $key"}
    if((Get-Fields $en[$key]) -cne (Get-Fields $ru[$key])){throw "Format mismatch $key"}
    if($key -ne 'russian' -and $en[$key] -match '[А-Яа-яЁё]'){throw "Untranslated $key"}
}
function Test-Keys([string]$content,[string]$pattern){
    foreach($match in [regex]::Matches($content,$pattern)){
        $key=$match.Groups[1].Value
        if(!$en.ContainsKey($key)){throw "Unknown resource $key"}
    }
}
foreach($file in Get-ChildItem "$root/UI" -Recurse -File -Include '*.cs','*.xaml'){
    if($file.FullName -match '\\(bin|obj)\\' -or $file.Name -eq 'Audit.cs'){continue}
    $s=Get-Content $file.FullName -Raw -Encoding utf8
    if($s -match '[А-Яа-яЁё]'){throw "Literal in $file"}
    Test-Keys $s '(?:"@|\b[LF]\(")([a-z_]+)"'
    if($s -match '(?:Text|Content|Title|Message)\s*=\s*"(?!MTSX Installer|GitHub)[A-Za-z]+ '){
        throw "Inline UI string in $file"
    }
}
foreach($file in Get-ChildItem "$root/Core/src","$root/Boot/src" -Recurse -Filter '*.rs'){
    if($file.FullName -match '\\tests\\'){continue}
    $s=Get-Content $file.FullName -Raw -Encoding utf8
    if($s.Replace('"Игры"','') -match '[А-Яа-яЁё]'){throw "Literal in $file"}
    Test-Keys $s '(?:Fault\(|note\(|"code":|"step":)"([a-z_]+)"'
}
Test-Keys (Get-Content "$root/Prepare.ps1" -Raw) "'(desc\.[\w.]+)'"
Write-Output "PASS $($en.Count) English and Russian keys, format fields and source checks"
