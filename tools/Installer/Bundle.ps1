param([Parameter(Mandatory)][string]$Stage,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$work=Split-Path $Stage
$catalog=Get-Content "$Stage/catalog.json" -Raw |ConvertFrom-Json
$remote=@($catalog.files|Where-Object remote|ForEach-Object hash)
foreach($edition in 'MTSXInstaller','MTSXInstaller-Offline'){
    $index="$work/$edition.index"
    $zip="$work/$edition.zip"
    $target="$Out/$edition.exe"
    $entries=[Collections.Generic.List[string]]::new()
    $z=[IO.Compression.ZipFile]::Open($zip,'Create')
    try{
        foreach($file in Get-ChildItem $Stage -Recurse -File | Sort-Object FullName){
            if($edition -eq 'MTSXInstaller' -and $file.Name -in $remote){continue}
            $key=[IO.Path]::GetRelativePath($Stage,$file.FullName).Replace('\','/')
            $entries.Add((Get-FileHash $file.FullName).Hash+' '+$key)
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,$file.FullName,$key)|Out-Null
        }
    }finally{$z.Dispose()}
    [IO.File]::WriteAllLines($index,$entries)
    $env:MTSX_INDEX=$index
    $env:MTSX_ARCHIVE=(Get-FileHash $zip).Hash
    cargo build --manifest-path "$PSScriptRoot/Boot/Cargo.toml" --release --locked
    if($LASTEXITCODE){throw 'Bootstrap build failed'}
    $output=[IO.File]::Create("$work/$edition.exe")
    try{
        foreach($file in "$PSScriptRoot/Boot/target/release/mtsx-launch.exe",$zip){
            $source=[IO.File]::OpenRead($file)
            try{$source.CopyTo($output)}finally{$source.Dispose()}
        }
        $output.Write([BitConverter]::GetBytes([long](Get-Item $zip).Length))
        $output.Flush($true)
    }finally{$output.Dispose()}
    Move-Item -LiteralPath "$work/$edition.exe" -Destination $target -Force
    Get-FileHash $target
}
