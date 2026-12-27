#!/usr/bin/env bash
# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- Fast setup (Linux/macOS).
# Skips the 2-minute seed/train pipeline by copying pre-built artifacts into the run folder.

set -u
cd "$(dirname "$0")" || exit 1

# Locate dotnet
if [ -d "$HOME/.dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi
if ! command -v dotnet >/dev/null 2>&1; then
    echo "[FATAL] dotnet not found in PATH or \$HOME/.dotnet" >&2
    exit 1
fi

PREBUILT="prebuilt"
RUN_DIR="Gateway.ConsoleTest/bin/Debug/net8.0"

echo ""
echo "========================================================================"
echo "  Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control -- FAST SETUP"
echo "========================================================================"

echo ""
echo "[1/3] dotnet build ..."
if ! dotnet build -v q; then
    echo "[FATAL] build failed" >&2
    exit 2
fi

mkdir -p "$RUN_DIR"

echo ""
echo "[2/3] copying prebuilt artifacts ..."
cp "$PREBUILT/aiztg.db"                    "$RUN_DIR/"
cp "$PREBUILT/model.zip"                   "$RUN_DIR/"
cp "$PREBUILT/model.zip.meta.json"         "$RUN_DIR/"
cp "$PREBUILT/network-model.zip"           "$RUN_DIR/"
cp "$PREBUILT/network-model.zip.meta.json" "$RUN_DIR/"
echo "       copied: aiztg.db, model.zip (+meta), network-model.zip (+meta)"

echo ""
echo "[3/3] ready."
ls -lh "$RUN_DIR/aiztg.db" "$RUN_DIR/model.zip" "$RUN_DIR/network-model.zip"

echo ""
echo "========================================================================"
echo "  DONE. Run the UI:"
echo "    cd ../frontend/Gateway.UI"
echo "    dotnet run"
echo "========================================================================"
