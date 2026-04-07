<#
.SYNOPSIS
    Installs (or uninstalls) the SuperVibes 4D Revit plugin.

.DESCRIPTION
    Copies SuperVibes4D.dll and SuperVibes4D.addin into the Revit 2025 addins
    folder so that Revit loads the plugin on next launch.

    No admin rights required — installs per-user.

.PARAMETER Uninstall
    If specified, removes the plugin files instead of installing.

.PARAMETER DllSource
    Path to the compiled SuperVibes4D.dll.
    Defaults to the Release build output relative to this script.

.PARAMETER AddinSource
    Path to SuperVibes4D.addin.
    Defaults to the project source relative to this script.

.EXAMPLE
    # Install (run from repo root or pass explicit paths)
    .\installer\scripts\Install-SuperVibes4D.ps1

.EXAMPLE
    # Uninstall
    .\installer\scripts\Install-SuperVibes4D.ps1 -Uninstall
#>

[CmdletBinding()]
param(
    [switch]$Uninstall,

    [string]$DllSource = "",
    [string]$AddinSource = ""
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# ── Paths ──────────────────────────────────────────────────────────────────
$scriptDir = $PSScriptRoot
$repoRoot  = (Resolve-Path (Join-Path $scriptDir "..\..")).Path

if (-not $DllSource) {
    $DllSource = Join-Path $repoRoot "src\SuperVibes4D\bin\Release\net8.0-windows\SuperVibes4D.dll"
}
if (-not $AddinSource) {
    $AddinSource = Join-Path $repoRoot "src\SuperVibes4D\SuperVibes4D.addin"
}

$revitAddinsDir = Join-Path $env:APPDATA "Autodesk\Revit\Addins\2025"
$pluginDir      = Join-Path $revitAddinsDir "SuperVibes4D"
$iconsDir       = Join-Path $pluginDir "Icons"

$targetDll   = Join-Path $pluginDir "SuperVibes4D.dll"
$targetAddin = Join-Path $revitAddinsDir "SuperVibes4D.addin"

# ── Uninstall ──────────────────────────────────────────────────────────────
if ($Uninstall) {
    Write-Host "Uninstalling SuperVibes 4D..." -ForegroundColor Yellow

    if (Test-Path $pluginDir) {
        Remove-Item -Recurse -Force $pluginDir
        Write-Host "  Removed: $pluginDir"
    }
    if (Test-Path $targetAddin) {
        Remove-Item -Force $targetAddin
        Write-Host "  Removed: $targetAddin"
    }

    Write-Host "SuperVibes 4D uninstalled successfully." -ForegroundColor Green
    return
}

# ── Install ────────────────────────────────────────────────────────────────
Write-Host "Installing SuperVibes 4D for Revit 2025..." -ForegroundColor Cyan

# Validate source files
if (-not (Test-Path $DllSource)) {
    Write-Error @"
SuperVibes4D.dll not found at:
  $DllSource

Build the project first:
  cd src\SuperVibes4D
  dotnet build -c Release
"@
}
if (-not (Test-Path $AddinSource)) {
    Write-Error "SuperVibes4D.addin not found at: $AddinSource"
}

# Create target directories
New-Item -ItemType Directory -Force -Path $pluginDir  | Out-Null
New-Item -ItemType Directory -Force -Path $iconsDir   | Out-Null
New-Item -ItemType Directory -Force -Path $revitAddinsDir | Out-Null

# Copy DLL (and any sibling files from the build output directory)
$buildDir = Split-Path $DllSource
Get-ChildItem $buildDir -File | Where-Object { $_.Name -notmatch "^Revit" } | ForEach-Object {
    Copy-Item $_.FullName -Destination $pluginDir -Force
    Write-Host "  Copied: $($_.Name)"
}

# Copy optional icon files if they exist next to this script
$iconSource = Join-Path $scriptDir "Icons"
if (Test-Path $iconSource) {
    Copy-Item (Join-Path $iconSource "*.png") -Destination $iconsDir -Force -ErrorAction SilentlyContinue
    Write-Host "  Copied icons to: $iconsDir"
}

# Copy .addin manifest to Revit\Addins\2025\ (NOT inside the plugin subfolder)
Copy-Item $AddinSource -Destination $targetAddin -Force
Write-Host "  Copied: SuperVibes4D.addin"

# Update the DLL path in the .addin file to point to the installed location
$addinContent = Get-Content $targetAddin -Raw
$addinContent = $addinContent -replace '<Assembly>SuperVibes4D\.dll</Assembly>',
    "<Assembly>$targetDll</Assembly>"
Set-Content $targetAddin $addinContent -Encoding UTF8
Write-Host "  Updated .addin Assembly path to: $targetDll"

Write-Host ""
Write-Host "SuperVibes 4D installed successfully." -ForegroundColor Green
Write-Host "Restart Revit 2025 to load the plugin." -ForegroundColor Yellow
