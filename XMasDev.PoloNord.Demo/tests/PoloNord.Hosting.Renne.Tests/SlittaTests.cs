using System.Runtime.CompilerServices;
using Aspire.Hosting;

namespace PoloNord.Hosting.Renne.Tests;

public class SlittaTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task LaSlittaDisegnaLeRenneAttaccate()
    {
        var ct = CancellationToken.None;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.PoloNord_AppHost>(ct);

        await using var app = await appHost.BuildAsync(ct).WaitAsync(Timeout, ct);
        await app.StartAsync(ct).WaitAsync(Timeout, ct);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("slitta", ct).WaitAsync(Timeout, ct);

        using var http = app.CreateHttpClient("slitta");
        var html = await http.GetStringAsync("/", ct);

        Assert.Contains("data-renna=\"rudolph\"", html);
        Assert.Contains("data-renna=\"cometa\"", html);
    }

    [Fact]
    public void LeRenneSiAttaccanoSoloAUnaSlitta()
    {
        var builder = DistributedApplication.CreateBuilder();
        var rudolph = builder.AddRenna("rudolph");
        var nonSlitta = builder.AddDotnetProject("carretto", ProgettoSlitta());

        var errore = Assert.Throws<InvalidOperationException>(() => { nonSlitta.WithRenna(rudolph); });
        Assert.Contains("non è una slitta", errore.Message);
    }

    [Fact]
    public void UnaRennaNonSiAttaccaDueVolte()
    {
        var builder = DistributedApplication.CreateBuilder();
        var rudolph = builder.AddRenna("rudolph");
        var slitta = builder.AddSlitta("slitta", ProgettoSlitta()).WithRenna(rudolph);

        Assert.Throws<InvalidOperationException>(() => { slitta.WithRenna(rudolph); });
    }

    // Percorso assoluto del progetto Blazor, ricavato dalla posizione di questo file sorgente.
    internal static string ProgettoSlitta([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../src/PoloNord.Slitta"));
}
