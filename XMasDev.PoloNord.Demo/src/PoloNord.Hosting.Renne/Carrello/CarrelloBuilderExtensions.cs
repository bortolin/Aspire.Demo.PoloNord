using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

namespace Aspire.Hosting;

/// <summary>
/// Il carrello dei regali: Redis locale durante lo sviluppo, connection string aziendale in publish.
/// L'extension applica le convenzioni aziendali in entrambi i casi.
/// </summary>
public static class CarrelloBuilderExtensions
{
    /// <summary>
    /// Aggiunge il carrello dei regali: per sviluppare è un Redis locale con i dati di prova,
    /// in publish è la connection string del carrello aziendale.
    /// </summary>
    /// <param name="builder">L'AppHost.</param>
    /// <param name="name">Il nome del carrello: è anche il nome della connection string.</param>
    public static IResourceBuilder<IResourceWithConnectionString> AddCarrello(
        this IDistributedApplicationBuilder builder,
        [ResourceName] string name)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (builder.ExecutionContext.IsPublishMode)
        {
            return builder.AddConnectionString(name)
                .WithAnnotation(new CarrelloAnnotation());
        }

        var carrello = builder.AddRedis(name)
            .WithAnnotation(new CarrelloAnnotation())
            .WithIconName("Cart")
            .WithImageTag("8.0")            // la versione approvata dal platform team
            .WithComandiDelCarrello();      // i dati di prova a un clic

        return carrello;
    }

    /// <summary>
    /// Attacca il carrello alla slitta: riceve la connection string e dichiara la dipendenza;
    /// Aspire attende la readiness quando il carrello è una risorsa gestita localmente.
    /// </summary>
    public static IResourceBuilder<DotnetProjectResource> WithCarrello(
        this IResourceBuilder<DotnetProjectResource> slitta,
        IResourceBuilder<IResourceWithConnectionString> carrello)
    {
        ArgumentNullException.ThrowIfNull(slitta);
        ArgumentNullException.ThrowIfNull(carrello);

        slitta.VerificaCheSiaUnaSlitta("un carrello");

        // Il tipo espone una connection string; l'annotazione verifica che sia un carrello.
        if (!carrello.Resource.Annotations.OfType<CarrelloAnnotation>().Any())
        {
            throw new InvalidOperationException(
                $"'{carrello.Resource.Name}' non è un carrello del Polo Nord: usa builder.AddCarrello(...).");
        }

        if (slitta.Resource.Annotations.OfType<CarrelloAttaccatoAnnotation>().FirstOrDefault() is { } attaccato)
        {
            throw new InvalidOperationException(
                $"La slitta '{slitta.Resource.Name}' ha già il carrello '{attaccato.Carrello.Name}'.");
        }

        slitta.WithAnnotation(new CarrelloAttaccatoAnnotation(carrello.Resource));

        // Nella dashboard il carrello appare "dietro" la slitta.
        carrello.WithParentRelationship(slitta);

        // step-5: dal Redis locale si apre l'inventario dei regali, servito dalla slitta.
        if (carrello.Resource is RedisResource)
        {
            carrello.WithInventarioDeiRegali(slitta);
        }

        return slitta
            .WithReference(carrello)                                       // ConnectionStrings__{nome}
            .WaitFor(carrello)                                             // la slitta aspetta il carrello
            .WithEnvironment("Slitta__Carrello", carrello.Resource.Name);  // quale connection string usare
    }
}
