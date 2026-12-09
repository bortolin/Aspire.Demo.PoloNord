# 🦌 Come addestrare le tue renne con .NET Aspire

Il codice della sessione sull'**estendibilità di .NET Aspire**: extension, Custom Resource, Custom
Commands, Interaction Service, Custom Resource URL, terminali/REPL e Configuration Sources (anche
con le skill per gli agenti).

> Le renne che trovi nella confezione sono già addestrate: Redis, PostgreSQL, RabbitMQ…
> Ma nel mondo reale servono spesso renne speciali.

Il *platform team* di Polo Nord S.p.A. addestra **una volta** le integrazioni Aspire e i team
prodotto (gli elfi) le usano con due righe:

```csharp
var carrello = builder.AddCarrello("regali");
var rudolph  = builder.AddRenna("rudolph").WithNasoRosso().WithVelocita(4);
var cometa   = builder.AddRenna("cometa").WithVelocita(2);

builder.AddSlitta("slitta", "../PoloNord.Slitta")
       .WithCarrello(carrello)
       .WithRenna(rudolph)
       .WithRenna(cometa);
```

- **`AddSlitta`** è un'*extension* su `AddDotnetProject`: un progetto Blazor Server che disegna la
  slitta e reagisce dal vivo a comandi, bufere e console.
- **`AddCarrello`** è un'*extension* su `AddRedis`: convenzioni aziendali e comandi per i dati di
  prova. Nessuna risorsa nuova: spesso basta questo.
- **`AddRenna`** è una Custom Resource *logica* (nessun processo): stato, proprietà, log, comandi,
  URL. Serve quando non esiste un tipo su cui appoggiarsi (nel mondo reale: un servizio esterno a
  consumo).

La domanda della sessione: **mi basta un'extension o mi serve una custom resource?**

