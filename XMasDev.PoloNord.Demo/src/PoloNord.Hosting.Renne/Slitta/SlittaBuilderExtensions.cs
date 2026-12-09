using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

namespace Aspire.Hosting;

public static class SlittaBuilderExtensions
{
    /// <summary>
    /// Aggiunge la slitta di Babbo Natale: l'app Blazor che disegna la scena con carrello e renne.
    /// Non è una risorsa nuova: è un progetto .NET con le convenzioni del Polo Nord.
    /// </summary>
    /// <param name="builder">L'AppHost.</param>
    /// <param name="name">Il nome della slitta.</param>
    /// <param name="percorso">Il percorso del progetto Blazor della slitta, relativo all'AppHost.</param>
    public static IResourceBuilder<DotnetProjectResource> AddSlitta(
        this IDistributedApplicationBuilder builder,
        [ResourceName] string name,
        string percorso)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);

        // Il percorso completo del progetto serve alla console (step-6).
        var progetto = Path.GetFullPath(percorso, builder.AppHostDirectory);

        return builder.AddDotnetProject(name, percorso)
            .WithAnnotation(new SlittaAnnotation())
            .WithIconName("Gift")
            .WithExternalHttpEndpoints()
            .WithHttpHealthCheck("/health")
            .WithEnvironment(PassaLeRenneAllaSlitta)
            .WithComandiDellaSlitta()
            .WithBufera()
            .WithUrlDellaSlitta()
            .WithReplDellaSlitta(progetto)
            .OnResourceReady(SlittaMonitor.AvviaAsync);
    }

    /// <summary>
    /// Attacca una renna alla slitta. L'ordine conta: la prima renna aggiunta guida la squadra.
    /// </summary>
    public static IResourceBuilder<DotnetProjectResource> WithRenna(
        this IResourceBuilder<DotnetProjectResource> slitta,
        IResourceBuilder<RennaResource> renna)
    {
        ArgumentNullException.ThrowIfNull(slitta);
        ArgumentNullException.ThrowIfNull(renna);

        slitta.VerificaCheSiaUnaSlitta("le renne");

        if (slitta.Resource.Annotations.OfType<RennaAttaccataAnnotation>().Any(a => a.Renna == renna.Resource))
        {
            throw new InvalidOperationException(
                $"La renna '{renna.Resource.Name}' è già attaccata alla slitta '{slitta.Resource.Name}'.");
        }

        if (renna.Resource.Slitta is { } altra && altra != slitta.Resource)
        {
            throw new InvalidOperationException(
                $"La renna '{renna.Resource.Name}' tira già la slitta '{altra.Name}'.");
        }

        slitta.WithAnnotation(new RennaAttaccataAnnotation(renna.Resource));
        renna.Resource.Slitta = slitta.Resource;

        // Nella dashboard la renna appare "sotto" la slitta.
        renna.WithParentRelationship(slitta);

        // I comandi della renna chiamano le API della slitta.
        renna.WithComandiDellaRenna(slitta.GetEndpoint("http"));

        return slitta;
    }

    /// <summary>Lancia un errore parlante se la risorsa non è stata creata con <c>AddSlitta</c>.</summary>
    internal static void VerificaCheSiaUnaSlitta(this IResourceBuilder<DotnetProjectResource> slitta, string cosa)
    {
        if (!slitta.Resource.Annotations.OfType<SlittaAnnotation>().Any())
        {
            throw new InvalidOperationException(
                $"'{slitta.Resource.Name}' non è una slitta: usa builder.AddSlitta(...) prima di attaccare {cosa}.");
        }
    }

    // La configurazione arriva alla slitta come variabili d'ambiente:
    //   Slitta__Renne__0__Nome=rudolph, Slitta__Renne__0__Velocita=4, Slitta__Renne__0__NasoRosso=true
    private static void PassaLeRenneAllaSlitta(EnvironmentCallbackContext context)
    {
        var renne = context.Resource.Annotations.OfType<RennaAttaccataAnnotation>().ToList();

        for (var i = 0; i < renne.Count; i++)
        {
            var renna = renne[i].Renna;
            context.EnvironmentVariables[$"Slitta__Renne__{i}__Nome"] = renna.Name;
            context.EnvironmentVariables[$"Slitta__Renne__{i}__Velocita"] = renna.Velocita.ToString();
            context.EnvironmentVariables[$"Slitta__Renne__{i}__NasoRosso"] = renna.NasoRosso ? "true" : "false";
        }
    }
}
