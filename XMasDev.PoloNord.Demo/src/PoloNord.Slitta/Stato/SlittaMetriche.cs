using System.Diagnostics.Metrics;

namespace PoloNord.Slitta.Stato;

/// <summary>
/// Le metriche della slitta per OpenTelemetry: energia e velocità di ogni renna, velocità totale
/// e stato di volo. Sono gauge "osservabili": il valore si legge da <see cref="SlittaState"/>
/// solo quando l'exporter lo raccoglie, quindi non serve aggiornarle a mano.
/// Nella dashboard di Aspire compaiono in Metrics, sotto il meter <c>PoloNord.Slitta</c>.
/// </summary>
public sealed class SlittaMetriche
{
    public const string NomeMeter = "PoloNord.Slitta";

    public SlittaMetriche(IMeterFactory meterFactory, SlittaState slitta)
    {
        var meter = meterFactory.Create(NomeMeter);

        meter.CreateObservableGauge(
            "polonord.renna.energia",
            () => slitta.Fotografia().Renne.Select(r =>
                new Measurement<int>(r.Energia, new KeyValuePair<string, object?>("renna", r.Nome))),
            unit: "%",
            description: "Energia residua di ogni renna");

        meter.CreateObservableGauge(
            "polonord.renna.velocita",
            () => slitta.Fotografia().Renne.Select(r =>
                new Measurement<double>(r.VelocitaEffettiva, new KeyValuePair<string, object?>("renna", r.Nome))),
            description: "Velocità effettiva di ogni renna (0 se a terra, a riposo o addormentata)");

        meter.CreateObservableGauge(
            "polonord.slitta.velocita",
            () => slitta.Fotografia().VelocitaTotale,
            description: "Velocità totale della slitta: la somma delle renne");

        meter.CreateObservableGauge(
            "polonord.slitta.in_volo",
            () => slitta.Fotografia().InVolo ? 1 : 0,
            description: "1 se la slitta è in volo, 0 se è a terra");
    }
}
