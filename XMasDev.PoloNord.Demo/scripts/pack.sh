#!/usr/bin/env bash
# Il platform team pubblica le renne addestrate nel feed aziendale (qui: una cartella locale).
set -euo pipefail

DEMO="$(cd "$(dirname "$0")/.." && pwd)"
FEED="$(cd "$DEMO/../XMasDev.PoloNord.Platform/feed" && pwd)"

dotnet pack "$DEMO/src/PoloNord.Hosting.Renne" -c Release -o "$FEED" "$@"

echo "🦌 Pacchetti nel feed $FEED:"
ls -1 "$FEED"/*.nupkg
