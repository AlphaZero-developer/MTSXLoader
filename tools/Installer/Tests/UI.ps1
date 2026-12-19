param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path (Split-Path $PSScriptRoot))
$folder="$root/artifacts/visual-$([guid]::NewGuid().ToString('N'))"
$env:MTSX_CAPTURE="$folder/shots"
$env:MTSX_TEST='1'
New-Item -ItemType Directory -Path $env:MTSX_CAPTURE|Out-Null
& "$PSScriptRoot/Fixture.ps1" -Game $Game -Target "$folder/mtsx-fixture"
New-Item -ItemType File -Path "$folder/mtsx-fixture/.test-only"|Out-Null
Set-Content "$root/artifacts/installer-shots.path" $env:MTSX_CAPTURE
$peak=0
foreach($pass in 1,2){
    $p=Start-Process -FilePath "$Stage/MTSX.exe" -WorkingDirectory $Stage -PassThru
    while(!$p.WaitForExit(100)){
        $p.Refresh()
        if(Test-Path "$env:MTSX_CAPTURE/error.txt"){
            $null=$p.CloseMainWindow()
            throw (Get-Content "$env:MTSX_CAPTURE/error.txt" -Raw)
        }
        $private=$p.PrivateMemorySize64
        foreach($child in (Get-Process mtsx-core,Bridge -ErrorAction Ignore)){
            $childPath=$child.Path
            if($childPath -and $childPath.StartsWith([IO.Path]::GetFullPath($Stage))){
                $private+=$child.PrivateMemorySize64
            }
        }
        $peak=[Math]::Max([long]$peak,$private)
        if(((Get-Date)-$p.StartTime).TotalSeconds -gt 75){throw 'UI test timeout'}
    }
    if(Test-Path "$env:MTSX_CAPTURE/error.txt"){throw (Get-Content "$env:MTSX_CAPTURE/error.txt" -Raw)}
    if($p.ExitCode -or !(Test-Path "$env:MTSX_CAPTURE/complete.png")){throw 'Capture failed'}
    if($pass -eq 1){
        $before=(Get-FileHash "$folder/mtsx-fixture/MgsNative/installed.json").Hash
        New-Item -Path "$env:MTSX_CAPTURE/close.test" -ItemType File|Out-Null
    }
}
if(!(Test-Path "$env:MTSX_CAPTURE/closed.txt") -or
   (Get-FileHash "$folder/mtsx-fixture/MgsNative/installed.json").Hash -ne $before){
    throw 'Window close test failed'
}
Write-Output "PASS window close. Peak private bytes $peak"
Write-Output $env:MTSX_CAPTURE
