$ErrorActionPreference = 'Stop'
$assetMcpInstallRoot = Join-Path $env:LOCALAPPDATA 'CodexMcp\sketchfab'

# Keep this installation's manifest and lockfile outside the Unity project.
$null = New-Item -ItemType Directory -Path $assetMcpInstallRoot -Force
$assetMcpManifest = Join-Path $assetMcpInstallRoot 'package.json'
if (-not (Test-Path -LiteralPath $assetMcpManifest)) {
    Set-Content -LiteralPath $assetMcpManifest -Value '{"private":true}' -Encoding Ascii
}

# Upstream pins vulnerable major versions. SDK 1.32 supports Zod 4; these
# overrides patch ZIP extraction and schema validation without editing vendor code.
& npm.cmd pkg set --prefix $assetMcpInstallRoot 'dependencies.sketchfab-mcp-server=1.0.10' 'overrides.adm-zip=0.6.1' 'overrides.zod=4.6.7'
if ($LASTEXITCODE -ne 0) {
    throw 'Sketchfab MCP dependency configuration failed.'
}

# Disable package lifecycle scripts; the published package includes its build.
& npm.cmd install --prefix $assetMcpInstallRoot --ignore-scripts --omit=dev
if ($LASTEXITCODE -ne 0) {
    throw 'Sketchfab MCP installation failed.'
}
Write-Host ('Installed Sketchfab MCP 1.0.10 at ' + $assetMcpInstallRoot)
