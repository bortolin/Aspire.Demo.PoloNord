namespace PoloNord.Slitta.Stato;

/// <summary>
/// La configurazione della slitta: arriva dall'AppHost tramite <c>WithRenna(...)</c>
/// come variabili d'ambiente <c>Slitta__Renne__N__*</c>.
/// </summary>
public sealed class SlittaOptions
{
    public List<RennaOptions> Renne { get; set; } = [];
}

public sealed class RennaOptions
{
    public string Nome { get; set; } = "";
    public int Velocita { get; set; } = 3;
    public bool NasoRosso { get; set; }
}
