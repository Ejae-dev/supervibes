<#
.SYNOPSIS
    Builds the SuperVibes 4D plugin in Release mode, then installs it for Revit 2025.

.DESCRIPTION
    Runs in one step:
      1. dotnet build -c Release
      2. .\installer\scripts\Install-SuperVibes4D.ps1

.PARAMETER SkipBuild
    Skip the build step and install whatever DLL already exists in the output folder.

.PARAMETER Uninstall
    Uninstall instead of building and installing.
#>
param(
    [switch]$SkipBuild,
    [switch]$Uninstall
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot  = $PSScriptRoot
$projPath  = Join-Path $repoRoot "src\SuperVibes4D\SuperVibes4D.csproj"
$installScript = Join-Path $repoRoot "installer\scripts\Install-SuperVibes4D.ps1"

if ($Uninstall) {
    & $installScript -Uninstall
    return
}

if (-not $SkipBuild) {
    Write-Host "Building SuperVibes 4D (Release|x64)..." -ForegroundColor Cyan
    dotnet build $projPath -c Release -r win-x64 --no-self-contained
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Build failed. Fix compilation errors before installing."
    }
    Write-Host "Build succeeded." -ForegroundColor Green
}

Write-Host ""
& $installScript
