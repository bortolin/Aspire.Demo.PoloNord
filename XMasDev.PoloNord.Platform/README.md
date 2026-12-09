# Polo Nord S.p.A. – Platform Team

Questa cartella simula il repository del platform team: è la **Configuration Source** che distribuisce
template e integrazioni Aspire a tutti gli elfi.

| Percorso | Contenuto |
|---|---|
| `aspire.config.json` | La configuration source (`templateSources`, `integrationSources`, `skillSources`), generata da `setup.sh` |
| `templates/polonord-slitta/` | Template aziendale: AppHost + slitta Blazor + ServiceDefaults |
| `elfo-env.sh` | Da caricare con `source`: esporta le variabili che puntano la CLI alla configuration source |
| `feed/` | Feed NuGet locale con i pacchetti `PoloNord.Hosting.*` (i `.nupkg` non sono versionati) |
| `agent-skills/renne/` | Plugin per agenti con la skill `renne-polonord`: aggiungere renne e guidarle con la CLI |
| `../.claude-plugin/marketplace.json` | Il marketplace `polonord` (sta alla radice del repo: gli agenti clonano il repo Git) |

## Preparazione (platform team)

```bash
../XMasDev.PoloNord.Demo/scripts/pack.sh           # PoloNord.Hosting.Renne -> feed/
../XMasDev.PoloNord.Demo/scripts/sync-template.sh  # slitta e ServiceDefaults -> template
./setup.sh                                         # aspire.config.json con i percorsi di questa macchina
```

La configuration source viene letta **da Git**: dopo `setup.sh` fai commit di `aspire.config.json`,
altrimenti la CLI legge la versione precedente.

## Il giro dell'elfo nuovo

```bash
source <percorso del repo>/XMasDev.PoloNord.Platform/elfo-env.sh   # esporta ASPIRE_INIT_SOURCE_URL/PATH

aspire new                 # interattivo: compare "Slitta del Polo Nord" dalla template source
                           # e, alla fine, propone le skill per gli agenti (Claude Code, Copilot, OpenCode)
cd Consegne
aspire add polonord-hosting-renne   # dal feed aziendale (oppure solo `aspire add` e scegli dalla lista)
claude                     # accetta il marketplace "polonord": l'agente ora sa addestrare e guidare le renne
```

`elfo-env.sh` va **caricato** con `source`, non eseguito: uno script lanciato non può cambiare
l'ambiente della shell. Le variabili valgono solo per quel terminale. Se `aspire new` non mostra il
messaggio *"A configuration source was detected"*, le variabili non ci sono (`env | grep ASPIRE_INIT`);
alla domanda *"Create app using configuration from this source?"* va risposto **Y**.
`aspire new --help` elenca sempre e solo i template standard.

Da agente l'elfo può chiedere, per esempio, *"attacca alla slitta il carrello dei regali e la renna
donnola con velocità 5"*, *"carica qualche regalo per provare"* oppure *"rudolph è stanca? se sì dalle
le carote"*: la skill gli insegna `AddCarrello`/`WithCarrello`, `AddRenna`/`WithRenna` e i comandi
`aspire resource regali carrello-carica`, `aspire resource <renna> renna-carote|renna-turbo|renna-riposo`,
`aspire describe`, `aspire logs`. Il carrello è un Redis: sulla macchina dell'elfo serve Docker avviato.

In modalità non interattiva il template va indicato esplicitamente:

```bash
aspire new --template-path "$PWD/templates/polonord-slitta" -n Consegne \
  --use-config-source true --agents claude --non-interactive
aspire add polonord-hosting-renne --non-interactive
```

`aspire new` salva nel `aspire.config.json` del progetto `integrationSources`, `skillSources` e il
riferimento `configSource` (repository, path, commit applicato): da lì in poi `aspire add` e
`aspire integration search` vedono le integrazioni del Polo Nord, e `aspire agent init` riconfigura
le skill quando serve.

## Le skill per gli agenti (`skillSources`)

```json
"skillSources": {
  "polonord": { "repository": "<repo Git del platform team>", "plugins": [ "renne" ] }
}
```

`repository` è un repo Git (`owner/repo` di GitHub, URL HTTPS/SSH o, per la demo, un percorso
locale) con un marketplace di plugin alla radice (`.claude-plugin/marketplace.json`). `aspire new` /
`aspire agent init` lo scrivono nella configurazione dell'agente; per Claude Code in
`.claude/settings.json` del progetto (`extraKnownMarketplaces` + `enabledPlugins`), accanto alla skill
`aspire` ufficiale. Il marketplace viene **clonato da Git**: le modifiche alla skill vanno committate.

> `aspire agent init` installa anche gli hook di telemetria Aspire nella configurazione utente
> dell'agente: si disattivano con `ASPIRE_CLI_TELEMETRY_OPTOUT=true`.

> Ripacchettizzando la stessa versione, NuGet usa la copia in cache: alza `Version` nel csproj
> oppure svuota `~/.nuget/packages/polonord.hosting.renne`.
