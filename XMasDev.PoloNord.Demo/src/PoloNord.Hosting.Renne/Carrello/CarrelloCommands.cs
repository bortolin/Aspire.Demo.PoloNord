using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Aspire.Hosting;

/// <summary>
/// I Custom Commands del carrello: i dati di prova a un clic.
/// Funzionano su una risorsa Redis "in confezione": per i comandi non serve una custom resource.
/// </summary>
internal static class CarrelloCommands
{
    /// <summary>La lista Redis dei regali: la legge anche la slitta.</summary>
    internal const string ChiaveRegali = "regali";

    private const int Capienza = 24;

    private static readonly string[] Regali =
    [
        "Trenino di legno", "Bambola di pezza", "Puzzle da 1000 pezzi", "Monopattino", "Libro di fiabe",
        "Scatola di pastelli", "Pallone", "Robot a molla", "Renna di peluche", "Slittino",
        "Costruzioni", "Calze di lana", "Aquilone", "Trottola", "Tamburo", "Carillon"
    ];

    public static IResourceBuilder<RedisResource> WithComandiDelCarrello(this IResourceBuilder<RedisResource> carrello) =>
        carrello
            .WithCommand("carrello-carica", "Carica i regali",
                ctx => CaricaAsync(carrello.Resource, ctx.CancellationToken),
                new CommandOptions
                {
                    Description = "Dati di prova: aggiunge 5 regali al carrello",
                    IconName = "Add",
                    IsHighlighted = true,
                    UpdateState = SeIlCarrelloEPronto
                })
            .WithCommand("carrello-svuota", "Svuota il carrello",
                ctx => SvuotaAsync(carrello.Resource, ctx.CancellationToken),
                new CommandOptions
                {
                    Description = "Toglie tutti i regali dal carrello",
                    IconName = "Delete",
                    ConfirmationMessage = "Svuotare il carrello? Tutti i regali caricati andranno persi.",
                    UpdateState = SeIlCarrelloEPronto
                });

    private static ResourceCommandState SeIlCarrelloEPronto(UpdateCommandStateContext ctx) =>
        ctx.ResourceSnapshot.HealthStatus == HealthStatus.Healthy
            ? ResourceCommandState.Enabled
            : ResourceCommandState.Disabled;

    private static async Task<ExecuteCommandResult> CaricaAsync(RedisResource carrello, CancellationToken ct)
    {
        await using var redis = await ApriAsync(carrello, ct);
        var db = redis.GetDatabase();

        var giaCaricati = await db.ListLengthAsync(ChiaveRegali);
        var quanti = (int)Math.Min(5, Capienza - giaCaricati);
        if (quanti <= 0)
        {
            return CommandResults.Failure($"Il carrello è pieno: ci sono già {giaCaricati} regali.");
        }

        var nuovi = Random.Shared.GetItems(Regali, quanti).Select(r => (RedisValue)r).ToArray();
        var totale = await db.ListRightPushAsync(ChiaveRegali, nuovi);

        return CommandResults.Success($"🎁 Caricati {quanti} regali: nel carrello ce ne sono {totale}.");
    }

    private static async Task<ExecuteCommandResult> SvuotaAsync(RedisResource carrello, CancellationToken ct)
    {
        await using var redis = await ApriAsync(carrello, ct);
        await redis.GetDatabase().KeyDeleteAsync(ChiaveRegali);

        return CommandResults.Success("🧹 Carrello vuoto.");
    }

    // Il comando apre il carrello con la STESSA connection string che riceve la slitta:
    // un'espressione che diventa stringa solo adesso, quando porta e password esistono.
    private static async Task<ConnectionMultiplexer> ApriAsync(RedisResource carrello, CancellationToken ct)
    {
        var connectionString = await carrello.ConnectionStringExpression.GetValueAsync(ct)
            ?? throw new InvalidOperationException($"Il carrello '{carrello.Name}' non ha ancora una connection string.");

        return await ConnectionMultiplexer.ConnectAsync(connectionString);
    }
}
