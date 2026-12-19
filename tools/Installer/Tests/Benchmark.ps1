param([Parameter(Mandatory)][string]$Core,[string]$Exe,[int]$Samples=9)
$ErrorActionPreference='Stop'
$cpu=[Environment]::ProcessorCount
if($Exe){
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class Memory {
    [DllImport("psapi.dll")]
    static extern bool GetProcessMemoryInfo(IntPtr handle, byte[] info, int bytes);
    public static long Private(IntPtr handle) {
        byte[] info = new byte[96];
        return GetProcessMemoryInfo(handle,info,96) ? BitConverter.ToInt64(info,80) : -1;
    }
}
'@
    foreach($pass in 1,2){
        $old=@(Get-Process MTSX -ErrorAction Ignore|ForEach-Object Id)
        $time=[Diagnostics.Stopwatch]::StartNew()
        $boot=Start-Process -FilePath $Exe -PassThru
        do{
            Start-Sleep -Milliseconds 15
            $ui=Get-Process MTSX -ErrorAction Ignore|Where-Object {
                $_.Id -notin $old -and $_.MainWindowHandle -ne 0 -and
                $_.Path.StartsWith("$env:LOCALAPPDATA\MTSXInstaller\")
            }|Select-Object -First 1
        }until($ui -or $time.Elapsed.TotalSeconds -gt 40)
        if(!$ui){throw 'Window timeout'}
        $ms=$time.ElapsedMilliseconds
        Start-Sleep -Seconds 4
        $ui.Refresh()
        $used=$ui.TotalProcessorTime.TotalMilliseconds
        $idle=[Diagnostics.Stopwatch]::StartNew()
        Start-Sleep -Seconds 5
        $ui.Refresh()
        [pscustomobject]@{pass=$pass;windowMs=$ms;privateWS=[Memory]::Private($ui.Handle)
            workingSet=$ui.WorkingSet64;privateBytes=$ui.PrivateMemorySize64
            cpuPercent=[Math]::Round(($ui.TotalProcessorTime.TotalMilliseconds-$used)*100/$idle.ElapsedMilliseconds/$cpu,3)
        }|ConvertTo-Json -Compress
        $null=$ui.CloseMainWindow()
        if(!$ui.WaitForExit(6000)){throw 'Close timeout'}
    }
}
foreach($n in 1,2,3,4,6){
    $times=foreach($pass in 1..$Samples){
        $query=@{cmd='find';threads=$n}|ConvertTo-Json -Compress
        $result=($query| & $Core |ConvertFrom-Json).result
        if(!$result.games.Count){throw 'Discovery failed'}
        $result.ms
    }
    $sorted=@($times|Sort-Object)
    [pscustomobject]@{threads=$n;min=$sorted[0];median=$sorted[[int][math]::Floor($Samples/2)]
        max=$sorted[-1];bytes=(Get-Item $Core).Length;count=$Samples}|ConvertTo-Json -Compress
}
