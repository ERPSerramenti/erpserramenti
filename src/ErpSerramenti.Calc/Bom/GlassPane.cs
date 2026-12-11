namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Vetro nella distinta base.
/// </summary>
/// <param name="Quantity">Quantità.</param>
/// <param name="WidthMm">Larghezza in millimetri.</param>
/// <param name="HeightMm">Altezza a sinistra in millimetri (o unica per vetri rettangolari).</param>
/// <param name="HeightRightMm">Altezza a destra in millimetri per vetri sagomati; <c>null</c> per vetri rettangolari.</param>
public sealed record GlassPane(int Quantity, decimal WidthMm, decimal HeightMm, decimal? HeightRightMm = null)
{
    /// <summary>
    /// Indica se il vetro è sagomato (altezza sinistra ≠ altezza destra).
    /// </summary>
    public bool IsShaped => HeightRightMm.HasValue && HeightRightMm != HeightMm;

    /// <summary>
    /// Area di un singolo vetro in metri quadrati (rettangolo contenitore).
    /// </summary>
    public decimal AreaSquareMeters
    {
        get
        {
            var maxH = HeightRightMm.HasValue ? Math.Max(HeightMm, HeightRightMm.Value) : HeightMm;
            return Math.Round(WidthMm * maxH / 1_000_000m, 4, MidpointRounding.AwayFromZero);
        }
    }
}
