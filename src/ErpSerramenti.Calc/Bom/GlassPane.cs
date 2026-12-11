namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Vetro nella distinta base.
/// </summary>
/// <param name="Quantity">Quantità.</param>
/// <param name="WidthMm">Larghezza in millimetri.</param>
/// <param name="HeightMm">Altezza a sinistra in millimetri (o unica per vetri rettangolari).</param>
/// <param name="HeightRightMm">Altezza a destra in millimetri per vetri sagomati; <c>null</c> per vetri rettangolari.</param>
/// <param name="RadiusMm">Raggio del lato alto ad arco in millimetri; <c>null</c> per vetri senza arco.</param>
/// <param name="MaxHeightMm">Altezza nel punto più alto in millimetri; <c>null</c> per vetri senza arco.</param>
public sealed record GlassPane(
    int Quantity,
    decimal WidthMm,
    decimal HeightMm,
    decimal? HeightRightMm = null,
    decimal? RadiusMm = null,
    decimal? MaxHeightMm = null)
{
    /// <summary>
    /// Indica se il vetro è sagomato (altezza sinistra ≠ altezza destra oppure presente un raggio).
    /// </summary>
    public bool IsShaped =>
        (HeightRightMm.HasValue && HeightRightMm != HeightMm) ||
        RadiusMm.HasValue;

    /// <summary>
    /// Area di un singolo vetro in metri quadrati (rettangolo contenitore).
    /// </summary>
    public decimal AreaSquareMeters
    {
        get
        {
            var maxH = HeightMm;
            if (HeightRightMm.HasValue)
                maxH = Math.Max(maxH, HeightRightMm.Value);
            if (MaxHeightMm.HasValue)
                maxH = Math.Max(maxH, MaxHeightMm.Value);
            return Math.Round(WidthMm * maxH / 1_000_000m, 4, MidpointRounding.AwayFromZero);
        }
    }
}
