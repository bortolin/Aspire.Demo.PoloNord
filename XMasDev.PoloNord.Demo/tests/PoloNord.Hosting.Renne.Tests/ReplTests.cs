#pragma warning disable ASPIRETERMINAL001 // I terminali nella dashboard sono ancora sperimentali

using Aspire.Hosting;

namespace PoloNord.Hosting.Renne.Tests;

public class ReplTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(90);

    [Fact]
    public async Task LaConsoleDellaSlittaRispondeAiComandi()
    {
        var ct = CancellationToken.None;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.PoloNord_AppHost>(ct);

        await using var app = await appHost.BuildAsync(ct).WaitAsync(Timeout, ct);
        await app.StartAsync(ct).WaitAsync(Timeout, ct);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("slitta", ct).WaitAsync(Timeout, ct);

        // Il comando apre la console "slitta>" nel dock dei terminali.
        var apri = await app.ResourceCommands.ExecuteCommandAsync("slitta", "slitta-console", ct);
        Assert.True(apri.Success, apri.Message);

        var terminali = app.Services.GetRequiredService<TerminalService>();
        Assert.True(terminali.TryGetTerminal(apri.Data!.Value, out var console));
        Assert.Equal("slitta>", console!.Title);

        // Guidiamo la console come farebbe una persona: scriviamo e aspettiamo la risposta.
        await console.WaitForTextAsync("slitta>", Timeout, ct);
        await console.SendTextAsync("cometa riposo\r", ct);
        await console.WaitForTextAsync("a riposo", Timeout, ct);

        // ...e la dashboard lo sa.
        await app.ResourceNotifications
            .WaitForResourceAsync("cometa", e => e.Snapshot.State?.Text == "A riposo", ct)
            .WaitAsync(Timeout, ct);
    }
}
