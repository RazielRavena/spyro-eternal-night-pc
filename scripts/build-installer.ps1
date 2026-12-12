# Builds the installer dist\SpyroEternalNight-PC-<version>-Setup.exe with Inno Setup 6:
#   1. python3 scripts/stage_installer.py                                   (WSL: makes dist\recomp)
#   2. powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1 (this script)
# It compiles the launcher first, so the installer always carries the current one. Inno Setup 6.3 or newer:
# https://jrsoftware.org/isdl.php  (or  winget install JRSoftware.InnoSetup)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
if (-not $here) { $here = Split-Path -Parent $MyInvocation.MyCommand.Path }
$repo = Split-Path -Parent $here

if (-not (Test-Path -LiteralPath (Join-Path $repo 'dist\recomp\.spyro-prepared'))) {
    throw 'dist\recomp is missing: run  python3 scripts/stage_installer.py  in WSL first'
}

$iscc = $null
# the usual folders (machine-wide and per-user installs, any Inno Setup 6 or newer), then the uninstall entries in the
# registry (an install in another folder), then the PATH
$folders = @(${env:ProgramFiles(x86)}, $env:ProgramFiles, (Join-Path $env:LOCALAPPDATA 'Programs')) | Where-Object { $_ }
foreach ($folder in $folders) {
    $found = Get-ChildItem -LiteralPath $folder -Directory -Filter 'Inno Setup*' -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending | ForEach-Object { Join-Path $_.FullName 'ISCC.exe' } |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($found) { $iscc = $found; break }
}
if (-not $iscc) {
    $keys = @('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*',
        'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*')
    foreach ($entry in (Get-ItemProperty -Path $keys -ErrorAction SilentlyContinue)) {
        $location = $entry.PSObject.Properties['InstallLocation']
        $display = $entry.PSObject.Properties['DisplayName']
        if ($location -and $display -and $display.Value -like 'Inno Setup*' -and $location.Value) {
            $candidate = Join-Path $location.Value 'ISCC.exe'
            if (Test-Path -LiteralPath $candidate) { $iscc = $candidate; break }
        }
    }
}
if (-not $iscc) {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { $iscc = $command.Source }
}
if (-not $iscc) { throw 'Inno Setup (ISCC.exe) was not found. Install it with  winget install JRSoftware.InnoSetup  (or from https://jrsoftware.org/isdl.php), close this window and open a new one' }
Write-Host "Inno Setup: $iscc"

& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $here 'build-launcher.ps1')
if ($LASTEXITCODE -ne 0) { throw 'building the launcher failed' }

& $iscc /Q (Join-Path $repo 'installer\spyro-en.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC failed (exit $LASTEXITCODE)" }
Get-ChildItem -LiteralPath (Join-Path $repo 'dist') -Filter '*-Setup.exe' | Sort-Object LastWriteTime | Select-Object -Last 1 |
    ForEach-Object { Write-Host ("Built {0} ({1:N1} MB)" -f $_.FullName, ($_.Length / 1MB)) }
