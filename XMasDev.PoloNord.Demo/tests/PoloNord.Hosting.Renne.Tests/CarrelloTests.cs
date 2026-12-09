using System.Net.Http.Json;
using Aspire.Hosting;

namespace PoloNord.Hosting.Renne.Tests;

public class CarrelloTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(90);

    [Fact]
    public async Task IRegaliCaricatiDallaDashboardArrivanoAllaSlitta()
    {
        var ct = CancellationToken.None;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.PoloNord_AppHost>(ct);

        await using var app = await appHost.BuildAsync(ct).WaitAsync(Timeout, ct);
        await app.StartAsync(ct).WaitAsync(Timeout, ct);

        // La slitta aspetta il carrello (WaitFor): quando è healthy, il carrello è pronto.
        await app.ResourceNotifications.WaitForResourceHealthyAsync("slitta", ct).WaitAsync(Timeout, ct);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("regali", ct).WaitAsync(Timeout, ct);

        var svuota = await app.ResourceCommands.ExecuteCommandAsync("regali", "carrello-svuota", ct);
        Assert.True(svuota.Success, svuota.Message);
        var carica = await app.ResourceCommands.ExecuteCommandAsync("regali", "carrello-carica", ct);
        Assert.True(carica.Success, carica.Message);

        // Comando → Redis → la slitta lo legge con la connection string ricevuta da WithCarrello.
        using var http = app.CreateHttpClient("slitta");
        await AttendiAsync(async () =>
        {
            var carrello = await http.GetFromJsonAsync<Carrello>("/api/carrello", ct);
            return carrello is { Attaccato: true, Regali.Count: 5 };
        });
    }

    [Fact]
    public void IlCarrelloSiAttaccaSoloAUnaSlitta()
    {
        var builder = DistributedApplication.CreateBuilder();
        var carrello = builder.AddCarrello("regali");
        var nonSlitta = builder.AddDotnetProject("carretto", SlittaTests.ProgettoSlitta());

        var errore = Assert.Throws<InvalidOperationException>(() => { nonSlitta.WithCarrello(carrello); });
        Assert.Contains("non è una slitta", errore.Message);
    }

    [Fact]
    public void InPublishModeIlCarrelloEUnaConnectionString()
    {
        var builder = DistributedApplication.CreateBuilder(["--publisher", "manifest"]);

        Assert.True(builder.ExecutionContext.IsPublishMode);

        var carrello = builder.AddCarrello("regali");

        Assert.IsNotType<RedisResource>(carrello.Resource);
        Assert.Contains(carrello.Resource.Annotations, annotation => annotation is CarrelloAnnotation);

        var slitta = builder.AddSlitta("slitta", SlittaTests.ProgettoSlitta())
            .WithCarrello(carrello);

        Assert.Contains(slitta.Resource.Annotations, annotation => annotation is CarrelloAttaccatoAnnotation);
    }

    [Fact]
    public void UnRedisQualsiasiNonEUnCarrello()
    {
        var builder = DistributedApplication.CreateBuilder();
        var cache = builder.AddRedis("cache");
        var slitta = builder.AddSlitta("slitta", SlittaTests.ProgettoSlitta());

        var errore = Assert.Throws<InvalidOperationException>(() => { slitta.WithCarrello(cache); });
        Assert.Contains("non è un carrello", errore.Message);
    }

    [Fact]
    public void LaSlittaHaUnSoloCarrello()
    {
        var builder = DistributedApplication.CreateBuilder();
        var slitta = builder.AddSlitta("slitta", SlittaTests.ProgettoSlitta())
                            .WithCarrello(builder.AddCarrello("regali"));

        Assert.Throws<InvalidOperationException>(() => { slitta.WithCarrello(builder.AddCarrello("altri")); });
    }

    private static async Task AttendiAsync(Func<Task<bool>> condizione)
    {
        using var cts = new CancellationTokenSource(Timeout);
        while (!await condizione())
        {
            await Task.Delay(500, cts.Token);
        }
    }

    private sealed record Carrello(bool Attaccato, List<string> Regali);
}
