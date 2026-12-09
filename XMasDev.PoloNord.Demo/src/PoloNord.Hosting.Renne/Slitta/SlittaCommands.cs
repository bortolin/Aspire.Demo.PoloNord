using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

namespace Aspire.Hosting;

/// <summary>
/// I Custom Commands: i bottoni che compaiono nella dashboard accanto a renne e slitta.
/// </summary>
internal static class SlittaCommands
{
    /// <summary>
    /// Comandi della renna. Il bottone sta sulla renna, ma la richiesta va alle API della slitta.
    /// Sono attivi solo quando la slitta risponde (cioè quando il monitor ha aggiornato lo stato).
    /// </summary>
    public static IResourceBuilder<RennaResource> WithComandiDellaRenna(
        this IResourceBuilder<RennaResource> renna, EndpointReference slitta)
    {
        var nome = renna.Resource.Name;

        return renna
            .WithCommand("renna-carote", "Dai le carote",
                ctx => ComandaAsync(slitta, $"renne/{nome}/carote", "🥕 Gnam! Energia al 100%", ctx.CancellationToken),
                new CommandOptions
                {
                    Description = "Ricarica l'energia al 100% e sveglia la renna",
                    IconName = "Food",
                    IsHighlighted = true,
                    UpdateState = SeLaSlittaRisponde
                })
            .WithCommand("renna-turbo", "Turbo",
                ctx => ComandaAsync(slitta, $"renne/{nome}/turbo", "⚡ Turbo per 10 secondi!", ctx.CancellationToken),
                new CommandOptions
                {
                    Description = "Velocità doppia per 10 secondi (consuma molta energia)",
                    IconName = "Flash",
                    UpdateState = SeLaSlittaRisponde
                })
            .WithCommand("renna-riposo", "Mettila a riposo",
                ctx => ComandaAsync(slitta, $"renne/{nome}/riposo", "😴 Buonanotte", ctx.CancellationToken),
                new CommandOptions
                {
                    Description = "Smette di tirare e recupera energia",
                    IconName = "WeatherMoon",
                    UpdateState = SeLaSlittaRisponde
                });
    }

    // Gli stati che pubblica il monitor: se la renna ne ha uno, la slitta sta rispondendo.
    private static readonly HashSet<string> StatiDaSlitta = ["In volo", "Turbo!", "Stanca", "Dorme", "A riposo", "A terra"];

    private static ResourceCommandState SeLaSlittaRisponde(UpdateCommandStateContext ctx) =>
        ctx.ResourceSnapshot.State?.Text is { } stato && StatiDaSlitta.Contains(stato)
            ? ResourceCommandState.Enabled
            : ResourceCommandState.Disabled;

    /// <summary>
    /// Comandi della slitta. Usano <c>WithCommand</c> con codice nostro e <c>UpdateState</c>:
    /// "Atterra" compare solo in volo, "Decolla" solo a terra.
    /// </summary>
    public static IResourceBuilder<DotnetProjectResource> WithComandiDellaSlitta(
        this IResourceBuilder<DotnetProjectResource> slitta)
    {
        var annotazione = slitta.Resource.Annotations.OfType<SlittaAnnotation>().Single();
        var endpoint = slitta.GetEndpoint("http");

        return slitta
            .WithCommand("slitta-atterra", "Atterra",
                async ctx =>
                {
                    var esito = await ComandaAsync(endpoint, "slitta/atterra", "❄️ Atterrati sulla neve", ctx.CancellationToken);
                    if (esito.Success) await SlittaMonitor.AggiornaInVoloAsync(slitta.Resource, annotazione, false, ctx.Services);
                    return esito;
                },
                new CommandOptions
                {
                    Description = "Fa atterrare la slitta: le renne si riposano",
                    IconName = "ArrowDown",
                    IsHighlighted = true,
                    UpdateState = ctx => Stato(ctx, visibileSe: annotazione.InVolo)
                })
            .WithCommand("slitta-decolla", "Decolla",
                async ctx =>
                {
                    var esito = await ComandaAsync(endpoint, "slitta/decolla", "🛷 Decollati!", ctx.CancellationToken);
                    if (esito.Success) await SlittaMonitor.AggiornaInVoloAsync(slitta.Resource, annotazione, true, ctx.Services);
                    return esito;
                },
                new CommandOptions
                {
                    Description = "Si riparte: tutti in volo!",
                    IconName = "ArrowUp",
                    IsHighlighted = true,
                    // Senza renne il pulsante c'è, ma è spento: la slitta non può volare.
                    UpdateState = ctx => !slitta.Resource.Annotations.OfType<RennaAttaccataAnnotation>().Any() && !annotazione.InVolo
                        ? ResourceCommandState.Disabled
                        : Stato(ctx, visibileSe: !annotazione.InVolo)
                });
    }

    private static ResourceCommandState Stato(UpdateCommandStateContext ctx, bool visibileSe) =>
        !visibileSe ? ResourceCommandState.Hidden
        : ctx.ResourceSnapshot.HealthStatus == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy
            ? ResourceCommandState.Enabled
            : ResourceCommandState.Disabled;

    private static async Task<ExecuteCommandResult> ComandaAsync(
        EndpointReference slitta, string percorso, string messaggio, CancellationToken ct)
    {
        try
        {
            using var risposta = await SlittaMonitor.Http.PostAsync($"{slitta.Url}/api/{percorso}", null, ct);
            return risposta.IsSuccessStatusCode
                ? CommandResults.Success(messaggio)
                : CommandResults.Failure($"La slitta ha risposto {(int)risposta.StatusCode}: {await risposta.Content.ReadAsStringAsync(ct)}");
        }
        catch (HttpRequestException ex)
        {
            return CommandResults.Failure($"La slitta non risponde: {ex.Message}");
        }
    }
}
