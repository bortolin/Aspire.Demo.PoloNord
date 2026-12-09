using StackExchange.Redis;

namespace PoloNord.Slitta.Stato;

/// <summary>Fotografia del carrello dei regali: c'è un carrello attaccato? cosa contiene?</summary>
public sealed record CarrelloSnapshot(bool Attaccato, IReadOnlyList<string> Regali);

/// <summary>Il contenuto del carrello, aggiornato da <see cref="GuardaNelCarrello"/>.</summary>
public sealed class CarrelloState
{
    private CarrelloSnapshot _ultimo = new(false, []);

    /// <summary>Scatta quando il contenuto del carrello cambia: la UI si ridisegna.</summary>
    public event Action? Cambiato;

    public CarrelloSnapshot Fotografia() => _ultimo;

    internal void Aggiorna(IReadOnlyList<string> regali)
    {
        if (_ultimo.Attaccato && _ultimo.Regali.SequenceEqual(regali))
        {
            return;
        }

        _ultimo = new CarrelloSnapshot(true, regali);
        Cambiato?.Invoke();
    }
}

/// <summary>
/// Guarda nel carrello una volta al secondo. Il carrello è un Redis, ma la slitta non lo sa:
/// riceve solo una connection string, e il client Redis di Aspire fa il resto.
/// </summary>
public sealed class GuardaNelCarrello(IConnectionMultiplexer redis, CarrelloState carrello, ILogger<GuardaNelCarrello> log)
    : BackgroundService
{
    /// <summary>La lista Redis dei regali: la riempiono i comandi del carrello nella dashboard.</summary>
    private const string ChiaveRegali = "regali";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        do
        {
            try
            {
                var regali = await redis.GetDatabase().ListRangeAsync(ChiaveRegali);
                carrello.Aggiorna(regali.Select(r => r.ToString()).ToList());
            }
            catch (RedisException ex)
            {
                log.LogWarning(ex, "Non riesco a guardare nel carrello, riprovo tra un secondo");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
