<#
.SYNOPSIS
  Ensures the local CLIProxyAPI (Codex provider "cliproxyapi") is listening, starting it hidden if needed.

.DESCRIPTION
  Codex Desktop and the delegated Codex CLI both use model_provider "cliproxyapi" -> http://127.0.0.1:8317/v1.
  The proxy is not a Windows service; when it is closed, every Codex request fails to connect.
  Install location defaults to %LOCALAPPDATA%\CLIProxyAPI and can be overridden with $env:CLIPROXY_HOME.
  No credential is read or printed by this script.
#>
[CmdletBinding()]
param(
    [int]$Port = 8317,
    [int]$WaitSeconds = 20
)
$ErrorActionPreference = 'Stop'

function Test-ProxyPort([int]$p) {
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $async = $client.BeginConnect('127.0.0.1', $p, $null, $null)
        if (-not $async.AsyncWaitHandle.WaitOne(1000)) { return $false }
        $client.EndConnect($async)
        return $true
    } catch { return $false } finally { $client.Close() }
}

if (Test-ProxyPort $Port) { Write-Output "CLIProxyAPI: already listening on 127.0.0.1:$Port"; exit 0 }

$home_ = if ($env:CLIPROXY_HOME) { $env:CLIPROXY_HOME } else { Join-Path $env:LOCALAPPDATA 'CLIProxyAPI' }
$config = Join-Path $home_ 'config.yaml'
$exe = Get-ChildItem -LiteralPath $home_ -Directory -Filter 'v*' -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    ForEach-Object { Join-Path $_.FullName 'cli-proxy-api.exe' } |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1
if (-not $exe -or -not (Test-Path -LiteralPath $config)) {
    Write-Error "CLIProxyAPI not found under '$home_' (need v*/cli-proxy-api.exe and config.yaml). Set CLIPROXY_HOME."
}

Start-Process -FilePath $exe -ArgumentList @('--config', "`"$config`"") -WorkingDirectory $home_ -WindowStyle Hidden | Out-Null
for ($i = 0; $i -lt $WaitSeconds; $i++) {
    Start-Sleep -Seconds 1
    if (Test-ProxyPort $Port) { Write-Output "CLIProxyAPI: started ($exe) on 127.0.0.1:$Port"; exit 0 }
}
Write-Error "CLIProxyAPI did not open 127.0.0.1:$Port within $WaitSeconds s. See $home_\router.log"
