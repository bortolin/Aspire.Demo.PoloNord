using Microsoft.Extensions.Options;

namespace PoloNord.Slitta.Stato;

public enum Modo { Volo, Turbo, Riposo }

public enum Condizione { InVolo, Turbo, Stanca, Dorme, ARiposo, ATerra }

/// <summary>Fotografia immutabile di una renna, pronta da disegnare o da mandare all'AppHost.</summary>
public sealed record RennaSnapshot(
    string Nome,
    int VelocitaBase,
    bool NasoRosso,
    int Energia,
    Condizione Condizione,
    double VelocitaEffettiva);

public enum Intensita { Leggera, Forte, Tormenta }

/// <summary>Una bufera in corso: chi guida la slitta e quanto manca alla fine.</summary>
public sealed record BuferaSnapshot(string Guida, bool GuidaConNasoRosso, Intensita Intensita, int SecondiRimasti);

public sealed record SlittaSnapshot(bool InVolo, IReadOnlyList<RennaSnapshot> Renne, BuferaSnapshot? Bufera = null)
{
    public double VelocitaTotale => Renne.Sum(r => r.VelocitaEffettiva);
}

/// <summary>
/// Lo stato vivo della slitta: l'energia delle renne cala in volo, le carote la ricaricano,
/// il turbo la consuma in fretta e il riposo la recupera.
/// </summary>
public sealed class SlittaState
{
    private const double SogliaStanchezza = 30;
    private static readonly TimeSpan DurataTurbo = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan RiposoMinimo = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan DurataBufera = TimeSpan.FromSeconds(20);

    private readonly Lock _lock = new();
    private readonly List<Renna> _renne;
    private bool _inVolo = true;
    private (string Guida, Intensita Intensita, DateTime FinoA)? _bufera;

    public SlittaState(IOptions<SlittaOptions> opzioni)
    {
        _renne = opzioni.Value.Renne
            .Select(r => new Renna(r.Nome, Math.Clamp(r.Velocita, 1, 5), r.NasoRosso))
            .ToList();

        // Senza renne la slitta non vola: resta a terra ad aspettarle.
        _inVolo = _renne.Count > 0;
    }

    /// <summary>Scatta ogni volta che qualcosa cambia: la UI si ridisegna.</summary>
    public event Action? Cambiato;

    public SlittaSnapshot Fotografia()
    {
        lock (_lock)
        {
            BuferaSnapshot? bufera = null;
            var nebbia = 1.0;
            if (_bufera is { } b)
            {
                var guida = _renne.First(r => r.Nome == b.Guida);
                bufera = new BuferaSnapshot(b.Guida, guida.NasoRosso, b.Intensita,
                    (int)Math.Ceiling(Math.Max(0, (b.FinoA - DateTime.UtcNow).TotalSeconds)));

                // Con il naso rosso davanti si vede la strada; senza, si procede a tentoni.
                nebbia = guida.NasoRosso ? 0.9 : 0.4;
            }

            var renne = _renne
                .Select(r => r.Fotografia(_inVolo))
                .Select(r => r with { VelocitaEffettiva = r.VelocitaEffettiva * nebbia })
                .ToList();

            return new SlittaSnapshot(_inVolo, renne, bufera);
        }
    }

    public bool AzioneRenna(string nome, string azione)
    {
        lock (_lock)
        {
            var renna = _renne.FirstOrDefault(r => string.Equals(r.Nome, nome, StringComparison.OrdinalIgnoreCase));
            if (renna is null)
            {
                return false;
            }

            switch (azione.ToLowerInvariant())
            {
                case "carote":
                    renna.Energia = 100;
                    renna.Modo = Modo.Volo;
                    break;
                case "turbo":
                    if (renna.Energia <= 0) return false; // chi dorme non va in turbo
                    renna.Modo = Modo.Turbo;
                    renna.TurboFinoA = DateTime.UtcNow + DurataTurbo;
                    break;
                case "riposo":
                    renna.Modo = Modo.Riposo;
                    renna.RiposoFinoA = DateTime.UtcNow + RiposoMinimo;
                    break;
                default:
                    return false;
            }
        }

        Cambiato?.Invoke();
        return true;
    }

