# Come addestrare le tue renne con .NET Aspire — scaletta

> Durata ipotizzata: **45 minuti** (36 di demo + 5 di apertura + 4 di chiusura e domande).
> Si lavora sempre sul progetto definitivo. Cambia solo `src/PoloNord.AppHost/AppHost.cs`: negli
> step 1–3 si scommenta dal vivo il blocco `#region step-N`; negli step 4–6 l'AppHost resta com'è e
> si racconta il codice dell'integrazione, che è già dentro `AddSlitta`/`AddRenna`.
> `scripts/reset-demo.sh` porta l'AppHost allo step-0; `scripts/apphost-step.sh N` salta a uno step.

## Il filo del racconto

> "Oggi costruiamo la slitta di Babbo Natale."

1. Ci serve **la slitta**: è il nostro progetto.
2. Ci serve **il carrello dei regali**: in azienda esiste già, ma per sviluppare ne vogliamo uno
   locale, con i dati di prova a un clic.
3. Senza **renne** la slitta non vola. Le renne però sono speciali: nessuna integrazione le conosce.
4. Collaudo prima della notte di Natale: bufera, manuale di volo, console di bordo.
5. Arriva un **elfo appena assunto**: come costruisce la sua slitta? Trova carrello e renne già
   pronti, parte dal template aziendale e il suo agente sa già usarli.

```csharp
var carrello = builder.AddCarrello("regali");
var rudolph  = builder.AddRenna("rudolph").WithNasoRosso().WithVelocita(4);

builder.AddSlitta("slitta", "../PoloNord.Slitta")
       .WithCarrello(carrello)
       .WithRenna(rudolph);
```

La domanda che il pubblico si porta a casa: **mi basta un'extension o mi serve una custom resource?**

| Basta un'extension | Serve una custom resource |
|---|---|
| Esiste già un tipo che modella la cosa (progetto, container, Redis, Postgres…) | Non esiste: servizio esterno, legacy, logico (la renna) |
| Vuoi imporre convenzioni e configurazioni aziendali | Vuoi un **tipo tuo**, con identità in dashboard e API tipizzate |
| Comandi, URL, health check, variabili d'ambiente | Uno stato e un ciclo di vita tuoi (snapshot, proprietà, eventi) |

Slitta e carrello stanno a sinistra, la renna a destra. Comandi e URL funzionano su tutte e tre.

## Scaletta

| ⏱ | Step | Racconto | Argomento | Cosa si vede | Nel mondo reale |
|---|---|---|---|---|---|
| 0–5 | — | Apertura | — | Slide: le renne in confezione (Redis, PostgreSQL…) e quelle "speciali" | Servizi proprietari, piattaforme aziendali, componenti condivisi |
| 5–7 | step-0 · *AppHost* | "Oggi costruiamo la slitta" | Il punto di partenza | AppHost con il progetto Blazor della slitta, Demo e Platform nello stesso repo | Il repo del team prodotto e quello del platform team |
| 7–11 | step-1 · *scommenta* | "Ci serve la slitta, è il nostro progetto" | **Extension su un progetto** | `AddSlitta` = `AddDotnetProject` + convenzioni (icona, health check, endpoint esterni). La slitta c'è, ma è ferma a terra: niente renne | API fluenti che incapsulano le convenzioni aziendali |
| 11–17 | step-2 · *scommenta* | "Il carrello esiste già in azienda: per sviluppare me ne serve uno locale con dati di prova" | **Extension su una risorsa esistente + Custom Commands** | `AddCarrello` = `AddRedis` + convenzioni; `WithCarrello`: la slitta aspetta il carrello (Waiting) e riceve `ConnectionStrings__regali`; i comandi **Carica i regali** / **Svuota il carrello** riempiono il carrello disegnato sulla slitta | Il Redis/Postgres aziendale con le sue regole; seed e reset dei dati di prova a un clic. Nell'80% dei casi ci si ferma qui |
| 17–24 | step-3 · *scommenta* | "Senza renne non si vola. Le renne sono speciali" | **Custom Resource** | `AddRenna`: tipo "Renna", stati (dorme → si scalda → pronta), proprietà, log; `WithRenna` tipizzato e validato; Carote / Turbo / Riposo; **Decolla** si accende solo con le renne | Un servizio esterno a consumo (API di un corriere, gateway di pagamento in sandbox): non lo avvii, ma vuoi vederlo, sapere quanta quota resta e avere il runbook a un clic |
| 24–28 | step-4 · *codice* | Collaudo: arriva una bufera | **Interaction Service** | "Bufera di neve": scelta della renna guida caricata dal vivo, validazione ("dorme!"), conferma senza naso rosso, notifica quando una renna si addormenta | Comandi con parametri, conferme prima di azioni distruttive, avvisi proattivi |
| 28–31 | step-5 · *codice* | Manuale di volo e libretti | **Custom Resource URL** | "🛷 Guarda la slitta", "📜 Manuale di volo", "📋 Libretto della renna" (risorsa logica), "🎁 Inventario dei regali" sul carrello | Link a Swagger, admin UI, runbook: la dashboard come punto di partenza |
| 31–35 | step-6 · *codice* | La console di bordo | **Terminali e REPL** | Comando "Console della slitta" → `slitta>` nel dock dei terminali; `cometa riposo` e la dashboard si aggiorna | Come `WithRepl()` di SQL Server e Redis: CLI di amministrazione a portata di dashboard |
| 35–41 | step-7 · *elfo* | "Arriva un elfo appena assunto" | **Configuration Sources** | Il platform team pubblica pacchetto + template; l'elfo fa `aspire new` → `aspire add` → slitta con carrello e renne, poi il suo agente carica i regali e guida le renne | Onboarding: template, integrazioni e skill per gli agenti distribuiti a tutti senza copia/incolla |
| 41–45 | — | Chiusura | — | Recap: extension o custom resource? + le tecniche di addestramento + domande | — |

## Messaggio finale

> Spesso basta insegnare le regole del Polo Nord a una renna che esiste già.
> Quando la renna non esiste, la addestri **una volta** e la usa tutto il Polo Nord.

## Se il tempo stringe

- Nello `step-2` i comandi del carrello: mostrarli in dashboard senza aprirne il codice.
- Se un blocco scommentato non compila sul palco: `scripts/apphost-step.sh N` e si riparte da lì.
- Nello `step-5` mostrare solo il libretto della renna e l'inventario del carrello.
- Nello `step-7` saltare `aspire new` live e partire dal progetto dell'elfo già creato.
- Nello `step-7` mostrare solo `.claude/settings.json` invece di far lavorare l'agente dal vivo.