## Prerequisiti

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Aspire CLI](https://aspire.dev) 17
- Docker avviato (il carrello è un Redis)

Provata con Aspire 17.0.1 e .NET 10.0.404 su macOS. Gli script sono in bash: su Windows usa WSL o Git Bash.

## Provarla

```bash
cd XMasDev.PoloNord.Demo
aspire run
```

Si apre la dashboard di Aspire; da lì apri la slitta con l'URL **🛷 Guarda la slitta**.
Poi prova:

- sul carrello **Carica i regali** e **Svuota il carrello**
- sulle renne **Carote**, **Turbo** e **Riposo**; sulla slitta **Atterra** e **Decolla**
- sulla slitta **Bufera di neve**: scegli la renna guida (meglio se non dorme)
- sulla slitta **Console della slitta**, poi `aiuto` nel terminale che si apre
- gli stessi comandi da CLI: `aspire resource rudolph renna-turbo`

```bash
dotnet test        # 12 test end-to-end sull'AppHost reale (serve Docker)
```

## Dove guardare

Tutto il codice delle integrazioni sta in `XMasDev.PoloNord.Demo/src/PoloNord.Hosting.Renne/`.

| Tecnica | Nella demo | File |
|---|---|---|
| Extension su un progetto | `AddSlitta` | `Slitta/SlittaBuilderExtensions.cs` |
| Extension su una risorsa esistente | `AddCarrello`, `WithCarrello` | `Carrello/CarrelloBuilderExtensions.cs` |
| Custom Commands | Carica/Svuota il carrello, Carote, Turbo, Riposo, Atterra ↔ Decolla | `Carrello/CarrelloCommands.cs`, `Slitta/SlittaCommands.cs` |
| Custom Resource | `AddRenna`, `WithRenna`, stati aggiornati da `SlittaMonitor` | `Renne/`, `Slitta/SlittaMonitor.cs` |
| Interaction Service | Bufera di neve: scelta della guida, validazione, conferma, notifiche | `Interazioni/BuferaInteraction.cs` |
| Custom Resource URL | Guarda la slitta, Manuale di volo, Libretto della renna, Inventario dei regali | `Slitta/SlittaUrls.cs` |
| Terminali e REPL | Console `slitta>` nel dock dei terminali | `Repl/SlittaRepl.cs` |
| Configuration Sources | Template, feed e skill del platform team | `XMasDev.PoloNord.Platform/` |

La metà "client" del carrello (`AddCarrelloClient`, sopra `AddRedisClient`) sta nella slitta:
`src/PoloNord.Slitta/Carrello/`.

## Rifare la demo passo passo

Durante la sessione cambia un solo file, `src/PoloNord.AppHost/AppHost.cs`, diviso in blocchi
`#region step-N`. La versione nel repo è quella completa.

```bash
cd XMasDev.PoloNord.Demo
scripts/apphost-step.sh 0     # solo AddDotnetProject
scripts/apphost-step.sh 1     # + AddSlitta
scripts/apphost-step.sh 2     # + AddCarrello / WithCarrello
scripts/apphost-step.sh 3     # + AddRenna / WithRenna (versione completa)
git checkout -- src/PoloNord.AppHost/AppHost.cs   # torna alla versione del repo
```

Dopo ogni step ferma e rilancia `aspire run`. Gli step 4–6 (bufera, URL, console) sono già dentro
`AddSlitta`/`AddRenna`. Il percorso della sessione, con i tempi, è nella [scaletta](XMasDev.PoloNord.Demo/docs/scaletta.md).

## Lo step-7: arriva un elfo nuovo

Il platform team distribuisce pacchetto, template e skill per gli agenti attraverso una
Configuration Source. Per provarla sulla tua macchina:

```bash
XMasDev.PoloNord.Demo/scripts/pack.sh     # pacchetto PoloNord.Hosting.Renne nel feed locale
XMasDev.PoloNord.Platform/setup.sh        # Configuration Source con i percorsi della tua macchina
git add XMasDev.PoloNord.Platform/aspire.config.json
git commit -m "Configuration Source per questa macchina"   # la CLI la legge da Git
```

Poi, in una cartella vuota fuori dal repo:

```bash
source <percorso del repo>/XMasDev.PoloNord.Platform/elfo-env.sh   # va caricato, non eseguito
aspire new                          # rispondi Y e scegli "Slitta del Polo Nord" (in fondo alla lista)
cd Consegne
aspire add polonord-hosting-renne
```

Nell'`AppHost.cs` del nuovo progetto aggiungi carrello e renne come nell'esempio in cima, poi
`aspire run`. Con Claude Code (`claude` dentro `Consegne`) l'agente trova la skill del platform team
e sa usare carrello e renne: prova *"carica qualche regalo nel carrello"* o *"come sta rudolph? se
è stanca dalle le carote"*.

Dettagli, varianti non interattive e problemi noti nel [README della Platform](XMasDev.PoloNord.Platform/README.md).

## Struttura

```
XMasDev.PoloNord.Demo/              ← il repo "di prodotto" con l'integrazione in sviluppo
  src/PoloNord.AppHost/             ← AppHost della demo
  src/PoloNord.Hosting.Renne/       ← l'integrazione: AddSlitta / AddCarrello / AddRenna e il resto
  src/PoloNord.Slitta/              ← Blazor Server: scena SVG, carrello (client Redis), API, REPL
  src/PoloNord.ServiceDefaults/
  tests/PoloNord.Hosting.Renne.Tests/
  scripts/                          ← apphost-step.sh, pack.sh, sync-template.sh, reset-demo.sh
  docs/scaletta.md
XMasDev.PoloNord.Platform/          ← il repo del platform team (Configuration Source)
  templates/polonord-slitta/        ← template aziendale per `aspire new`
  agent-skills/renne/               ← plugin per agenti con la skill `renne-polonord`
  feed/                             ← feed NuGet locale (i .nupkg li crea pack.sh)
  setup.sh, elfo-env.sh
.claude-plugin/marketplace.json     ← il marketplace `polonord` delle skill
```

Demo e Platform stanno nello stesso repo per comodità: nel mondo reale sarebbero due repository.

## Cose non ovvie (Aspire 17)

Trappole incontrate costruendo la demo, utili se scrivi le tue integrazioni.

**API e deprecazioni**
- `AddProject<T>` è obsoleto: si usa `AddDotnetProject(name, path)` (pacchetto `Aspire.Hosting.Dotnet`).
- `ExecuteCommandContext.ServiceProvider` → `Services`; `ExecuteCommandResult.ErrorMessage` → `Message`.
- Interaction Service e terminali sono sperimentali: `#pragma warning disable ASPIREINTERACTION001` /
  `ASPIRETERMINAL001`.

**Custom Resource e dashboard**
- La dashboard toglie l'emoji iniziale dal testo dello stato; il pallino è verde solo con gli stili
  noti (`KnownResourceStateStyles`).
- `WithParentRelationship` di una risorsa logica (la renna) compare tra le *Relationships* della
  slitta, non come albero nella lista; un container (il carrello) invece compare **sotto** la slitta.
- Le annotazioni URL (`WithUrl`, `WithUrls`) sono **ignorate sulle risorse logiche**: per il libretto
  della renna si pubblica `UrlSnapshot` direttamente nello snapshot.

**Carrello (extension su Redis)**
- Una risorsa "in confezione" accetta comandi, URL e annotazioni come una custom: la validazione di
  `WithCarrello` usa un'annotazione marcatore, perché il tipo non distingue un carrello.
- `PublishAsConnectionString()` è obsoleto: in publish si usa `AddConnectionString`, e il tipo comune
  tra le due strade è `IResourceWithConnectionString`. L'inventario (URL) si mette solo sul Redis locale.
- `WithUrl` su un container può puntare all'endpoint di **un'altra** risorsa (l'inventario della slitta).
- Il Redis di Aspire 17 espone anche un endpoint TLS (`rediss`): la connection string lo gestisce da sola.
- Niente `WithDataVolume` nelle convenzioni: i test girano in parallelo e ogni AppHost avvierebbe un
  Redis sullo **stesso** volume (nome fisso), con avvii falliti a caso e dati della demo svuotati dai test.

**Comandi**
- `WithHttpCommand` richiede `IResourceWithEndpoints`: per le renne si usa `WithCommand` con un `HttpClient`.
- `UpdateState` viene rivalutato **solo quando cambia lo snapshot**: per scambiare Atterra/Decolla
  la slitta ripubblica il proprio snapshot (`PublishUpdateAsync(slitta, s => s)`).
- `PromptNotificationAsync` attende la chiusura della notifica: si lancia senza `await`.
- `IInteractionService.IsAvailable` è `false` senza dashboard (es. nei test).

**Terminali**
- `TerminalService.CreateTerminal(...)` + `Show()`; `ListAll` non è pubblico, quindi il comando
  restituisce l'id del terminale nei dati del risultato (usato dai test con `TryGetTerminal`).

**Blazor**
- Con la cultura italiana i decimali in SVG/CSS diventano virgole: ogni numero passa da `Svg.N()`
  (`InvariantCulture`).

**Test**
- `DistributedApplicationTestingBuilder.CreateAsync<Projects.PoloNord_AppHost>` sull'AppHost reale;
  il testing builder non accetta le estensioni di `IDistributedApplicationBuilder`, quindi i test
  di sola validazione usano `DistributedApplication.CreateBuilder()` senza avviare.
- I percorsi relativi nei test si risolvono dalla cartella `bin`: si usa `[CallerFilePath]`.

**Configuration Sources**
- La Configuration Source viene letta **da Git** (al commit): dopo `setup.sh` serve un commit.
- I template delle `templateSources` compaiono solo nella selezione **interattiva** di `aspire new`;
  in modalità non interattiva serve `--template-path`.
- `aspire new --use-config-source true` copia `integrationSources` e `configSource` nel
  `aspire.config.json` del progetto: è da lì che `aspire add` trova il feed aziendale.
- Il nome per `aspire add` è derivato dal pacchetto: `polonord-hosting-renne`.
- Ripacchettizzare la stessa versione non basta: NuGet usa la cache (`reset-demo.sh` la svuota).
- `skillSources` vuole un repo Git con il marketplace **alla radice** (nessuna proprietà `path`):
  `aspire agent init` lo scrive in `.claude/settings.json` come sorgente `git` e Claude Code lo clona.
- I comandi dei Custom Commands funzionano anche da CLI (`aspire resource rudolph renna-carote`):
  è quello che usa l'agente. La bufera no: senza dashboard l'Interaction Service non ha a chi chiedere.
- `aspire agent init` installa hook di telemetria nella configurazione utente dell'agente
  (`ASPIRE_CLI_TELEMETRY_OPTOUT=true` per evitarli).
