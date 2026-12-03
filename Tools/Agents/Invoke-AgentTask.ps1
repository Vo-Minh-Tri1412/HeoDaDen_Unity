<#
.SYNOPSIS
  Delegates one task to a headless worker agent (Codex CLI or Antigravity CLI) and records the run.

.DESCRIPTION
  Used by the Claude Code lead session (see .agents/DELEGATION.md). Each run gets its own folder under
  .agents/runs/<timestamp>-<agent>-<name>/ containing:
    brief.md     the task brief plus the standard delegation footer
    result.md    the worker's final message (its report)
    meta.json    agent, session id (for -Resume), status, access, timings
    *.log/*.json raw CLI output
  The worker receives only a short ASCII prompt pointing at brief.md, so long Vietnamese briefs never pass
  through command-line quoting.

  Codex runs with profile "delegate" (~/.codex/delegate.config.toml): same proxy provider as Codex Desktop
  (cliproxyapi -> CLIProxyAPI on 127.0.0.1:8317), Desktop-only plugins/MCP switched off.
  Antigravity runs with allow-rules from Tools/Agents/agy-permissions.json.

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Agents\Invoke-AgentTask.ps1 -Agent agy -Name audit-links -BriefFile C:\tmp\brief.md -Access read
.EXAMPLE
  ... -Agent codex -Name fix-x -Resume 01a2334d-42e4-79a3-ada9-a211ecf55050 -Brief "Also add a test for the empty case."
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('codex', 'agy')][string]$Agent,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9._-]{1,48}$')][string]$Name,
    [string]$BriefFile,
    [string]$Brief,
    [ValidateSet('read', 'edit', 'full')][string]$Access = 'edit',
    [string]$Model,
    [ValidateSet('', 'low', 'medium', 'high', 'xhigh', 'max')][string]$Effort = '',
    [string]$Resume,
    [string]$WorkDir,
    [string[]]$AddDir = @(),
    [int]$TimeoutMinutes = 90,
    [string]$CodexProfile = 'delegate',
    # Codex only: enable Desktop apps/plugins (e.g. the Adobe image generation connector) for art tasks.
    [switch]$CodexApps,
    # Codex only: bypass the local CLIProxyAPI and use the CLI's own ChatGPT login (the Desktop app's account).
    [switch]$Direct
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $WorkDir) { $WorkDir = $repo }
$WorkDir = (Resolve-Path -LiteralPath $WorkDir).Path

if ([string]::IsNullOrWhiteSpace($Brief) -and -not $BriefFile) { throw 'Provide -BriefFile or -Brief.' }
$briefText = if ($BriefFile) { [IO.File]::ReadAllText((Resolve-Path -LiteralPath $BriefFile).Path, $utf8) } else { $Brief }

# Windows argv quoting compatible with CommandLineToArgvW (used by Rust and Go runtimes).
function ConvertTo-Arg([string]$a) {
    if ($a -ne '' -and $a -notmatch '[\s"]') { return $a }
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append('"')
    $bs = 0
    foreach ($ch in $a.ToCharArray()) {
        if ($ch -eq '\') { $bs++; continue }
        if ($ch -eq '"') { [void]$sb.Append('\' * ($bs * 2 + 1)); [void]$sb.Append('"'); $bs = 0; continue }
        if ($bs) { [void]$sb.Append('\' * $bs); $bs = 0 }
        [void]$sb.Append($ch)
    }
    if ($bs) { [void]$sb.Append('\' * ($bs * 2)) }
    [void]$sb.Append('"')
    $sb.ToString()
}

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$runDir = Join-Path $repo ".agents\runs\$stamp-$Agent-$Name"
New-Item -ItemType Directory -Path $runDir -Force | Out-Null
$briefPath = Join-Path $runDir 'brief.md'
$resultPath = Join-Path $runDir 'result.md'

# Footer is kept in a UTF-8 file so this script stays ASCII (Windows PowerShell 5.1 reads BOM-less .ps1 as ANSI).
$footer = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'brief-footer.md'), $utf8)
$footer = $footer.Replace('{AGENT}', $Agent).Replace('{ACCESS}', $Access).Replace('{WORKDIR}', ($WorkDir -replace '\\', '/'))
[IO.File]::WriteAllText($briefPath, $briefText.TrimEnd() + "`n" + $footer, $utf8)

$briefFwd = $briefPath -replace '\\', '/'
$prompt = if ($Resume) {
    "Follow-up task from the lead. The new brief is in the file: $briefFwd . Read that whole file first, then do what it asks, continuing from this conversation. Your final message must be the report format requested at the end of that file."
} else {
    "Your task brief is in the file: $briefFwd . Read that whole file first (it is UTF-8 Vietnamese/English), then carry out the task it describes. Your final message must be the report format requested at the end of that file."
}

$started = Get-Date
$meta = [ordered]@{
    agent = $Agent; name = $Name; access = $Access; workDir = $WorkDir; runDir = $runDir
    resumeOf = $Resume; model = $Model; effort = $Effort; started = $started.ToString('o')
}

if ($Agent -eq 'codex') {
    & (Join-Path $PSScriptRoot 'Start-CliProxy.ps1') | Out-Host
    # Prefer the newest Codex bundled with Codex Desktop (has image_gen); the PATH codex can be an older CLI.
    $desktop = Get-ChildItem -Path (Join-Path $env:LOCALAPPDATA 'OpenAI\Codex\bin') -Filter codex.exe -Recurse -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    #'OpenAI\Codexin') -Filter codex.exe -Recurse -ErrorAction SilentlyContinue |
    $exe = if ($desktop) { $desktop.FullName } else { (Get-Command codex.exe -ErrorAction Stop).Source }
    $sandbox = @{ read = 'read-only'; edit = 'workspace-write'; full = 'danger-full-access' }[$Access]
    # exec-level options must precede the optional `resume <id>` subcommand (resume has no -p/-C/-s of its own).
    $args_ = @('exec', '-p', $CodexProfile, '--json', '-o', $resultPath, '-C', $WorkDir, '-c', "sandbox_mode=`"$sandbox`"")
    foreach ($d in $AddDir) { $args_ += @('--add-dir', $d) }
    if ($Model) { $args_ += @('-m', $Model) }
    if ($Effort) { $args_ += @('-c', "model_reasoning_effort=`"$Effort`"") }
    if ($CodexApps) { $args_ += @('-c', 'features.apps=true', '-c', 'features.plugins=true') }
    if ($Direct) { $args_ += @('-c', 'model_provider="openai"') }
    if ($Resume) { $args_ += @('resume', $Resume) }
    $args_ += $prompt
    $stdout = Join-Path $runDir 'events.jsonl'
} else {
    $exe = (Get-Command agy.exe -ErrorAction Stop).Source
    $args_ = @('-p', $prompt, '--output-format', 'json', '--print-timeout', "$($TimeoutMinutes)m")
    if ($Access -eq 'full') {
        $args_ += '--dangerously-skip-permissions'
    } else {
        $rules = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'agy-permissions.json') | ConvertFrom-Json
        $allow = @($rules.read)
        if ($Access -eq 'edit') { $allow += @($rules.edit) }
        $dirs = @($WorkDir) + $AddDir
        $expanded = foreach ($r in $allow) {
            if ($r -like '*{WORKDIR}*') { foreach ($d in $dirs) { $r.Replace('{WORKDIR}', ($d -replace '\\', '/')) } } else { $r }
        }
        # The brief lives under the repo's .agents/runs; make sure it is readable even with another -WorkDir.
        $expanded = @($expanded) + "read_file($($runDir -replace '\\','/'))"
        $perm = @{ allow = @($expanded) }
        # Read-only is enforced with deny rules, not --mode plan: plan mode asks for confirmation on every
        # non-allow-listed command, and a headless denial ends the whole turn with no output.
        if ($Access -eq 'read') { $perm.deny = @($dirs | ForEach-Object { "write_file($($_ -replace '\\','/'))" }) }
        $settingsPath = Join-Path $runDir 'agy-settings.json'
        [IO.File]::WriteAllText($settingsPath, (@{ permissions = $perm } | ConvertTo-Json -Depth 5), $utf8)
        # --sandbox: in the default Auto mode, commands outside the allow-list run inside agy's terminal sandbox.
        $args_ += @('--settings', $settingsPath, '--sandbox')
    }
    foreach ($d in $AddDir) { $args_ += @('--add-dir', $d) }
    if ($Model) { $args_ += @('--model', $Model) }
    if ($Effort) { $args_ += @('--effort', $Effort) }
    if ($Resume) { $args_ += @('--conversation', $Resume) }
    $stdout = Join-Path $runDir 'result.json'
}

$stderr = Join-Path $runDir 'stderr.log'
$argLine = ($args_ | ForEach-Object { ConvertTo-Arg $_ }) -join ' '
$meta.command = "$exe $argLine"
# Write meta.json up front (no "finished") so the lead can see which runs are still in progress.
$meta.status = 'running'
[IO.File]::WriteAllText((Join-Path $runDir 'meta.json'), ($meta | ConvertTo-Json -Depth 5), $utf8)
$stdin = Join-Path $runDir 'stdin.empty'   # empty stdin: codex otherwise waits for piped input
[IO.File]::WriteAllText($stdin, '', $utf8)
$proc = Start-Process -FilePath $exe -ArgumentList $argLine -WorkingDirectory $WorkDir -NoNewWindow -PassThru `
    -RedirectStandardOutput $stdout -RedirectStandardError $stderr -RedirectStandardInput $stdin
$null = $proc.Handle   # caching the handle keeps ExitCode available on Windows PowerShell 5.1
$timedOut = -not $proc.WaitForExit($TimeoutMinutes * 60 * 1000)
if ($timedOut) { try { & taskkill.exe /PID $proc.Id /T /F | Out-Null } catch {} }
$proc.WaitForExit()

$status = 'unknown'; $session = $null; $errorText = $null; $denied = @()
# Child processes (e.g. Unity started by the agent) can keep the redirected streams open; read them shared.
function Read-Shared([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { return '' }
    $fs = [IO.File]::Open($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { $reader = New-Object IO.StreamReader($fs, $utf8); return $reader.ReadToEnd() } finally { $fs.Dispose() }
}
$out = Read-Shared $stdout
$err = Read-Shared $stderr

if ($Agent -eq 'codex') {
    foreach ($line in ($out -split "`r?`n")) {
        if (-not $line.StartsWith('{')) { continue }
        try { $ev = $line | ConvertFrom-Json } catch { continue }
        switch ($ev.type) {
            'thread.started' { $session = $ev.thread_id }
            'turn.completed' { $status = 'ok' }
            'turn.failed' { $status = 'failed'; $errorText = $ev.error.message }
            'error' { if (-not $errorText) { $errorText = $ev.message } }
        }
    }
    if (-not $session -and $Resume) { $session = $Resume }
    if ("$errorText $err" -match 'usage limit|usage_limit_reached|429') { $status = 'quota' }
} else {
    try {
        $j = $out | ConvertFrom-Json
        $session = $j.conversation_id
        $status = if ($j.status -eq 'SUCCESS') { 'ok' } else { "$($j.status)".ToLower() }
        if ($j.response) { [IO.File]::WriteAllText($resultPath, $j.response, $utf8) }
        if ($j.denied_actions) { $denied = @($j.denied_actions | ForEach-Object { "$($_.action):$($_.display_name)" }); $status = 'ok-with-denials' }
        if ($j.error) { $errorText = "$($j.error)" }
    } catch { $status = 'failed'; $errorText = ($err.Trim() + ' ' + $out.Trim()).Trim() }
    if (-not $session -and $Resume) { $session = $Resume }
}
if ($timedOut) { $status = 'timeout' }
if ($status -eq 'ok' -and -not (Test-Path -LiteralPath $resultPath)) { $status = 'ok-no-report' }

$meta.finished = (Get-Date).ToString('o')
$meta.durationSeconds = [int]((Get-Date) - $started).TotalSeconds
$meta.exitCode = $proc.ExitCode
$meta.status = $status
$meta.sessionId = $session
$meta.error = $errorText
$meta.deniedActions = $denied
[IO.File]::WriteAllText((Join-Path $runDir 'meta.json'), ($meta | ConvertTo-Json -Depth 5), $utf8)

Write-Output "AGENT=$Agent STATUS=$status SESSION=$session EXIT=$($proc.ExitCode) SECONDS=$($meta.durationSeconds)"
Write-Output "RUN_DIR=$runDir"
if ($errorText) { Write-Output "ERROR=$errorText" }
if ($denied.Count) { Write-Output "DENIED=$($denied -join ', ')" }
if (Test-Path -LiteralPath $resultPath) { Write-Output '----- result.md -----'; Write-Output ([IO.File]::ReadAllText($resultPath, $utf8)) }
if ($status -notin @('ok', 'ok-with-denials')) { exit 1 }
