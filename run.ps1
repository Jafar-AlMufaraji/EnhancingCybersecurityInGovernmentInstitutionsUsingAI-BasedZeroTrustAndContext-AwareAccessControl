#!/usr/bin/env pwsh
# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- One-command launcher (Windows).
# From a fresh clone: builds everything, restores the prebuilt DB + ML models,
# and launches the Avalonia UI. No seeding, no training, no waiting.
#
# Usage:  .\run.ps1

$ErrorActionPreference = 'Stop'
Set-Location -Path $PSScriptRoot

Write-Host ''
Write-Host '========================================================================'
Write-Host '  Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- One-command launcher'
Write-Host '========================================================================'

# ---------- 1. Sanity: dotnet available ----------
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host '[FATAL] dotnet not found. Install .NET 8 SDK from https://dotnet.microsoft.com/download' -ForegroundColor Red
    exit 1
}

# ---------- 2. Build backend (produces bin/Debug/net8.0/) ----------
Write-Host ''
Write-Host '[1/4] Building backend ...'
Push-Location 'backend'
& dotnet build -v q
if ($LASTEXITCODE -ne 0) { Pop-Location; Write-Host '[FATAL] backend build failed' -ForegroundColor Red; exit 2 }

# ---------- 3. Restore prebuilt DB + models into the run folder ----------
Write-Host ''
Write-Host '[2/4] Restoring prebuilt DB + ML models ...'
$RunDir   = 'Gateway.ConsoleTest\bin\Debug\net8.0'
$Prebuilt = 'prebuilt'
if (-not (Test-Path $RunDir))   { New-Item -ItemType Directory -Path $RunDir -Force | Out-Null }
if (-not (Test-Path $Prebuilt)) { Pop-Location; Write-Host '[FATAL] backend\prebuilt\ missing' -ForegroundColor Red; exit 2 }

Copy-Item -Path "$Prebuilt\aiztg.db"                    -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\model.zip"                   -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\model.zip.meta.json"         -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\network-model.zip"           -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\network-model.zip.meta.json" -Destination $RunDir -Force
Write-Host '       restored: aiztg.db, model.zip (+meta), network-model.zip (+meta)'
Pop-Location

# ---------- 4. Build frontend (first run may download Avalonia) ----------
Write-Host ''
Write-Host '[3/4] Building frontend ...'
Push-Location 'frontend\Gateway.UI'
& dotnet build -v q
if ($LASTEXITCODE -ne 0) { Pop-Location; Write-Host '[FATAL] frontend build failed' -ForegroundColor Red; exit 2 }

# ---------- 5. Launch UI ----------
Write-Host ''
Write-Host '[4/4] Launching UI ...'
Write-Host ''
Write-Host '========================================================================'
Write-Host '  Login examples (password = Seed@Emp<ID>):'
Write-Host '    Admin    : noor.albasri.3        / Seed@Emp3'
Write-Host '    Manager  : noor.albaghdadi.1     / Seed@Emp1'
Write-Host '    Employee : maryam.albaghdadi.4   / Seed@Emp4'
Write-Host '========================================================================'
Write-Host ''

& dotnet run --no-build
Pop-Location
