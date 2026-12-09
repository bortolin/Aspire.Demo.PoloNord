namespace Aspire.Hosting.ApplicationModel;

/// <summary>
/// Una renna del Polo Nord: una risorsa "logica", senza processo né container dietro.
/// Il suo stato vive nell'AppHost e viene mostrato nella dashboard.
/// </summary>
public sealed class RennaResource(string name) : Resource(name)
{
    /// <summary>Velocità di crociera, da 1 (passeggiata) a 5 (fulmine).</summary>
    public int Velocita { get; internal set; } = 3;

    /// <summary>Il naso rosso illumina la strada quando c'è nebbia.</summary>
    public bool NasoRosso { get; internal set; }

    /// <summary>La slitta a cui la renna è attaccata, se c'è.</summary>
    public IResourceWithEndpoints? Slitta { get; internal set; }

    public override string ResourceTypeDisplayName => "Renna";
}
