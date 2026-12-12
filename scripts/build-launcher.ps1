# Compiles the launcher (launcher\*.cs) into SpyroEternalNight.exe at the project root with the C# compiler that comes
# with the .NET Framework 4.x in every Windows 10/11 (no Visual Studio or SDK needed). The code stays within C# 5,
# the language version that compiler understands.
#   powershell -ExecutionPolicy Bypass -File scripts\build-launcher.ps1
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
if (-not $here) { $here = Split-Path -Parent $MyInvocation.MyCommand.Path }
$repo = Split-Path -Parent $here

$csc = $null
foreach ($framework in @('Framework64', 'Framework')) {
    $candidate = Join-Path $env:WINDIR "Microsoft.NET\$framework\v4.0.30319\csc.exe"
    if (Test-Path -LiteralPath $candidate) { $csc = $candidate; break }
}
if (-not $csc) { throw 'csc.exe of the .NET Framework 4.x was not found' }

$sources = @(Get-ChildItem -LiteralPath (Join-Path $repo 'launcher') -Filter '*.cs' | ForEach-Object { $_.FullName })
$out = Join-Path $repo 'SpyroEternalNight.exe'
$arguments = @('/nologo', '/target:winexe', '/optimize+', '/langversion:5', '/codepage:65001',
    "/out:$out", '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll')
$icon = Join-Path $repo 'launcher\app.ico'
if (Test-Path -LiteralPath $icon) { $arguments += "/win32icon:$icon" }
& $csc @arguments @sources
if ($LASTEXITCODE -ne 0) { throw "csc failed (exit $LASTEXITCODE)" }
Write-Host "Built $out"
