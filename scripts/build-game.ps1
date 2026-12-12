# Builds The Legend of Spyro: The Eternal Night as a native Windows program from a disc image the player owns.
# Runs the ps2-native-recomp pipeline in work\recomp (prepared by scripts\prepare_recomp.py) without its app:
#   1. tools   scripts\portable.ps1: clang, CMake, Ninja, Python, bash (official downloads, pinned SHA-256), once
#   2. setup   bash scripts/setup.sh --native-only: SDL2, wgpu, the shader compiler and the translator, once
#   3. port    bash scripts/port.sh: extracts the program from the disc, applies games\<name>\fixes.pnach and the chosen
#              extras, translates it to C++, test-runs it to find more code, compiles the game
#   4. play    writes work\play.cmd, which starts the game the way port.sh says
# Every step prints a line "@stage <id>" first, so a launcher can follow it. Nothing of the game is stored outside
# work\recomp\games\<name>.
#
#   powershell -ExecutionPolicy Bypass -File scripts\build-game.ps1 -Iso "D:\Jogos\Eternal Night.iso"
#   ... -Pnach file.pnach -Section "60 FPS"     extras from a PCSX2 patch file (repeatable sections)
#   ... -Pnach file.pnach -Sections "a|b"       the same, several sections in one text (-File cannot pass a list)
#   ... -Widescreen                                 tell the game the screen is 16:9
#   ... -Faster                                     only fold in the vector programs recorded while playing
param(
    [Parameter(Mandatory = $true)][string]$Iso,
    [string]$Recomp = '',
    [string]$Pnach = '',
    [string[]]$Section = @(),
    [string]$Sections = '',
    [switch]$Widescreen,
    [switch]$Faster
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2

# Windows PowerShell 5.1 leaves $PSScriptRoot empty in parameter defaults: work out the folders here.
$here = $PSScriptRoot
if (-not $here) { $here = Split-Path -Parent $MyInvocation.MyCommand.Path }
$repo = Split-Path -Parent $here
if (-not $Recomp) { $Recomp = Join-Path $repo 'work\recomp' }
$Recomp = [IO.Path]::GetFullPath($Recomp)
$game = Get-Content -LiteralPath (Join-Path $repo 'game\game.json') -Raw | ConvertFrom-Json
$name = $game.name
$tools = Join-Path $Recomp 'tools\portable'
$bash = Join-Path $tools 'mingit\usr\bin\bash.exe'

function Stage([string]$id, [string]$text) {
    Write-Host "@stage $id"
    Write-Host "== $text"
}

# bash.exe from MinGit takes C:/dir/file
function Posix([string]$path) { ([IO.Path]::GetFullPath($path)) -replace '\\', '/' }

function Run-Bash([string[]]$arguments) {
    & $bash @arguments
    if ($LASTEXITCODE -ne 0) { throw "bash $($arguments[0]) failed (exit $LASTEXITCODE)" }
}

if (-not (Test-Path -LiteralPath (Join-Path $Recomp '.spyro-prepared'))) {
    throw "$Recomp is not prepared: run  python3 scripts/prepare_recomp.py  first"
}
if (-not (Test-Path -LiteralPath $Iso)) { throw "disc image not found: $Iso" }
if ($Iso.Contains("'")) { throw "the disc image path must not contain an apostrophe: $Iso" }
if ($Pnach -and -not (Test-Path -LiteralPath $Pnach)) { throw "patch file not found: $Pnach" }

# The project's entry points join the ones port.sh found before (an update of the port can bring new ones; the
# installer leaves this file alone when it is there, so nothing found on this computer is lost)
$entriesFrom = Join-Path $repo 'game\entries.txt'
$entriesTo = Join-Path $Recomp "games\$name\entries.txt"
if (Test-Path -LiteralPath $entriesFrom) {
    $have = @()
    if (Test-Path -LiteralPath $entriesTo) { $have = @(Get-Content -LiteralPath $entriesTo | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
    $known = @{}
    foreach ($t in $have) { $known[[Convert]::ToUInt32($t, 16)] = $true }
    $new = @(Get-Content -LiteralPath $entriesFrom | ForEach-Object { $_.Trim() } | Where-Object { $_ -and -not $known.ContainsKey([Convert]::ToUInt32($_, 16)) })
    if ($new.Count -gt 0) {
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $entriesTo) | Out-Null
        $text = ''
        if ($have.Count -gt 0) {
            $old = [IO.File]::ReadAllText($entriesTo)
            if ($old.Length -gt 0 -and -not $old.EndsWith("`n")) { $text = "`n" }
        }
        $text += ($new -join "`n") + "`n"
        [IO.File]::AppendAllText($entriesTo, $text, (New-Object Text.UTF8Encoding $false))
        Write-Host "entries.txt: $($new.Count) new entry points"
    }
}

Stage 'tools' 'Build tools'
$portable = Join-Path $Recomp 'scripts\portable.ps1'
# Windows PowerShell 5.1 turns redirected stderr lines of a program into errors, which "Stop" would make fatal
$ErrorActionPreference = 'Continue'
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $portable -Check *> $null
$checked = $LASTEXITCODE
$ErrorActionPreference = 'Stop'
if ($checked -ne 0) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $portable -ForApp
    if ($LASTEXITCODE -ne 0) { throw 'downloading the build tools failed' }
} else {
    Write-Host 'already there'
}

# From here on only the portable tools are on the PATH (env.ps1 clears the rest of the environment of this process).
$saved = [Environment]::GetEnvironmentVariables('Process')
try {
    # In a script block of its own: env.ps1 uses variables such as $name and $root, which dot-sourcing it here would
    # overwrite (the environment it changes belongs to the process, so it still applies to the commands below)
    & { . (Join-Path $tools 'env.ps1') -Quiet -Keep 'PS2_JOBS', 'PS2_SCALE' }
    Push-Location -LiteralPath $Recomp
    try {
        Stage 'setup' 'Libraries and translator'
        Run-Bash @((Posix (Join-Path $Recomp 'scripts\setup.sh')), '--native-only')

        Stage 'port' $(if ($Faster) { 'Making the game faster' } else { 'Building the game' })
        $arguments = @((Posix (Join-Path $Recomp 'scripts\port.sh')), $name, (Posix $Iso), '--native-only')
        if ($Pnach) {
            $arguments += @('--pnach', (Posix $Pnach))
            $wanted = @($Section) + @($Sections -split '\|' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
            foreach ($s in $wanted) { $arguments += @('--pnach-section', $s) }
        }
        if ($Widescreen) { $arguments += '--widescreen' }
        if ($Faster) { $arguments += '--no-explore' }
        Run-Bash $arguments
        # fixes.pnach always makes a patched copy of the program: without it the menu and the HUD stay invisible
        $fixes = Join-Path $Recomp "games\$name\fixes.pnach"
        $patchedElf = Join-Path $Recomp "games\$name\patched\$($game.elf)"
        if ((Test-Path -LiteralPath $fixes) -and -not (Test-Path -LiteralPath $patchedElf)) {
            throw "the build did not apply games\$name\fixes.pnach (no $patchedElf)"
        }
    } finally {
        Pop-Location
    }
} finally {
    foreach ($key in @([Environment]::GetEnvironmentVariables('Process').Keys)) {
        if (-not $saved.Contains($key)) { [Environment]::SetEnvironmentVariable($key, $null, 'Process') }
    }
    foreach ($key in @($saved.Keys)) { [Environment]::SetEnvironmentVariable($key, [string]$saved[$key], 'Process') }
}

Stage 'play' 'Start file'
# The same line port.sh prints ("Play it natively"): the patched program when patches were applied, their run-time list,
# 16:9 when asked for. Paths are relative to work\recomp.
$gameDir = "games\$name"
$exe = "build\native-$name\ps2run.exe"
if (-not (Test-Path -LiteralPath (Join-Path $Recomp $exe))) { throw "the build did not make $exe" }
$line = '"{0}"' -f $exe
$patched = "$gameDir\patched\$($game.elf)"
if (Test-Path -LiteralPath (Join-Path $Recomp $patched)) { $line += ' "{0}"' -f $patched }
$line += ' --disc "{0}\disc.iso" --window --game-dir "{0}" --memcard "{0}\{1}.ps2"' -f $gameDir, $name
if ($Widescreen) { $line += ' --widescreen' }
if (Test-Path -LiteralPath (Join-Path $Recomp "$gameDir\patches.txt")) { $line += ' --patches "{0}\patches.txt"' -f $gameDir }
$play = Join-Path (Split-Path -Parent $Recomp) 'play.cmd'
$relative = [IO.Path]::GetFileName($Recomp)
Set-Content -LiteralPath $play -Encoding ASCII -Value @(
    '@echo off',
    'rem Made by scripts\build-game.ps1: starts the game built in work\recomp.',
    ('cd /d "%~dp0{0}"' -f $relative),
    ('start "" {0}' -f $line)
)
Write-Host "Ready. Start the game with: $play"
