#!/usr/bin/env bash
# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control — End-to-end backend demo rehearsal.
# Runs the full 8-scenario sweep with clean banners and a final DB summary.
# Use before committee demo day to verify everything is green on the target machine.

set -u  # fail on undefined vars (not -e: some scenarios print non-zero on deliberate mid-fail paths)

# Locate dotnet — prefer ~/.dotnet (user install) then system PATH.
if [ -d "$HOME/.dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi
if ! command -v dotnet >/dev/null 2>&1; then
    echo "[FATAL] dotnet not found in PATH or \$HOME/.dotnet" >&2
    exit 1
fi

cd "$(dirname "$0")" || { echo "[FATAL] cd to script dir failed" >&2; exit 1; }

DB=Gateway.ConsoleTest/bin/Debug/net8.0/aiztg.db
MODEL=Gateway.ConsoleTest/bin/Debug/net8.0/model.zip
NETWORK_MODEL=Gateway.ConsoleTest/bin/Debug/net8.0/network-model.zip

banner() {
    echo ""
    echo "========================================================================"
    echo "  $1"
    echo "========================================================================"
}

run_scenario() {
    banner "$2"
    if ! dotnet run --project Gateway.ConsoleTest -- "$1"; then
        echo ""
        echo "[DEMO-FAIL] '$1' exited non-zero"
        exit 2
    fi
}

# ---------- 0 · Build ----------
banner "BUILD — must be 0 errors, 0 warnings"
dotnet build -v q 2>&1 | tail -6
if ! dotnet build -v q >/dev/null 2>&1; then
    echo "[DEMO-FAIL] build failed" >&2
    exit 2
fi

# ---------- 1 · Clean slate ----------
banner "RESET — delete DB + model"
dotnet run --project Gateway.ConsoleTest -- reset

# ---------- 2 · Phase 1: Data Layer ----------
run_scenario "seed"   "PHASE 1 · Seed 5 depts / 50 employees / 80 devices / 200 docs / 3000 logs / 20 threat IPs"

# ---------- 3 · Phase 3: train login ML model (BehaviorPIP picks it up before Phase-2 scenarios) ----------
run_scenario "train-ml"          "PHASE 3 · Train login RandomizedPCA — expect AUC >= 0.60"

# ---------- 3b · Seed NetworkLogs so the network model has training data ----------
run_scenario "seed-network"      "DEMO · Seed NetworkLogs (Ping + PortScan + Resolve incl. unusual rows for ML)"

# ---------- 3c · Phase 3: train network ML model ----------
run_scenario "train-network-ml"  "PHASE 3 · Train network RandomizedPCA — second model, expect AUC >= 0.55"

# ---------- 4 · Phase 2: Zero Trust decision paths ----------
run_scenario "scenario-allow" "PHASE 2 · Scenario 1 — Normal login → Allow (score ~83)"
run_scenario "scenario-mfa"   "PHASE 2 · Scenario 2 — Unknown device + late night → MFA (score ~56) → OTP verified → session"
run_scenario "scenario-deny"  "PHASE 2 · Scenario 3 — Critical threat IP → formula bypass → Deny + AnomalyEvent"

# ---------- 5 · Phase 3: Network + IDS ----------
run_scenario "scan-network"   "PHASE 3 · Network scan — Ping + PortScan + Resolve on 127.0.0.1"
run_scenario "brute-force"    "PHASE 3 · Brute-force detection — inject 6 failures, run IDS, assert AnomalyEvent"
run_scenario "behavior-ml"    "PHASE 3 · BehaviorPIP with ML blend — normal ctx vs anomalous ctx"

# ---------- 5b · Demo seed — populate admin pages with varied sample data ----------
run_scenario "seed-demo"      "DEMO · Seed AccessRequests + AnomalyEvents + run IDS so admin pages show live data"

# ---------- 6 · DB summary ----------
banner "DB STATE AFTER FULL DEMO"
if command -v sqlite3 >/dev/null 2>&1; then
    sqlite3 "$DB" <<SQL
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
SQL
else
    echo "(sqlite3 not installed — skipping DB summary. Install with: sudo apt install sqlite3)"
fi

banner "FILES"
ls -lh "$DB" "$MODEL" "$NETWORK_MODEL" 2>&1 | awk '{print "  "$0}'

banner "DEMO COMPLETE — all scenarios green (incl. second network ML model)"
exit 0
