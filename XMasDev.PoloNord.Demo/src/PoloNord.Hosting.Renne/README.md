# PoloNord.Hosting.Renne

Slitta, carrello dei regali e renne addestrati dal platform team del Polo Nord, pronti per .NET Aspire.

```csharp
var carrello = builder.AddCarrello("regali");
var rudolph  = builder.AddRenna("rudolph").WithNasoRosso().WithVelocita(4);
var cometa   = builder.AddRenna("cometa").WithVelocita(2);

builder.AddSlitta("slitta", "../PoloNord.Slitta")
       .WithCarrello(carrello)
       .WithRenna(rudolph)
       .WithRenna(cometa);
```

- **`AddSlitta`**: il progetto Blazor della slitta con le convenzioni aziendali.
- **`AddCarrello`**: in sviluppo crea un Redis con le convenzioni aziendali (immagine approvata,
  comandi per i dati di prova); in publish usa la connection string del carrello aziendale. Serve Docker per sviluppare.
- **`AddRenna`**: una risorsa logica, con stato, energia e comandi.

Nella dashboard trovi: stato e energia delle renne, i comandi (carica/svuota il carrello, carote,
turbo, riposo, atterra/decolla, bufera di neve), l'inventario dei regali, il libretto di ogni renna
e la console `slitta>`.
