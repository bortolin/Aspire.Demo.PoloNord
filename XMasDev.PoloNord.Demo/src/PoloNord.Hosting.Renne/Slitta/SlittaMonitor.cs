#pragma warning disable ASPIREINTERACTION001 // L'Interaction Service è ancora sperimentale

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Aspire.Hosting;

/// <summary>
/// Il ponte slitta → dashboard: legge lo stato della slitta ogni secondo
/// e lo pubblica sulle renne, così la dashboard mostra "Stanca", "Dorme", "Turbo!"...
/// </summary>
internal static class SlittaMonitor
{
    internal static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task AvviaAsync(Aspire.Hosting.Dotnet.DotnetProjectResource slitta, ResourceReadyEvent e, CancellationToken ct)
    {
        var annotazione = slitta.Annotations.OfType<SlittaAnnotation>().Single();

        // Se la slitta viene riavviata, il vecchio monitor si ferma e ne parte uno nuovo.
        annotazione.Monitor?.Cancel();
        var arresto = e.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        var cts = CancellationTokenSource.CreateLinkedTokenSource(arresto);
        annotazione.Monitor = cts;

        var notifiche = e.Services.GetRequiredService<ResourceNotificationService>();
        var interazioni = e.Services.GetRequiredService<IInteractionService>();
        var log = e.Services.GetRequiredService<ResourceLoggerService>().GetLogger(slitta);
        var endpoint = slitta.GetEndpoint("http");

        // step-5: ogni renna riceve il link al suo libretto, servito dalla slitta.
        var https = slitta.GetEndpoint("https");
        foreach (var renna in slitta.Annotations.OfType<RennaAttaccataAnnotation>().Select(a => a.Renna))
        {
            await SlittaUrls.PubblicaLibrettoAsync(notifiche, renna, https);
        }

        _ = Task.Run(() => OsservaAsync(slitta, annotazione, endpoint, notifiche, interazioni, log, cts.Token), cts.Token);
    }

    private static async Task OsservaAsync(
        Aspire.Hosting.Dotnet.DotnetProjectResource slitta,
        SlittaAnnotation annotazione,
        EndpointReference endpoint,
        ResourceNotificationService notifiche,
        IInteractionService interazioni,
        ILogger log,
        CancellationToken ct)
    {
        var renne = slitta.Annotations.OfType<RennaAttaccataAnnotation>().Select(a => a.Renna).ToList();
        var ultimo = new Dictionary<string, (string Stato, int Energia)>();

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
        {
            StatoSlitta? stato;
            try
            {
                stato = await Http.GetFromJsonAsync<StatoSlitta>($"{endpoint.Url}/api/stato", Json, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogDebug(ex, "La slitta non risponde, riprovo tra un secondo");
                continue;
            }

            if (stato is null)
            {
                continue;
            }

            await AggiornaInVoloAsync(slitta, annotazione, stato.InVolo, notifiche).ConfigureAwait(false);

            foreach (var renna in renne)
            {
                var dati = stato.Renne.FirstOrDefault(r => r.Nome == renna.Name);
                if (dati is null)
                {
                    continue;
                }

                var (testo, stile) = Descrivi(dati.Condizione);
                if (ultimo.TryGetValue(renna.Name, out var prima) && prima == (testo, dati.Energia))
                {
                    continue; // niente di nuovo: non disturbiamo la dashboard
                }

                // Una renna si è appena addormentata: avvisiamo chi guarda la dashboard.
                if (testo == "Dorme" && ultimo.TryGetValue(renna.Name, out var precedente) && precedente.Stato != "Dorme")
                {
                    AvvisaCheDorme(interazioni, renna.Name, ct);
                }

                ultimo[renna.Name] = (testo, dati.Energia);
                await notifiche.PublishUpdateAsync(renna, s => s with
                {
                    State = new ResourceStateSnapshot(testo, stile),
                    Properties = RennaBuilderExtensions.Proprieta(renna, dati.Energia)
                }).ConfigureAwait(false);
            }
        }
    }

    // La notifica resta aperta finché qualcuno non la chiude: non la aspettiamo.
    private static void AvvisaCheDorme(IInteractionService interazioni, string renna, CancellationToken ct)
    {
        if (!interazioni.IsAvailable)
        {
            return;
        }

        _ = interazioni.PromptNotificationAsync(
            $"😴 {renna} si è addormentata",
            $"Ha finito l'energia e la slitta rallenta. Usa il comando **Dai le carote** su {renna}.",
            new NotificationInteractionOptions
            {
                Intent = MessageIntent.Warning,
                EnableMessageMarkdown = true
            },
            ct);
    }

    /// <summary>
    /// Aggiorna "in volo / a terra" e ripubblica lo snapshot della slitta: è così che la dashboard
    /// rivaluta UpdateState e mostra "Decolla" al posto di "Atterra" (e viceversa).
    /// </summary>
    internal static Task AggiornaInVoloAsync(
        Aspire.Hosting.Dotnet.DotnetProjectResource slitta, SlittaAnnotation annotazione, bool inVolo, IServiceProvider servizi) =>
        AggiornaInVoloAsync(slitta, annotazione, inVolo, servizi.GetRequiredService<ResourceNotificationService>());

    private static async Task AggiornaInVoloAsync(
        Aspire.Hosting.Dotnet.DotnetProjectResource slitta, SlittaAnnotation annotazione, bool inVolo, ResourceNotificationService notifiche)
    {
        if (annotazione.InVolo == inVolo)
        {
            return;
        }

        annotazione.InVolo = inVolo;
        await notifiche.PublishUpdateAsync(slitta, s => s).ConfigureAwait(false);
    }

    private static (string Testo, string Stile) Descrivi(string condizione) => condizione switch
    {
        "InVolo"  => ("In volo", KnownResourceStateStyles.Success),
        "Turbo"   => ("Turbo!", KnownResourceStateStyles.Success),
        "Stanca"  => ("Stanca", KnownResourceStateStyles.Warn),
        "Dorme"   => ("Dorme", KnownResourceStateStyles.Error),
        "ARiposo" => ("A riposo", KnownResourceStateStyles.Info),
        "ATerra"  => ("A terra", KnownResourceStateStyles.Info),
        _         => (condizione, KnownResourceStateStyles.Info)
    };

    private sealed record StatoSlitta(bool InVolo, List<StatoRenna> Renne);

    private sealed record StatoRenna(string Nome, int Energia, string Condizione);
}
