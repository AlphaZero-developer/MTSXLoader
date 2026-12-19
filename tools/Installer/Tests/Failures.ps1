param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
$env:MTSX_TEST='1'
$dir=Join-Path ([IO.Path]::GetTempPath()) ('MTSX-check-'+[guid]::NewGuid().ToString('N'))
$app="$dir/app"
$root="$dir/Game"
& "$PSScriptRoot/Fixture.ps1" -Game $Game -Target $root
New-Item -ItemType Directory -Path $app|Out-Null
foreach($name in 'Bridge','packages','catalog.json','catalog.sig','key.xml','mtsx-core.exe','updates.txt'){
    Copy-Item -LiteralPath "$Stage/$name" -Destination $app -Recurse
}
$catalog=Get-Content "$app/catalog.json" -Raw|ConvertFrom-Json
function Invoke-Step($command,$token=''){
    $json=@{cmd=$command;mode='install';root=$root;ids=@('LiveMarket','MoreEvents');token=$token}
    $json | ConvertTo-Json -Compress | & "$app/mtsx-core.exe" |Select-Object -Last 1|ConvertFrom-Json
}
function Require-Rejection($answer,$message){
    if(!$answer.error -or (Test-Path "$root/MgsNative/installed.json")){
        throw "Expected rejection $message"
    }
    Write-Output "PASS $message ($($answer.error))"
}
try{
    $plan=Invoke-Step preview
    if(!$plan.result.token){throw $plan.error}
    $dll=$catalog.Where({$_.id -eq 'MoreEvents'})[0].files[0].hash
    $archive=$catalog.Where({$_.id -eq 'LiveMarket'})[0].files[0].archive
    foreach($part in $dll,$archive){
        Add-Content "$app/packages/$part" 'test'
        Require-Rejection (Invoke-Step apply $plan.result.token) 'damaged package'
        Copy-Item "$Stage/packages/$part" "$app/packages/$part" -Force
    }
    Add-Content "$app/catalog.json" ' '
    Require-Rejection (Invoke-Step list) 'changed catalog'
    Copy-Item "$Stage/catalog.json" "$app/catalog.json" -Force
    $stub="$app/Mad Games Tycoon 2.exe"
    Copy-Item "$app/mtsx-core.exe" $stub
    $psi=[Diagnostics.ProcessStartInfo]::new($stub)
    $psi.CreateNoWindow=$true
    $psi.UseShellExecute=$false
    $psi.RedirectStandardInput=$true
    $psi.RedirectStandardOutput=$true
    $fake=[Diagnostics.Process]::Start($psi)
    try{
        $answer=Invoke-Step preview
        Require-Rejection $answer 'game process name'
        if($answer.error -notmatch 'Закрой игру'){throw 'Process detection failed'}
    }finally{
        $fake.StandardInput.Close()
        $fake.WaitForExit()
    }
    $locked=[IO.File]::Open("$root/Mad Games Tycoon 2_Data/Managed/mscorlib.dll",'Open','Read','None')
    try{Require-Rejection (Invoke-Step apply $plan.result.token) 'parallel install lock'}
    finally{$locked.Dispose()}
}finally{
    if([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($dir)) -eq
       [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') -and
       (Split-Path $dir -Leaf) -match '^MTSX-check-[0-9a-f]{32}$'){
        Remove-Item -LiteralPath $dir -Recurse -Force
    }
}
