using System.Globalization;

namespace PoloNord.Slitta.Components.Scena;

/// <summary>
/// SVG e CSS vogliono il punto come separatore decimale, anche quando il server gira in italiano.
/// </summary>
public static class Svg
{
    public static string N(double valore) => valore.ToString("0.###", CultureInfo.InvariantCulture);
}
