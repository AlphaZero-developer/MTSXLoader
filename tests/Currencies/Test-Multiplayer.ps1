param([Parameter(Mandatory)][string]$Game, [switch]$Installed)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$script = "$PSScriptRoot/Test-Currencies.ps1"
foreach ($dir in "$root/examples/Currencies",$PSScriptRoot) {
    dotnet build $dir -c Release "-p:MgtGame=$Game" --nologo -v:q
    if ($LASTEXITCODE) { throw "Build failed in $dir" }
}
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
$listener.Start()
$port = $listener.LocalEndpoint.Port
$listener.Stop()
$job = Start-Job -ScriptBlock {
    param($path,$gamePath,$portNumber,$installed)
    & $path -Game $gamePath -Port $portNumber -Peer host -Installed:$installed -Built
} -ArgumentList $script,$Game,$port,$Installed.IsPresent
try {
    $deadline = [DateTime]::UtcNow.AddSeconds(65)
    do {
        Start-Sleep -Milliseconds 500
        if ($job.State -ne 'Running' -or [DateTime]::UtcNow -gt $deadline) {
            throw "Server not listening on $port"
        }
    } until ([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().
        GetActiveTcpListeners().Port -contains $port)
    Write-Output "currency-client launching on $port"
    & $script -Game $Game -Port $port -Peer client -Installed:$Installed -Built
} finally {
    $hostLog = Receive-Job $job -Wait -AutoRemoveJob -ErrorAction Stop
    $hostLog
    if ($job.State -ne "Completed" -or !($hostLog -match "currency-probe: COMPLETE")) { throw "Host probe failed" }
}
