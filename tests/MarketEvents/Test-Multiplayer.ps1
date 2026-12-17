param([Parameter(Mandatory)][string]$Game, [switch]$Installed)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$script = "$PSScriptRoot/Test-MarketEvents.ps1"
foreach ($dir in "$root/examples/MarketEvents",$PSScriptRoot,"$root/tools/MarketEvents") {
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
    Write-Output "market-client launching on $port"
    & $script -Game $Game -Port $port -Peer client -Installed:$Installed -Built
} finally {
    Receive-Job $job -Wait -AutoRemoveJob -ErrorAction Continue
    if ($job.State -ne "Completed") { throw "Host probe failed" }
}
