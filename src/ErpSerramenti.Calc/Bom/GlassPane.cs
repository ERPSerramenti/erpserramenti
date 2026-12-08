namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Vetro nella distinta base.
/// </summary>
public sealed record GlassPane(int Quantity, decimal WidthMm, decimal HeightMm)
{
    /// <summary>
    /// Area di un singolo vetro in metri quadrati.
    /// </summary>
    public decimal AreaSquareMeters =>
        Math.Round(WidthMm * HeightMm / 1_000_000m, 4, MidpointRounding.AwayFromZero);
}