    public bool AzioneSlitta(string azione)
    {
        lock (_lock)
        {
            switch (azione.ToLowerInvariant())
            {
                case "decolla" when _renne.Count == 0: return false; // senza renne non si decolla
                case "decolla": _inVolo = true; break;
                case "atterra": _inVolo = false; break;
                default: return false;
            }
        }

        Cambiato?.Invoke();
        return true;
    }

    /// <summary>Scatena una bufera di neve: la renna scelta guida la slitta nella nebbia.</summary>
    public bool Bufera(string guida, Intensita intensita)
    {
        lock (_lock)
        {
            var renna = _renne.FirstOrDefault(r => string.Equals(r.Nome, guida, StringComparison.OrdinalIgnoreCase));
            if (renna is null)
            {
                return false;
            }

            _bufera = (renna.Nome, intensita, DateTime.UtcNow + DurataBufera);
        }

        Cambiato?.Invoke();
        return true;
    }

    /// <summary>Fa passare il tempo: energia che cala in volo e si recupera a riposo.</summary>
    public void Avanza(TimeSpan dt)
    {
        var secondi = dt.TotalSeconds;
        var adesso = DateTime.UtcNow;

        lock (_lock)
        {
            if (_bufera is { } b && adesso >= b.FinoA)
            {
                _bufera = null; // torna il sereno
            }

            foreach (var r in _renne)
            {
                if (r.Modo == Modo.Turbo && adesso >= r.TurboFinoA)
                {
                    r.Modo = Modo.Volo;
                }

                if (!_inVolo || r.Modo == Modo.Riposo)
                {
                    r.Energia = Math.Min(100, r.Energia + (r.Modo == Modo.Riposo ? 8 : 2) * secondi);
                    if (r.Modo == Modo.Riposo && r.Energia >= 100 && adesso >= r.RiposoFinoA)
                    {
                        r.Modo = Modo.Volo; // riposata: torna a tirare la slitta
                    }
                }
                else if (r.Energia > 0)
                {
                    var consumo = r.Modo == Modo.Turbo ? r.VelocitaBase * 1.2 : r.VelocitaBase * 0.25;
                    r.Energia = Math.Max(0, r.Energia - consumo * secondi);
                    if (r.Energia <= 0)
                    {
                        r.Modo = Modo.Volo; // si è addormentata: niente più turbo
                    }
                }
            }
        }

        Cambiato?.Invoke();
    }

    private sealed class Renna(string nome, int velocitaBase, bool nasoRosso)
    {
        public string Nome { get; } = nome;
        public int VelocitaBase { get; } = velocitaBase;
        public bool NasoRosso { get; } = nasoRosso;
        public double Energia { get; set; } = 100;
        public Modo Modo { get; set; } = Modo.Volo;
        public DateTime TurboFinoA { get; set; }
        public DateTime RiposoFinoA { get; set; }

        public RennaSnapshot Fotografia(bool slittaInVolo)
        {
            var condizione =
                !slittaInVolo ? Condizione.ATerra :
                Modo == Modo.Riposo ? Condizione.ARiposo :
                Energia <= 0 ? Condizione.Dorme :
                Modo == Modo.Turbo ? Condizione.Turbo :
                Energia < SogliaStanchezza ? Condizione.Stanca :
                Condizione.InVolo;

            var velocita = condizione switch
            {
                Condizione.InVolo => VelocitaBase,
                Condizione.Turbo => VelocitaBase * 2.0,
                Condizione.Stanca => VelocitaBase / 2.0,
                _ => 0
            };

            return new RennaSnapshot(Nome, VelocitaBase, NasoRosso, (int)Math.Round(Energia), condizione, velocita);
        }
    }
}

/// <summary>L'orologio del Polo Nord: fa avanzare lo stato della slitta due volte al secondo.</summary>
public sealed class OrologioDelPoloNord(SlittaState slitta) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Tick);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            slitta.Avanza(Tick);
        }
    }
}
