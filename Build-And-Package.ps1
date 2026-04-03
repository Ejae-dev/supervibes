<#
.SYNOPSIS
    Builds SuperVibes4D.dll and produces a single distributable installer .exe.

.DESCRIPTION
    Runs on the DEVELOPER machine (Windows, Revit 2025 installed, .NET 8 SDK installed).
    End-user machines need ONLY Revit 2025 — no dev tools required.

    Steps performed:
      1. Build SuperVibes4D.dll in Release mode
      2. Auto-install Inno Setup if not already present
      3. Compile the Inno Setup script → SuperVibes4D_Setup_<version>.exe
      4. Print the path to the finished installer

.PARAMETER Version
    Semantic version stamped into the installer (default: 1.0.0)

.PARAMETER SkipBuild
    Skip the dotnet build step; use whatever .dll is already in the output folder.

.EXAMPLE
    .\Build-And-Package.ps1
    .\Build-And-Package.ps1 -Version "1.2.0"
    .\Build-And-Package.ps1 -SkipBuild
#>
param(
    [string]$Version   = "1.0.0",
    [switch]$SkipBuild
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# ── Paths ──────────────────────────────────────────────────────────────────
$repoRoot    = $PSScriptRoot
$projPath    = Join-Path $repoRoot "src\SuperVibes4D\SuperVibes4D.csproj"
$buildOut    = Join-Path $repoRoot "src\SuperVibes4D\bin\Release\net8.0-windows"
$innoScript  = Join-Path $repoRoot "installer\inno\SuperVibes4D.iss"
$outputDir   = Join-Path $repoRoot "installer\output"
$addinSrc    = Join-Path $repoRoot "src\SuperVibes4D\SuperVibes4D.addin"

# ── Helper: check Revit 2025 is installed ──────────────────────────────────
$revitExe = "C:\Program Files\Autodesk\Revit 2025\Revit.exe"
if (-not (Test-Path $revitExe)) {
    Write-Error @"
Revit 2025 does not appear to be installed at:
  $revitExe

The plugin cannot be built without RevitAPI.dll.
Install Revit 2025 from your Autodesk account and try again.
"@
}

# ── Step 1: Build the plugin ───────────────────────────────────────────────
if (-not $SkipBuild) {
    Write-Host ""
    Write-Host "Step 1/3  Building SuperVibes4D (Release|x64)..." -ForegroundColor Cyan
    dotnet build $projPath -c Release -p:Platform=x64 -p:Version=$Version
    if ($LASTEXITCODE -ne 0) { Write-Error "dotnet build failed." }
    Write-Host "Build succeeded." -ForegroundColor Green
} else {
    Write-Host "Step 1/3  Skipping build (--SkipBuild specified)." -ForegroundColor Yellow
}

$dllPath = Join-Path $buildOut "SuperVibes4D.dll"
if (-not (Test-Path $dllPath)) {
    Write-Error "SuperVibes4D.dll not found at:`n  $dllPath`nRun without -SkipBuild to build first."
}

# ── Step 2: Ensure Inno Setup is installed ─────────────────────────────────
Write-Host ""
Write-Host "Step 2/3  Checking for Inno Setup..." -ForegroundColor Cyan

$isccPaths = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\iscc.exe",
    "$env:ProgramFiles\Inno Setup 6\iscc.exe"
)
$iscc = $isccPaths | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $iscc) {
    Write-Host "  Inno Setup not found — installing via winget..." -ForegroundColor Yellow
    winget install JRSoftware.InnoSetup --silent --accept-source-agreements
    if ($LASTEXITCODE -ne 0) { Write-Error "winget install of Inno Setup failed. Install manually from https://jrsoftware.org/isdl.php" }

    # Refresh path
    $iscc = $isccPaths | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $iscc) { Write-Error "Inno Setup installed but iscc.exe not found. Open a new shell and re-run." }
}
Write-Host "  Inno Setup found: $iscc" -ForegroundColor Green

# ── Step 3: Compile the Inno Setup script ─────────────────────────────────
Write-Host ""
Write-Host "Step 3/3  Compiling installer..." -ForegroundColor Cyan

# Ensure output dir exists
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

# Stage the .addin file next to the .iss so Inno can find it
$innoDir  = Split-Path $innoScript
$stagedAddin = Join-Path $innoDir "SuperVibes4D.addin"
Copy-Item $addinSrc $stagedAddin -Force

# Pass Version and paths as defines so the .iss file needs zero editing
& $iscc $innoScript `
    /DAppVersion=$Version `
    /DBuildOut="$buildOut" `
    /DResSrc="$(Join-Path $repoRoot 'src\SuperVibes4D\Resources')" `
    /DOutputDir="$outputDir"

if ($LASTEXITCODE -ne 0) { Write-Error "Inno Setup compilation failed." }

# ── Done ───────────────────────────────────────────────────────────────────
$outputExe = Join-Path $outputDir "SuperVibes4D_Setup_$Version.exe"
Write-Host ""
Write-Host "═══════════════════════════════════════════════════" -ForegroundColor Green
Write-Host " Installer ready:" -ForegroundColor Green
Write-Host "   $outputExe" -ForegroundColor White
Write-Host ""
Write-Host " Share this single .exe with your colleagues." -ForegroundColor Green
Write-Host " They only need Revit 2025 — nothing else." -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════" -ForegroundColor Green

# Open the output folder in Explorer for convenience
Start-Process explorer.exe $outputDir
