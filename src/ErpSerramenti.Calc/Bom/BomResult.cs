namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Risultato del calcolo della distinta base di una finestra.
/// </summary>
public sealed record BomResult(
    IReadOnlyList<ProfileCut> Cuts,
    IReadOnlyList<GlassPane> Glass,
    IReadOnlyList<SashSize> Sashes)
{
    /// <summary>
    /// Calcola il peso totale in kg della distinta base.
    /// </summary>
    /// <param name="weightKgPerMeterByProfileId">Dizionario ProfileId → peso in kg/m.</param>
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
