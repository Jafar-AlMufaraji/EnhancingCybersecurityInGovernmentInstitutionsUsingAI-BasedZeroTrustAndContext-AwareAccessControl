#!/usr/bin/env pwsh
# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- End-to-end backend demo rehearsal for Windows (PowerShell).
# Runs the full 8-scenario sweep with clean banners and a final DB summary.
# Mirror of demo.sh -- use before committee demo day to verify everything is green.

$ErrorActionPreference = 'Stop'

Set-Location -Path $PSScriptRoot

$Db    = 'Gateway.ConsoleTest\bin\Debug\net8.0\aiztg.db'
$Model = 'Gateway.ConsoleTest\bin\Debug\net8.0\model.zip'

function Write-Banner {
    param([Parameter(Mandatory)][string]$Title)
    Write-Host ''
    Write-Host ('=' * 72)
    Write-Host "  $Title"
    Write-Host ('=' * 72)
}

function Invoke-Scenario {
    param(
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][string]$Title
    )
    Write-Banner $Title
    & dotnet run --project Gateway.ConsoleTest -- $Name
    if ($LASTEXITCODE -ne 0) {
        Write-Host ''
        Write-Host "[DEMO-FAIL] '$Name' exited $LASTEXITCODE" -ForegroundColor Red
        exit 2
    }
}

# ---------- 0 . Prerequisite check ----------
$null = Get-Command dotnet -ErrorAction SilentlyContinue
if ($? -eq $false) {
    Write-Host '[FATAL] dotnet not found in PATH' -ForegroundColor Red
    exit 1
}

# ---------- 1 . Build ----------
Write-Banner 'BUILD -- must be 0 errors, 0 warnings'
& dotnet build -v q
if ($LASTEXITCODE -ne 0) {
    Write-Host '[DEMO-FAIL] build failed' -ForegroundColor Red
    exit 2
}

# ---------- 2 . Clean slate ----------
Write-Banner 'RESET -- delete DB + model'
& dotnet run --project Gateway.ConsoleTest -- reset

# ---------- 3 . Phase 1: Data Layer ----------
Invoke-Scenario 'seed' 'PHASE 1 . Seed 5 depts / 50 employees / 80 devices / 200 docs / 3000 logs / 20 threat IPs'

# ---------- 4 . Phase 3: train login ML model (BehaviorPIP picks it up before Phase-2 scenarios) ----------
Invoke-Scenario 'train-ml' 'PHASE 3 . Train login RandomizedPCA -- expect AUC >= 0.60'

# ---------- 4b . Seed NetworkLogs so the network model has training data ----------
Invoke-Scenario 'seed-network' 'DEMO . Seed NetworkLogs (Ping + PortScan + Resolve incl. unusual rows for ML)'

# ---------- 4c . Phase 3: train network ML model (second RandomizedPCA) ----------
Invoke-Scenario 'train-network-ml' 'PHASE 3 . Train network RandomizedPCA -- second model, expect AUC >= 0.55'

# ---------- 5 . Phase 2: Zero Trust decision paths ----------
Invoke-Scenario 'scenario-allow' 'PHASE 2 . Scenario 1 -- Normal login -> Allow (score ~83)'
Invoke-Scenario 'scenario-mfa'   'PHASE 2 . Scenario 2 -- Unknown device + late night -> MFA -> OTP verified -> session'
Invoke-Scenario 'scenario-deny'  'PHASE 2 . Scenario 3 -- Critical threat IP -> formula bypass -> Deny + AnomalyEvent'

# ---------- 6 . Phase 3: Network + IDS ----------
Invoke-Scenario 'scan-network' 'PHASE 3 . Network scan -- Ping + PortScan + Resolve on 127.0.0.1'
Invoke-Scenario 'brute-force'  'PHASE 3 . Brute-force detection -- inject 6 failures, run IDS, assert AnomalyEvent'
Invoke-Scenario 'behavior-ml'  'PHASE 3 . BehaviorPIP with ML blend -- normal ctx vs anomalous ctx'

# ---------- 6b . Demo seed -- populate admin pages with varied sample data ----------
Invoke-Scenario 'seed-demo'    'DEMO . Seed AccessRequests + AnomalyEvents + run IDS so admin pages show live data'

# ---------- 7 . DB summary ----------
Write-Banner 'DB STATE AFTER FULL DEMO'
$sqlite = Get-Command sqlite3 -ErrorAction SilentlyContinue
if ($null -ne $sqlite) {
    $sql = @'
.mode column
.headers on
SELECT 'AccessRequests' AS Table_, COUNT(*) AS Rows FROM AccessRequests
UNION ALL SELECT 'TrustScoreRecords', COUNT(*) FROM TrustScoreRecords
UNION ALL SELECT 'AnomalyEvents', COUNT(*) FROM AnomalyEvents
UNION ALL SELECT 'Sessions', COUNT(*) FROM Sessions
UNION ALL SELECT 'OtpChallenges', COUNT(*) FROM OtpChallenges
UNION ALL SELECT 'NetworkLogs', COUNT(*) FROM NetworkLogs;

SELECT '' AS '';
SELECT 'Decisions by kind:' AS _;
SELECT CASE Decision WHEN 0 THEN 'Allow' WHEN 1 THEN 'Mfa' WHEN 2 THEN 'Deny' END AS Decision,
       COUNT(*) AS Count
FROM AccessRequests GROUP BY Decision;

SELECT '' AS '';
SELECT 'Anomaly events by kind:' AS _;
SELECT CASE Kind WHEN 0 THEN 'BruteForce' WHEN 1 THEN 'PortScan' WHEN 2 THEN 'UnusualTraffic'
                 WHEN 3 THEN 'NewDevice' WHEN 4 THEN 'MLAnomaly' WHEN 5 THEN 'PolicyDenied'
                 END AS Kind,
       COUNT(*) AS Count
FROM AnomalyEvents GROUP BY Kind;
'@
    $sql | & sqlite3 $Db
} else {
    Write-Host '(sqlite3 not installed -- skipping DB summary. Install from https://sqlite.org/download.html or via winget install SQLite.SQLite)'
}

Write-Banner 'FILES'
Get-Item $Db, $Model | Format-Table Name, Length, LastWriteTime -AutoSize

Write-Banner 'DEMO COMPLETE -- all 8 scenarios green'
exit 0
