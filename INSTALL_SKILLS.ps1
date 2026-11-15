# Install original, unmodified upstream Skills at pinned commits.
# Reads only remote GitHub archives. Does not execute downloaded code.
# Does not overwrite any existing skill directory.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not ((Test-Path (Join-Path $root 'Assets')) -and (Test-Path (Join-Path $root 'ProjectSettings')))) {
    throw 'This installer must be placed at a Unity project root (with Assets and ProjectSettings). Nothing installed.'
}

try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch {}
$skills = Join-Path $root '.agents/skills'
$licenses = Join-Path $root '.agents/third-party'
New-Item -ItemType Directory -Path $skills, $licenses -Force | Out-Null
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ('codex-rpg-skills-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp -Force | Out-Null

function RelPath([string]$base, [string]$relative) {
    $p = $base
    foreach ($part in ($relative -split '/')) { $p = Join-Path $p $part }
    return $p
}
function Get-PinnedRepo([string]$owner, [string]$repo, [string]$sha) {
    $key = "$owner-$repo"
    $file = Join-Path $temp "$key.zip"
    $target = Join-Path $temp $key
    $url = "https://codeload.github.com/$owner/$repo/zip/$sha"
    Write-Host "Downloading $owner/$repo at $sha"
    Invoke-WebRequest -Uri $url -OutFile $file -UseBasicParsing
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    Expand-Archive -LiteralPath $file -DestinationPath $target
    $dirs = @(Get-ChildItem -LiteralPath $target -Directory)
    if ($dirs.Count -ne 1) { throw "Unexpected archive layout for $owner/$repo" }
    return $dirs[0].FullName
}
function Install-SkillSet([string]$repoRoot, [string]$prefix, [string[]]$names) {
    $installed = 0
    $skipped = 0
    foreach ($name in $names) {
        $source = RelPath $repoRoot ("$prefix/$name")
        $destination = Join-Path $skills $name
        if (-not (Test-Path (Join-Path $source 'SKILL.md'))) { throw "Upstream Skill not found: $prefix/$name" }
        if (Test-Path $destination) {
            Write-Host "SKIP existing: $name"
            $skipped++
            continue
        }
        Copy-Item -LiteralPath $source -Destination $destination -Recurse
        if (-not (Test-Path (Join-Path $destination 'SKILL.md'))) { throw "Install validation failed: $name" }
        Write-Host "Installed: $name"
        $installed++
    }
    Write-Host "Batch complete: $installed installed, $skipped preserved."
}

try {
    # Commit IDs confirmed 2026-11-14. Both upstream repositories have MIT licenses.
    $unity = Get-PinnedRepo 'ilezhnin' 'gamedev-ai-agents' '491d0c5e96306c3abc7a414b04603c441c3118fd'
    $matt = Get-PinnedRepo 'mattpocock' 'skills' '5863806dd4e15c63174bee4e7515a4256792ecfa'

    # Three entry points, remaining named skills are original upstream dependencies.
    Install-SkillSet $unity 'upm/Kit~/.agents/skills' @(
      'arch-audit', 'crossworking', 'planning', 'simplify-change',
      'unity-implement', 'unity-validate', 'unity-review', 'unity-tests',
      'unity-orient', 'unity-mcp', 'game-pipeline', 'grill-me'
    )
    Install-SkillSet $matt 'skills/engineering' @(
      'improve-codebase-architecture', 'codebase-design', 'domain-modeling'
    )
    Install-SkillSet $matt 'skills/productivity' @('grilling')

    Copy-Item -LiteralPath (Join-Path $unity 'LICENSE') -Destination (Join-Path $licenses 'LICENSE-gamedev-ai-agents.txt') -Force
    Copy-Item -LiteralPath (Join-Path $matt 'LICENSE') -Destination (Join-Path $licenses 'LICENSE-mattpocock-skills.txt') -Force

    $core = @('improve-codebase-architecture','arch-audit','crossworking')
    foreach ($name in $core) {
        if (-not (Test-Path (Join-Path (Join-Path $skills $name) 'SKILL.md'))) {
            throw "Missing essential Skill after setup: $name"
        }
    }
    Write-Host ''
    Write-Host 'SUCCESS: Core Skills present. Read AGENTS.md and restart Codex.'
} finally {
    if (Test-Path $temp) { Remove-Item -LiteralPath $temp -Force -Recurse }
}
