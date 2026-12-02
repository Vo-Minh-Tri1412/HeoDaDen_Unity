<#
.SYNOPSIS
  Compile-checks Unity assemblies with the .NET SDK, without opening Unity.

.DESCRIPTION
  Uses the csproj files Unity generated in the project root (references to Unity DLLs,
  defines, project references) but compiles every .cs file currently in each assembly's
  asmdef folder, so files added since the last Unity refresh are included.
  Each run writes to its own temp folder, so several agents can run it at the same time.

  Limits: an asmdef created after the last Unity refresh has no csproj yet (ask the Lead to
  refresh); this checks C# compilation only, not serialization, scenes or tests.

.EXAMPLE
  powershell -File Tools/Agents/Check-UnityCompile.ps1 -Assembly MochiGrove.Agents.Runtime,MochiGrove.Agents.Tests.EditMode
.EXAMPLE
  powershell -File Tools/Agents/Check-UnityCompile.ps1 -All
#>
param(
    [string[]] $Assembly,
    [switch] $All
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$targets = Join-Path $PSScriptRoot 'UnityGlobCompile.targets'
$props = Join-Path $PSScriptRoot 'UnityCompileIsolation.props'

if ($All) {
    $Assembly = Get-ChildItem -Path $root -Filter 'MochiGrove.*.csproj' |
        Where-Object {
            $asmdef = Select-String -Path $_.FullName -Pattern 'None Include="([^"]+\.asmdef)"' |
                Select-Object -First 1
            $asmdef -and (Test-Path (Join-Path $root $asmdef.Matches[0].Groups[1].Value))
        } |
        ForEach-Object { $_.BaseName }
}
$Assembly = @($Assembly | ForEach-Object { $_ -split "," } | Where-Object { $_ })
if (-not $Assembly) { throw 'Pass -Assembly <name>[,<name>] or -All.' }

$run = Join-Path ([System.IO.Path]::GetTempPath()) ("mg-compile-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
$failed = @()
foreach ($name in $Assembly) {
    $proj = Join-Path $root "$name.csproj"
    if (-not (Test-Path $proj)) {
        Write-Host "MISSING  $name (no csproj: new asmdef needs a Unity refresh)"
        $failed += $name
        continue
    }
    # Windows PowerShell turns native stderr into errors under 'Stop'; let dotnet write freely.
    $ErrorActionPreference = 'Continue'
    $out = & dotnet build $proj -nologo -v q -nodeReuse:false -clp:NoSummary `
        "-p:CustomAfterMicrosoftCommonTargets=$targets" `
        "-p:CustomBeforeMicrosoftCommonProps=$props" `
        "-p:MgRun=$run" 2>&1 | ForEach-Object { "$_" }
    $ErrorActionPreference = 'Stop'
    $errors = $out | Where-Object { $_ -match ': error ' } | Sort-Object -Unique
    if ($LASTEXITCODE -ne 0 -or $errors) {
        Write-Host "FAIL     $name"
        $errors | ForEach-Object { Write-Host "  $_" }
        $failed += $name
    } else {
        Write-Host "OK       $name"
    }
}
Remove-Item -Recurse -Force $run -ErrorAction SilentlyContinue
if ($failed) { exit 1 } else { exit 0 }
