#!/usr/bin/env bash
# Porta AppHost.cs allo stato di uno step, commentando o scommentando i blocchi "#region step-N".
#   step 0      → attivo solo il blocco step-0 (AddDotnetProject)
#   step 1..3   → attivi i blocchi da step-1 a step-N, step-0 commentato
#   step 4..7   → come step 3: bufera, URL e console sono già dentro AddSlitta/AddRenna
#
# Uso:  scripts/apphost-step.sh 0         (inizio della sessione)
#       scripts/apphost-step.sh 3         (versione completa, uguale a quella committata)
#
# Nei blocchi ci sono solo righe di codice: la descrizione sta sulla riga #region.
set -euo pipefail

step="${1:?Uso: $0 <numero dello step, 0-7>}"
[[ "$step" =~ ^[0-9]+$ ]] || { echo "❌ Step non valido: $step"; exit 1; }

apphost="$(cd "$(dirname "$0")/.." && pwd)/src/PoloNord.AppHost/AppHost.cs"
tmp="$(mktemp)"

awk -v step="$step" '
  /^#region step-[0-9]+/ {
    match($0, /step-[0-9]+/); n = substr($0, RSTART + 5, RLENGTH - 5) + 0
    attivo = (n == 0) ? (step == 0) : (n <= step)
    dentro = 1; print; next
  }
  /^#endregion/ { dentro = 0; print; next }
  dentro && NF > 0 {
    riga = $0; sub(/^\/\/ /, "", riga)
    print (attivo ? riga : "// " riga); next
  }
  { print }
' "$apphost" > "$tmp"
mv "$tmp" "$apphost"

echo "🛷 AppHost allo step-$step"
