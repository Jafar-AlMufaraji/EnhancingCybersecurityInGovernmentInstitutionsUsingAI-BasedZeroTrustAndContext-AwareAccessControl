#!/usr/bin/env pwsh
# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- Fast setup for Windows (PowerShell).
# Skips the 2-minute seed/train pipeline by copying pre-built artifacts into the run folder.
# Use on fresh clones when the committee / demo happens in the next 5 minutes.

$ErrorActionPreference = 'Stop'
Set-Location -Path $PSScriptRoot

$Prebuilt = 'prebuilt'
$RunDir   = 'Gateway.ConsoleTest\bin\Debug\net8.0'

Write-Host ''
Write-Host '========================================================================'
Write-Host '  Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- FAST SETUP'
Write-Host '========================================================================'

# 1. Build (still required -- DLLs do not ship with the prebuilt snapshot)
Write-Host ''
Write-Host '[1/3] dotnet build ...'
& dotnet build -v q
if ($LASTEXITCODE -ne 0) { Write-Host '[FATAL] build failed' -ForegroundColor Red; exit 2 }

# 2. Ensure target dir exists (build usually creates it)
if (-not (Test-Path $RunDir)) {
    New-Item -ItemType Directory -Path $RunDir -Force | Out-Null
}

# 3. Copy prebuilt DB + models + sidecars
Write-Host ''
Write-Host '[2/3] copying prebuilt artifacts ...'
Copy-Item -Path "$Prebuilt\aiztg.db"                   -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\model.zip"                  -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\model.zip.meta.json"        -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\network-model.zip"          -Destination $RunDir -Force
Copy-Item -Path "$Prebuilt\network-model.zip.meta.json" -Destination $RunDir -Force
Write-Host '       copied: aiztg.db, model.zip (+meta), network-model.zip (+meta)'

# 4. Summary
Write-Host ''
Write-Host '[3/3] ready.'
Get-ChildItem $RunDir\aiztg.db, $RunDir\model.zip, $RunDir\network-model.zip | Format-Table Name, Length, LastWriteTime -AutoSize

Write-Host ''
Write-Host '========================================================================'
Write-Host '  DONE. Run the UI:'
Write-Host '    cd ..\frontend\Gateway.UI'
Write-Host '    dotnet run'
Write-Host '========================================================================'
