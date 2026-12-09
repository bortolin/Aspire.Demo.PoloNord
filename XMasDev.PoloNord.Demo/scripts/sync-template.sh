#!/usr/bin/env bash
# Copia la slitta e i ServiceDefaults della demo nel template aziendale "polonord-slitta".
set -euo pipefail

DEMO="$(cd "$(dirname "$0")/.." && pwd)"
TEMPLATE="$(cd "$DEMO/../XMasDev.PoloNord.Platform/templates/polonord-slitta" && pwd)"

for progetto in PoloNord.Slitta PoloNord.ServiceDefaults; do
  rsync -a --delete --exclude bin --exclude obj --exclude .DS_Store \
    "$DEMO/src/$progetto/" "$TEMPLATE/src/$progetto/"
done

echo "🎁 Template aggiornato: $TEMPLATE"
