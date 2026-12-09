using Aspire.Hosting;

namespace PoloNord.Hosting.Renne.Tests;

public class RennaTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task RudolphSiSvegliaEDiventaPronta()
    {
        var ct = CancellationToken.None;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.PoloNord_AppHost>(ct);

        await using var app = await appHost.BuildAsync(ct).WaitAsync(Timeout, ct);
        await app.StartAsync(ct).WaitAsync(Timeout, ct);

        var evento = await app.ResourceNotifications
            .WaitForResourceAsync("rudolph", e => e.Snapshot.State?.Text == "Pronta al volo", ct)
            .WaitAsync(Timeout, ct);

        var proprieta = evento.Snapshot.Properties.ToDictionary(p => p.Name, p => p.Value);
        Assert.Equal("100%", proprieta["renna.energia"]);
        Assert.Equal("4/5", proprieta["renna.velocita"]);
        Assert.Equal("🔴 Rosso", proprieta["renna.naso"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void LaVelocitaDeveStareTra1E5(int velocita)
    {
        var builder = DistributedApplication.CreateBuilder();
        var renna = builder.AddRenna("cometa");

        Assert.Throws<ArgumentOutOfRangeException>(() => { renna.WithVelocita(velocita); });
    }
}
