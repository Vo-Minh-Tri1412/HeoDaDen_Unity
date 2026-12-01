import { spawnSync } from 'node:child_process';
import { existsSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

// Read User scope on every launch, even when Codex inherited an older environment.
const tokenResult = spawnSync('powershell.exe', [
  '-NoLogo', '-NoProfile', '-NonInteractive', '-Command',
  "[Environment]::GetEnvironmentVariable('SKETCHFAB_API_KEY', 'User')",
], { encoding: 'utf8', windowsHide: true });
if (tokenResult.error || tokenResult.status !== 0) {
  throw new Error('Cannot read the Windows user environment for Sketchfab.');
}
const token = tokenResult.stdout.trim();
if (token) process.env.SKETCHFAB_API_KEY = token;

const entry = join(process.env.LOCALAPPDATA, 'CodexMcp', 'sketchfab',
  'node_modules', 'sketchfab-mcp-server', 'build', 'index.js');
if (!existsSync(entry)) {
  throw new Error('Sketchfab MCP is missing. Run Tools/AssetMcp/Install-SketchfabMcp.ps1.');
}

// Upstream 1.0.10 logs startup messages to stdout, which corrupts MCP framing.
// Redirect its diagnostics without modifying any third-party package files.
console.log = (...args) => console.error(...args);
await import(pathToFileURL(entry).href);
