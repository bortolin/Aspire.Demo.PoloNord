namespace Aspire.Hosting.ApplicationModel;

/// <summary>
/// Segna un progetto come "slitta": è un normale progetto .NET, ma solo le slitte
/// possono avere un carrello e delle renne attaccate.
/// Tiene anche l'ultimo stato letto dalla slitta (in volo o a terra).
/// </summary>
public sealed class SlittaAnnotation : IResourceAnnotation
{
    public bool InVolo { get; internal set; } = true;

    internal CancellationTokenSource? Monitor { get; set; }
}

/// <summary>Una renna attaccata alla slitta, nell'ordine in cui è stata aggiunta.</summary>
public sealed class RennaAttaccataAnnotation(RennaResource renna) : IResourceAnnotation
{
    public RennaResource Renna { get; } = renna;
}
