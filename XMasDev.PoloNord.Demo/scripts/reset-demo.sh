#!/usr/bin/env bash
# Riporta il Polo Nord pronto per la sessione:
#   ferma i processi, controlla Docker e scarica l'immagine del carrello, rigenera il pacchetto nel feed, svuota la cache NuGet e la cartella dell'elfo,
#   controlla che il template sia allineato alla demo e la Configuration Source, e porta l'AppHost allo step di partenza (sul branch corrente).
#   Attenzione: le modifiche non committate ad AppHost.cs vengono scartate.
#
# Uso:  scripts/reset-demo.sh [step]         (default: 0)
#       ELFO_DIR=~/Desktop/elfo scripts/reset-demo.sh   (default: cartella elfo/ alla radice del repo, ignorata da Git)
set -euo pipefail

main() {
  local step="${1:-0}"
  local demo platform repo elfo
  demo="$(cd "$(dirname "$0")/.." && pwd)"
  platform="$(cd "$demo/../XMasDev.PoloNord.Platform" && pwd)"
  repo="$(git -C "$demo" rev-parse --show-toplevel)"
  elfo="${ELFO_DIR:-$repo/elfo}"

  # L'AppHost modificato durante la prova precedente si ripristina da solo.
  git -C "$repo" checkout -q -- "$demo/src/PoloNord.AppHost/AppHost.cs"
  if [ -n "$(git -C "$repo" status --porcelain)" ]; then
    echo "❌ Ci sono modifiche non committate: salvale o scartale prima del reset."
    git -C "$repo" status --short
    exit 1
  fi

  echo "🛑 Fermo le slitte in corsa..."
  pkill -f "aspire run" || true
  pkill -f PoloNord.AppHost || true
  pkill -f PoloNord.Slitta || true

  echo "🐳 Controllo Docker e scarico l'immagine del carrello..."
  docker info >/dev/null 2>&1 || { echo "❌ Docker non risponde: avvialo prima della sessione (il carrello è un Redis)."; exit 1; }
  docker pull -q redis:8.0 >/dev/null

  echo "📦 Rigenero il pacchetto delle renne..."
  "$demo/scripts/pack.sh" >/dev/null
  rm -rf "$HOME/.nuget/packages/polonord.hosting.renne"

  echo "🎁 Controllo che il template sia allineato alla demo..."
  local progetto
  for progetto in PoloNord.Slitta PoloNord.ServiceDefaults; do
    if ! diff -rq -x bin -x obj -x .DS_Store \
        "$demo/src/$progetto" "$platform/templates/polonord-slitta/src/$progetto" >/dev/null; then
      echo "⚠️  Il template non è allineato a $progetto: lancia scripts/sync-template.sh, fai commit e rilancia."
      diff -rq -x bin -x obj -x .DS_Store \
        "$demo/src/$progetto" "$platform/templates/polonord-slitta/src/$progetto" || true
      exit 1
    fi
  done

  echo "🎄 Controllo la Configuration Source..."
  "$platform/setup.sh" >/dev/null
  if [ -n "$(git -C "$repo" status --porcelain -- "$platform/aspire.config.json")" ]; then
    echo "⚠️  aspire.config.json è cambiato (percorsi di un'altra macchina?): fai commit e rilancia."
    git -C "$repo" diff --stat -- "$platform/aspire.config.json"
    exit 1
  fi

  if command -v claude >/dev/null; then
    echo "🤖 Tolgo il marketplace polonord da Claude Code (l'elfo lo riscarica dal vivo)"
    claude plugin marketplace remove polonord >/dev/null 2>&1 || true
  fi

  if [ -d "$elfo" ]; then
    echo "🧹 Svuoto la cartella dell'elfo $elfo"
    find "$elfo" -mindepth 1 -maxdepth 1 -exec rm -rf {} +
  else
    mkdir -p "$elfo"
  fi

  "$demo/scripts/apphost-step.sh" "$step"
  dotnet build "$demo/XMasDev.PoloNord.Demo.slnx" -v q -nologo >/dev/null && echo "✅ Build dello step-$step ok"

  cat <<MSG

🦌 Pronti! Per lo step-7, nel terminale dell'elfo:
  cd $elfo && source "$platform/elfo-env.sh"
Durante la sessione si scommentano i blocchi #region step-N di AppHost.cs.
Alla fine:  git checkout -- src/PoloNord.AppHost/AppHost.cs
MSG
}

main "$@"
