# Builds Shroomfall for Windows and pushes it to itch.io; the itch app on other PCs then updates itself.
# Run from the repo root.
# Usage:  .\publish.ps1 -Version 0.1.0            (build + push)
#         .\publish.ps1 -Version 0.1.0 -SkipBuild (push the existing build folder only)
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

# --- Fill in once ---
$ItchTarget = 'bluecatstudio/shroomfall:windows'   # <itch username>/<project url name>:<channel>, from bluecatstudio.itch.io/shroomfall
$Unity      = 'C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Unity.exe'   # must match ProjectSettings/ProjectVersion.txt
# --------------------

$Project  = Join-Path $PSScriptRoot 'Shroomfall'
$BuildDir = Join-Path $Project 'Builds\Windows'   # Shroomfall/Builds/ is git-ignored
$LogFile  = Join-Path $Project 'Builds\build.log'

# butler comes with the itch app; take its newest copy unless one is on PATH
$Butler = (Get-Command butler -ErrorAction SilentlyContinue).Source
if (-not $Butler) {
    $Butler = Get-ChildItem "$env:APPDATA\itch\broth\butler\versions" -Recurse -Filter butler.exe -ErrorAction SilentlyContinue |
        Sort-Object { [version]$_.Directory.Name } -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $Butler) { throw 'butler not found: install the itch app or butler.' }

if (-not $SkipBuild) {
    # Unity refuses a batch build while the project is open in the editor
    if (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like "*$Project*" }) {
        throw 'Close the Shroomfall project in the Unity editor first.'
    }

    # Fresh folder so files from older builds are never shipped
    if (Test-Path $BuildDir) { Remove-Item $BuildDir -Recurse -Force }
    New-Item -ItemType Directory -Force (Split-Path $LogFile) | Out-Null

    Write-Host "Building $Version (log: $LogFile)..."
    $p = Start-Process $Unity -Wait -PassThru -ArgumentList @(
        '-batchmode', '-quit', '-nographics',
        '-projectPath', "`"$Project`"",
        '-executeMethod', 'BuildScript.BuildWindows',
        '-buildPath', "`"$BuildDir`"",
        '-buildVersion', $Version,   # not -version: Unity treats that as "print the editor version and quit"
        '-logFile', "`"$LogFile`"")
    if ($p.ExitCode -ne 0) { throw "Unity build failed (exit $($p.ExitCode)); see $LogFile" }
}

if (-not (Test-Path (Join-Path $BuildDir 'Shroomfall.exe'))) { throw "No build at $BuildDir" }

Write-Host "Pushing $Version to $ItchTarget..."
& $Butler push $BuildDir $ItchTarget --userversion $Version --ignore '*_DoNotShip*'
if ($LASTEXITCODE -ne 0) { throw "butler push failed (exit $LASTEXITCODE)" }

Write-Host "Done. Check processing with: & '$Butler' status $ItchTarget"
