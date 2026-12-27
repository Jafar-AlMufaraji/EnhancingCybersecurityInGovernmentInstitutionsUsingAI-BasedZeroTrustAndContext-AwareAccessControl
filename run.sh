#!/usr/bin/env bash
# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- One-command launcher (Linux/macOS).
# From a fresh clone: builds everything, restores the prebuilt DB + ML models,
# and launches the Avalonia UI. No seeding, no training, no waiting.
#
# Usage:  ./run.sh

set -u
cd "$(dirname "$0")" || exit 1

# Locate dotnet
if [ -d "$HOME/.dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi
if [ -d "$HOME/.dotnet-merged" ]; then
    export DOTNET_ROOT="$HOME/.dotnet-merged"
    export PATH="$DOTNET_ROOT:$PATH"
fi
if ! command -v dotnet >/dev/null 2>&1; then
    echo "[FATAL] dotnet not found. Install .NET 8 SDK." >&2
    exit 1
fi

echo ""
echo "========================================================================"
echo "  Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- One-command launcher"
echo "========================================================================"

# 1. Build backend
echo ""
echo "[1/4] Building backend ..."
(cd backend && dotnet build -v q) || { echo "[FATAL] backend build failed" >&2; exit 2; }

# 2. Restore prebuilt DB + models
echo ""
echo "[2/4] Restoring prebuilt DB + ML models ..."
RUN_DIR="backend/Gateway.ConsoleTest/bin/Debug/net8.0"
PREBUILT="backend/prebuilt"
mkdir -p "$RUN_DIR"
[ -d "$PREBUILT" ] || { echo "[FATAL] $PREBUILT missing" >&2; exit 2; }

cp "$PREBUILT/aiztg.db"                    "$RUN_DIR/"
cp "$PREBUILT/model.zip"                   "$RUN_DIR/"
cp "$PREBUILT/model.zip.meta.json"         "$RUN_DIR/"
cp "$PREBUILT/network-model.zip"           "$RUN_DIR/"
cp "$PREBUILT/network-model.zip.meta.json" "$RUN_DIR/"
echo "       restored: aiztg.db, model.zip (+meta), network-model.zip (+meta)"

# 3. Build frontend
echo ""
echo "[3/4] Building frontend ..."
(cd frontend/Gateway.UI && dotnet build -v q) || { echo "[FATAL] frontend build failed" >&2; exit 2; }

# 4. Launch UI
echo ""
echo "[4/4] Launching UI ..."
echo ""
echo "========================================================================"
echo "  Login examples (password = Seed@Emp<ID>):"
echo "    Admin    : noor.albasri.3        / Seed@Emp3"
echo "    Manager  : noor.albaghdadi.1     / Seed@Emp1"
echo "    Employee : maryam.albaghdadi.4   / Seed@Emp4"
echo "========================================================================"
echo ""

cd frontend/Gateway.UI
exec dotnet run --no-build
