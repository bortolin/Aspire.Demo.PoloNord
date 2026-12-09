#pragma warning disable ASPIREINTERACTION001 // L'Interaction Service è ancora sperimentale

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.DependencyInjection;

namespace Aspire.Hosting;

/// <summary>
/// "Arriva una bufera: chi guida la slitta?"
/// Un comando che dialoga con chi usa la dashboard tramite l'Interaction Service.
/// </summary>
internal static class BuferaInteraction
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static IResourceBuilder<DotnetProjectResource> WithBufera(this IResourceBuilder<DotnetProjectResource> slitta)
    {
        var endpoint = slitta.GetEndpoint("http");

        return slitta.WithCommand("slitta-bufera", "Bufera di neve",
            ctx => ScatenaLaBuferaAsync(endpoint, ctx),
            new CommandOptions
            {
                Description = "Scatena una bufera e scegli quale renna guida la slitta",
                IconName = "WeatherSnow",
                IsHighlighted = true,
                UpdateState = ctx => ctx.ResourceSnapshot.HealthStatus == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy
                    ? ResourceCommandState.Enabled
                    : ResourceCommandState.Disabled
            });
    }

    private static async Task<ExecuteCommandResult> ScatenaLaBuferaAsync(EndpointReference slitta, ExecuteCommandContext ctx)
    {
        var interazioni = ctx.Services.GetRequiredService<IInteractionService>();
        if (!interazioni.IsAvailable)
        {
            return CommandResults.Failure("Nessuna dashboard con cui parlare: la bufera ha bisogno di qualcuno che scelga.");
        }

        // 1. Un dialogo con due input. Le renne si caricano DAL VIVO dalla slitta, con la loro energia.
        var guida = new InteractionInput
        {
            Name = "guida",
            Label = "Chi guida la slitta?",
            Description = "Nella nebbia vede la strada solo chi ha il **naso rosso**.",
            EnableDescriptionMarkdown = true,
            InputType = InputType.Choice,
            Required = true,
            DynamicLoading = new InputLoadOptions
            {
                LoadCallback = async load =>
                {
                    var stato = await LeggiStatoAsync(slitta, load.CancellationToken);
                    load.Input.Options = stato.Renne
                        .Select(r => KeyValuePair.Create(r.Nome, Descrivi(r)))
                        .ToList();
                }
            }
        };

        var intensita = new InteractionInput
        {
            Name = "intensita",
            Label = "Quanto è forte?",
            InputType = InputType.Choice,
            Required = true,
            Value = "Forte",
            Options =
            [
                KeyValuePair.Create("Leggera", "🌨️ Leggera"),
                KeyValuePair.Create("Forte", "❄️ Forte"),
                KeyValuePair.Create("Tormenta", "🌪️ Tormenta"),
            ]
        };

        var risposta = await interazioni.PromptInputsAsync(
            "❄️ Arriva una bufera!",
            "Il cielo sopra il Polo Nord si sta chiudendo. Scegli chi guida la squadra.",
            [guida, intensita],
            new InputsDialogInteractionOptions
            {
                PrimaryButtonText = "Si parte!",
                SecondaryButtonText = "Meglio restare in stalla",
                ShowSecondaryButton = true,
                // 2. La validazione parla la lingua del dominio: chi dorme non guida.
                ValidationCallback = async v =>
                {
                    var stato = await LeggiStatoAsync(slitta, v.CancellationToken);
                    var scelta = stato.Renne.FirstOrDefault(r => r.Nome == v.Inputs["guida"].Value);
                    if (scelta?.Condizione == "Dorme")
                    {
                        v.AddValidationError(v.Inputs["guida"], $"{scelta.Nome} dorme! Dalle le carote prima di metterla alla guida.");
                    }
                }
            },
            ctx.CancellationToken);

        if (risposta.Canceled)
        {
            return CommandResults.Canceled();
        }

        var nomeGuida = risposta.Data["guida"].Value!;
        var forza = risposta.Data["intensita"].Value!;

        // 3. Una conferma, solo se la scelta è rischiosa.
        var renna = (await LeggiStatoAsync(slitta, ctx.CancellationToken)).Renne.First(r => r.Nome == nomeGuida);
        if (!renna.NasoRosso)
        {
            var conferma = await interazioni.PromptConfirmationAsync(
                "🌫️ Sicuri?",
                $"**{nomeGuida}** non ha il naso rosso: nella nebbia la slitta andrà molto più piano. Partire lo stesso?",
                new MessageBoxInteractionOptions
                {
                    Intent = MessageIntent.Warning,
                    EnableMessageMarkdown = true,
                    PrimaryButtonText = "Sì, si parte",
                    SecondaryButtonText = "No, ci ripenso"
                },
                ctx.CancellationToken);

            if (!conferma.Data)
            {
                return CommandResults.Canceled();
            }
        }

        using var esito = await SlittaMonitor.Http.PostAsync(
            $"{slitta.Url}/api/slitta/bufera?guida={Uri.EscapeDataString(nomeGuida)}&intensita={forza}", null, ctx.CancellationToken);

        return esito.IsSuccessStatusCode
            ? CommandResults.Success($"❄️ Bufera {forza.ToLowerInvariant()}: guida {nomeGuida}!")
            : CommandResults.Failure($"La slitta ha risposto {(int)esito.StatusCode}");
    }

    private static string Descrivi(StatoRenna r) =>
        $"{(r.NasoRosso ? "🔴 " : "")}{r.Nome} · energia {r.Energia}%{(r.Condizione == "Dorme" ? " · 😴 dorme" : "")}";

    private static async Task<StatoSlitta> LeggiStatoAsync(EndpointReference slitta, CancellationToken ct) =>
        await SlittaMonitor.Http.GetFromJsonAsync<StatoSlitta>($"{slitta.Url}/api/stato", Json, ct)
        ?? new StatoSlitta(false, []);

    private sealed record StatoSlitta(bool InVolo, List<StatoRenna> Renne);

    private sealed record StatoRenna(string Nome, bool NasoRosso, int Energia, string Condizione);
}
