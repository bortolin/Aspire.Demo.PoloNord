var builder = DistributedApplication.CreateBuilder(args);

// Durante la sessione si scommenta un blocco alla volta (scripts/apphost-step.sh N prepara lo stato
// dello step N). Il file committato è la versione completa: è quella che usano i test.

#region step-0 · Il punto di partenza: la slitta c'è, ma è un progetto qualsiasi
// builder.AddDotnetProject("slitta", "../PoloNord.Slitta/PoloNord.Slitta.csproj")
//        .WithExternalHttpEndpoints()
//        .WithHttpHealthCheck("/health");
#endregion

#region step-1 · La slitta è il nostro progetto, con le convenzioni del Polo Nord
var slitta = builder.AddSlitta("slitta", "../PoloNord.Slitta");
#endregion

#region step-2 · Il carrello dei regali: in azienda esiste già, qui è un Redis locale con i dati di prova
var carrello = builder.AddCarrello("regali");
slitta.WithCarrello(carrello);
#endregion

#region step-3 · Le renne, addestrate da noi: senza di loro la slitta non vola
var rudolph = builder.AddRenna("rudolph")
                     .WithNasoRosso()
                     .WithVelocita(4);

var cometa = builder.AddRenna("cometa")
                    .WithVelocita(2);

slitta.WithRenna(rudolph)
      .WithRenna(cometa);
#endregion

builder.Build().Run();
