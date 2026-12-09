---
name: renne-polonord
description: Aggiunge slitta, carrello dei regali e renne del Polo Nord a un AppHost Aspire (AddSlitta, AddCarrello, WithCarrello, AddRenna, WithRenna) e li guida con la CLI Aspire (regali, carote, turbo, riposo, atterra, decolla, stato, log). Usala quando l'utente parla di renne, slitta, carrello, regali, Rudolph, energia delle renne o del pacchetto PoloNord.Hosting.Renne.
---

# Renne del Polo Nord

Il platform team del Polo Nord distribuisce l'integrazione Aspire `PoloNord.Hosting.Renne`:
la **slitta** è un progetto Blazor che disegna la scena, il **carrello dei regali** è un Redis
con le convenzioni aziendali agganciato dietro la slitta, e le **renne** sono risorse logiche
(nessun processo) che la tirano. Questa skill spiega come aggiungerli a un AppHost e come guidarli.

## 1. Preparare l'AppHost

Se l'AppHost non referenzia ancora il pacchetto, aggiungilo dal feed aziendale:

```bash
aspire add polonord-hosting-renne --non-interactive
```

Le API stanno nel namespace `Aspire.Hosting`: non serve nessun `using` in più.

## 2. Aggiungere carrello e renne

Nel file `AppHost.cs`, **prima** di `builder.Build().Run()`:

```csharp
var carrello = builder.AddCarrello("regali");   // un Redis locale: serve Docker (o Podman) avviato

var rudolph = builder.AddRenna("rudolph")
                     .WithNasoRosso()      // facoltativo: naso rosso acceso
                     .WithVelocita(4);     // 1-5, default 3

var cometa = builder.AddRenna("cometa").WithVelocita(2);

builder.AddSlitta("slitta", "../PoloNord.Slitta")
       .WithCarrello(carrello)
       .WithRenna(rudolph)
       .WithRenna(cometa);
```

Se l'AppHost del template ha `builder.AddDotnetProject("slitta", ...)`, sostituiscilo con
`builder.AddSlitta("slitta", ...)`: carrello e renne si attaccano solo a una slitta.

Regole (l'integrazione lancia un'eccezione all'avvio se non le rispetti):

- `WithVelocita` accetta solo valori **da 1 a 5**.
- `WithRenna` e `WithCarrello` vanno chiamati su una risorsa creata con `AddSlitta`, non su altri progetti.
- `WithCarrello` accetta solo un carrello creato con `AddCarrello` (non un `AddRedis` qualsiasi),
  e una slitta ha **un solo** carrello.
- Una renna tira **una sola** slitta e non si attacca due volte alla stessa.
- I nomi delle risorse sono minuscoli, senza spazi (`donnola`, `ballerina`, …).
- Se esiste già una slitta, aggiungi la nuova renna alla catena di `WithRenna` esistente
  invece di creare una seconda slitta.

Le renne si aggiornano solo riavviando l'AppHost: dopo la modifica, se l'AppHost è avviato con
`aspire start`, fermalo con `aspire stop` e riavvialo.

## 3. Avviare e controllare

```bash
aspire start                 # in background
aspire wait slitta           # aspetta che la slitta sia healthy
aspire describe              # tabella: stato delle renne e URL della slitta
aspire describe rudolph --format Json   # energia, velocità, naso e comandi disponibili
```

Stati di una renna: `Dorme nella stalla` → `Si sveglia` → `Si scalda gli zoccoli` →
`Pronta al volo`, poi (dalla slitta) `In volo`, `Turbo!`, `Stanca` (energia < 30%), `Dorme`
(energia 0%), `A riposo`, `A terra`.

## 4. Guidare le renne

Comandi con `aspire resource <risorsa> <comando>`:

| Risorsa | Comando | Effetto |
|---|---|---|
| renna | `renna-carote` | Energia al 100%, sveglia la renna |
| renna | `renna-turbo` | Velocità doppia per 10 secondi (consuma molta energia) |
| renna | `renna-riposo` | Smette di tirare e recupera energia |
| slitta | `slitta-atterra` | Atterra: tutte le renne riposano (solo se in volo) |
| slitta | `slitta-decolla` | Riparte (solo se a terra e con almeno una renna) |
| carrello | `carrello-carica` | Dati di prova: aggiunge 5 regali (massimo 24) |
| carrello | `carrello-svuota` | Toglie tutti i regali (chiede conferma in dashboard) |

Esempi:

```bash
aspire resource rudolph renna-carote
aspire resource slitta slitta-atterra
aspire resource regali carrello-carica
```

I comandi delle renne sono attivi solo quando la slitta è in esecuzione e risponde.

Buone abitudini da cocchiere:

- Prima di un comando leggi lo stato con `aspire describe <renna> --format Json`.
- Una renna `Stanca` o che `Dorme` va nutrita (`renna-carote`), non spinta in turbo.
- Per capire cosa è successo: `aspire logs <renna>` (aggiungi `-f` per seguirli dal vivo).

La **bufera di neve** (`slitta-bufera`) chiede a una persona di scegliere la renna guida nella
dashboard: non lanciarla da agente, suggerisci all'utente di usare il bottone in dashboard.
