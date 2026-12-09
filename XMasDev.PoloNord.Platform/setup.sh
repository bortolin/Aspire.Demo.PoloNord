#!/usr/bin/env bash
# Genera la Configuration Source del Polo Nord con i percorsi assoluti di questa macchina
# e stampa come preparare il terminale degli elfi (elfo-env.sh).
set -euo pipefail

PLATFORM="$(cd "$(dirname "$0")" && pwd)"
REPO="$(git -C "$PLATFORM" rev-parse --show-toplevel)"

cat > "$PLATFORM/aspire.config.json" <<JSON
{
  "templateSources": {
    "polonord": {
      "path": "$PLATFORM/templates"
    }
  },
  "integrationSources": {
    "polonord": {
      "source": "$PLATFORM/feed",
      "patterns": [ "PoloNord.Hosting.*" ]
    }
  },
  "skillSources": {
    "polonord": {
      "repository": "$REPO",
      "plugins": [ "renne" ]
    }
  }
}
JSON

echo "🎄 Configuration Source scritta in $PLATFORM/aspire.config.json"
if [ -n "$(git -C "$REPO" status --porcelain -- "$PLATFORM/aspire.config.json")" ]; then
  echo
  echo "⚠️  La CLI legge la Configuration Source da Git: fai commit prima di 'aspire new'."
  echo "  git -C \"$REPO\" add \"$PLATFORM/aspire.config.json\" && git -C \"$REPO\" commit -m \"Configuration Source per questa macchina\""
fi
echo
echo "Per il terminale dell'elfo (va caricato, non eseguito):"
echo "  source \"$PLATFORM/elfo-env.sh\""
