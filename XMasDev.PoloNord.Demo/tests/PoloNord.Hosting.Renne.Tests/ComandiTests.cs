using Aspire.Hosting;

namespace PoloNord.Hosting.Renne.Tests;

public class ComandiTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task IComandiArrivanoAllaSlittaETornanoInDashboard()
    {
        var ct = CancellationToken.None;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.PoloNord_AppHost>(ct);

        await using var app = await appHost.BuildAsync(ct).WaitAsync(Timeout, ct);
        await app.StartAsync(ct).WaitAsync(Timeout, ct);

        // Il monitor ha collegato la slitta alla dashboard.
        await AttendiStato(app, "rudolph", "In volo");

        // step-5: la renna (risorsa logica) ha il link al suo libretto, servito dalla slitta.
        var conLibretto = await app.ResourceNotifications
            .WaitForResourceAsync("rudolph", e => e.Snapshot.Urls.Any(u => u.Name == "libretto"), ct)
            .WaitAsync(Timeout, ct);
        Assert.EndsWith("/renne/rudolph", conLibretto.Snapshot.Urls.Single(u => u.Name == "libretto").Url);

        // ...e la slitta ha il manuale di volo tra i suoi link.
        var slitta = await app.ResourceNotifications
            .WaitForResourceAsync("slitta", e => e.Snapshot.Urls.Any(u => u.Url.EndsWith("/manuale")), ct)
            .WaitAsync(Timeout, ct);
        Assert.Contains(slitta.Snapshot.Urls, u => u.DisplayProperties.DisplayName == "🛷 Guarda la slitta");

        // ...e il carrello (un Redis "in confezione") porta all'inventario servito dalla slitta.
        await app.ResourceNotifications
            .WaitForResourceAsync("regali", e => e.Snapshot.Urls.Any(u => u.Url.EndsWith("/carrello")), ct)
            .WaitAsync(Timeout, ct);

        // Comando sulla renna → API della slitta → stato in dashboard.
        var riposo = await app.ResourceCommands.ExecuteCommandAsync("rudolph", "renna-riposo", ct);
        Assert.True(riposo.Success, riposo.Message);
        await AttendiStato(app, "rudolph", "A riposo");

        // Comando sulla slitta → tutte le renne a terra.
        var atterra = await app.ResourceCommands.ExecuteCommandAsync("slitta", "slitta-atterra", ct);
        Assert.True(atterra.Success, atterra.Message);
        await AttendiStato(app, "cometa", "A terra");

        // La bufera via API: la slitta la registra con la renna che guida.
        using var http = app.CreateHttpClient("slitta", "http");
        using var bufera = await http.PostAsync("/api/slitta/bufera?guida=rudolph&intensita=Tormenta", null, ct);
        bufera.EnsureSuccessStatusCode();
        var stato = await bufera.Content.ReadAsStringAsync(ct);
        Assert.Contains("\"guida\":\"rudolph\"", stato);
        Assert.Contains("\"intensita\":\"Tormenta\"", stato);

        // Il comando "Bufera" ha bisogno di una dashboard per chiedere chi guida: nei test non c'è.
        var senzaDashboard = await app.ResourceCommands.ExecuteCommandAsync("slitta", "slitta-bufera", ct).WaitAsync(Timeout, ct);
        Assert.False(senzaDashboard.Success);
    }

    private static Task AttendiStato(DistributedApplication app, string renna, string stato) =>
        app.ResourceNotifications
            .WaitForResourceAsync(renna, e => e.Snapshot.State?.Text == stato, CancellationToken.None)
            .WaitAsync(Timeout);
}
