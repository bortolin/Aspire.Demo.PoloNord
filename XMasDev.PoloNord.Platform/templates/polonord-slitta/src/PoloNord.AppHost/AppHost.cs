var builder = DistributedApplication.CreateBuilder(args);

// 🛷 La slitta del Polo Nord, ancora senza carrello né renne.
// Per attaccarli:  aspire add polonord-hosting-renne   (pacchetto PoloNord.Hosting.Renne del platform team)
// e poi:
//   var carrello = builder.AddCarrello("regali");
//   var rudolph  = builder.AddRenna("rudolph").WithNasoRosso();
//   builder.AddSlitta("slitta", "../PoloNord.Slitta").WithCarrello(carrello).WithRenna(rudolph);
builder.AddDotnetProject("slitta", "../PoloNord.Slitta")
       .WithExternalHttpEndpoints()
       .WithHttpHealthCheck("/health");

builder.Build().Run();
