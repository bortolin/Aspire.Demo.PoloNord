using System.Collections.Immutable;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Logging;

namespace Aspire.Hosting;

public static class RennaBuilderExtensions
{
    /// <summary>
    /// Aggiunge una renna alla stalla del Polo Nord.
    /// </summary>
    public static IResourceBuilder<RennaResource> AddRenna(
        this IDistributedApplicationBuilder builder,
        [ResourceName] string name)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var renna = new RennaResource(name);

        return builder.AddResource(renna)
            .WithIconName("AnimalPawPrint")
            .WithInitialState(new CustomResourceSnapshot
            {
                ResourceType = "Renna",
                State = new ResourceStateSnapshot("Dorme nella stalla", KnownResourceStateStyles.Info),
                Properties = []
            })
            .OnInitializeResource(SvegliaLaRennaAsync);
    }

    /// <summary>Imposta la velocità di crociera (1-5).</summary>
    public static IResourceBuilder<RennaResource> WithVelocita(
        this IResourceBuilder<RennaResource> builder, int velocita)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(velocita, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(velocita, 5);

        builder.Resource.Velocita = velocita;
        return builder;
    }

    /// <summary>Accende il naso rosso: indispensabile con la nebbia.</summary>
    public static IResourceBuilder<RennaResource> WithNasoRosso(
        this IResourceBuilder<RennaResource> builder)
    {
        builder.Resource.NasoRosso = true;
        return builder;
    }

    // Il "ciclo di vita" di una renna: si sveglia, si scalda e si dichiara pronta.
    private static async Task SvegliaLaRennaAsync(
        RennaResource renna, InitializeResourceEvent e, CancellationToken ct)
    {
        var log = e.Logger;
        var notifiche = e.Notifications;

        log.LogInformation("⏰ Suona la sveglia nella stalla di {Renna}", renna.Name);
        await notifiche.PublishUpdateAsync(renna, s => s with
        {
            State = new ResourceStateSnapshot("Si sveglia", KnownResourceStateStyles.Info),
            StartTimeStamp = DateTime.UtcNow,
            Properties = Proprieta(renna, energia: 30)
        });

        await Task.Delay(TimeSpan.FromSeconds(2), ct);

        log.LogInformation("🥕 {Renna} fa colazione con le carote", renna.Name);
        await notifiche.PublishUpdateAsync(renna, s => s with
        {
            State = new ResourceStateSnapshot("Si scalda gli zoccoli", KnownResourceStateStyles.Warn),
            Properties = Proprieta(renna, energia: 70)
        });

        await Task.Delay(TimeSpan.FromSeconds(2), ct);

        if (renna.NasoRosso)
        {
            log.LogInformation("🔴 {Renna} accende il naso rosso", renna.Name);
        }

        log.LogInformation("✅ {Renna} è pronta al volo (velocità {Velocita}/5)", renna.Name, renna.Velocita);
        await notifiche.PublishUpdateAsync(renna, s => s with
        {
            State = new ResourceStateSnapshot("Pronta al volo", KnownResourceStateStyles.Success),
            Properties = Proprieta(renna, energia: 100)
        });
    }

    internal static ImmutableArray<ResourcePropertySnapshot> Proprieta(RennaResource renna, int energia) =>
    [
        new("renna.energia", $"{energia}%") { DisplayName = "Energia", IsHighlighted = true },
        new("renna.velocita", $"{renna.Velocita}/5") { DisplayName = "Velocità" },
        new("renna.naso", renna.NasoRosso ? "🔴 Rosso" : "⚫ Normale") { DisplayName = "Naso" },
    ];
}
