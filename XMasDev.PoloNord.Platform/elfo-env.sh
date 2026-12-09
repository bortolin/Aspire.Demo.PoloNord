# Prepara il terminale dell'elfo: esporta le variabili che fanno trovare ad `aspire new`
# la Configuration Source del Polo Nord (template e integrazioni del platform team).
#
# Va CARICATO, non eseguito (uno script lanciato non può cambiare l'ambiente della shell):
#   source XMasDev.PoloNord.Platform/elfo-env.sh
# Funziona con zsh e bash. Le variabili valgono solo per il terminale in cui lo carichi.

if [ -n "${ZSH_VERSION:-}" ]; then
  _polonord_src="${(%):-%x}"
  case "$ZSH_EVAL_CONTEXT" in *:file*) _polonord_sourced=1 ;; *) _polonord_sourced=0 ;; esac
else
  _polonord_src="${BASH_SOURCE[0]}"
  if [ "${BASH_SOURCE[0]}" != "$0" ]; then _polonord_sourced=1; else _polonord_sourced=0; fi
fi

if [ "$_polonord_sourced" = 0 ]; then
  echo "❌ elfo-env.sh va caricato, non eseguito:  source $_polonord_src" >&2
  unset _polonord_src _polonord_sourced
  exit 1
fi

_polonord_platform="$(cd "$(dirname "$_polonord_src")" && pwd)"
_polonord_repo="$(git -C "$_polonord_platform" rev-parse --show-toplevel)"

export ASPIRE_INIT_SOURCE_URL="$_polonord_repo"
export ASPIRE_INIT_SOURCE_PATH="${_polonord_platform#"$_polonord_repo"/}/aspire.config.json"

echo "🎄 Configuration Source del Polo Nord pronta per questo terminale:"
echo "   ASPIRE_INIT_SOURCE_URL=$ASPIRE_INIT_SOURCE_URL"
echo "   ASPIRE_INIT_SOURCE_PATH=$ASPIRE_INIT_SOURCE_PATH"
if ! git -C "$_polonord_repo" cat-file -e "HEAD:$ASPIRE_INIT_SOURCE_PATH" 2>/dev/null; then
  echo "⚠️  $ASPIRE_INIT_SOURCE_PATH non è nel commit corrente: la CLI la legge da Git, lancia setup.sh e fai commit." >&2
fi
echo "   Ora: aspire new  → rispondi Y e scegli \"Slitta del Polo Nord\" (in fondo alla lista)"

unset _polonord_src _polonord_sourced _polonord_platform _polonord_repo
