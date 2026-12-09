#pragma warning disable ASPIRETERMINAL001 // I terminali nella dashboard sono ancora sperimentali

using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.DependencyInjection;

namespace Aspire.Hosting;

/// <summary>
/// La REPL della slitta nella dashboard: lo stesso pattern di <c>AddSqlServer(...).WithRepl()</c>.
/// Un comando crea un terminale di proprietà dell'AppHost nel dock della dashboard,
/// e dentro gira la CLI del servizio.
/// </summary>
internal static class SlittaRepl
{
    public static IResourceBuilder<DotnetProjectResource> WithReplDellaSlitta(
        this IResourceBuilder<DotnetProjectResource> slitta, string progettoSlitta)
    {
        var endpoint = slitta.GetEndpoint("http");

        return slitta.WithCommand("slitta-console", "Console della slitta",
            ctx =>
            {
                var terminali = ctx.Services.GetRequiredService<TerminalService>();

                // La slitta stessa, avviata in modalità "repl", è la sua CLI.
                var terminale = terminali.CreateTerminal(new TerminalLaunchOptions
                {
                    Title = "slitta>",
                    Executable = "dotnet",
                    Arguments = ["run", "--project", progettoSlitta, "--no-build", "--no-launch-profile", "--", "repl", endpoint.Url],
                    Placement = TerminalPlacement.Dock
                });

                // Il terminale resta aperto nel dock: lo chiude l'AppHost quando si ferma.
                terminale.Show();
                // L'id del terminale torna come dato del comando: serve per automatizzarlo (vedi i test).
                return Task.FromResult(CommandResults.Success(
                    "🛷 Console aperta nel dock dei terminali", terminale.Id, CommandResultFormat.Text));
            },
            new CommandOptions
            {
                Description = "Apre la console slitta> nel dock dei terminali della dashboard",
                IconName = "WindowConsole",
                UpdateState = ctx => ctx.ResourceSnapshot.HealthStatus == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy
                    ? ResourceCommandState.Enabled
                    : ResourceCommandState.Disabled
            });
    }
}
