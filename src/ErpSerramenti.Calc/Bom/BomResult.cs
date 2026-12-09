namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Risultato del calcolo della distinta base di una finestra.
/// </summary>
/// <param name="Cuts">Tagli profilo aggregati.</param>
/// <param name="Glass">Vetri aggregati.</param>
/// <param name="Sashes">Dimensioni delle ante.</param>
/// <param name="Geometry">Geometria calcolata della finestra (per disegno e ferramenta).</param>
public sealed record BomResult(
    IReadOnlyList<ProfileCut> Cuts,
    IReadOnlyList<GlassPane> Glass,
    IReadOnlyList<SashSize> Sashes,
    WindowGeometry Geometry)
{
    /// <summary>
    /// Calcola il peso totale dei profili in kg.
    /// </summary>
    /// <param name="weightKgPerMeterByProfileId">Peso al metro per profilo.</param>
    /// <returns>Peso totale arrotondato a 3 decimali.</returns>
    public decimal TotalWeightKg(IReadOnlyDictionary<int, decimal> weightKgPerMeterByProfileId)
    {
        decimal total = 0m;
        foreach (var cut in Cuts)
        {
            if (weightKgPerMeterByProfileId.TryGetValue(cut.ProfileId, out var kgPerMeter))
            {
                total += cut.CutLengthMm / 1000m * cut.Quantity * kgPerMeter;
            }
        }
        return Math.Round(total, 3, MidpointRounding.AwayFromZero);
    }
}
