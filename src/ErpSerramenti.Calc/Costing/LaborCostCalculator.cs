using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Calc.Costing;

/// <summary>
/// Calcolatore statico per i costi di manodopera, spese generali e ricarico.
/// </summary>
public static class LaborCostCalculator
{
    /// <summary>
    /// Calcola le righe di costo per manodopera e spese generali di un serramento.
    /// </summary>
    /// <param name="settings">Impostazioni dei costi aziendali.</param>
    /// <param name="widthMm">Larghezza del serramento in millimetri.</param>
    /// <param name="heightMm">Altezza del serramento in millimetri.</param>
    /// <param name="sashCount">Numero di ante.</param>
    /// <param name="materialCost">Costo dei materiali.</param>
    /// <returns>Lista di <see cref="CostLine"/> (vuota se non ci sono costi aggiuntivi).</returns>
    public static IReadOnlyList<CostLine> Calculate(
        CostSettings settings,
        int widthMm,
        int heightMm,
        int sashCount,
        decimal materialCost)
    {
        var lines = new List<CostLine>();

        var minutes = settings.LaborMinutesFor(widthMm, heightMm, sashCount);
        decimal laborTotal = 0m;

        if (minutes > 0m && settings.LaborHourlyRate > 0m)
        {
            var hours = Math.Round(minutes / 60m, 4, MidpointRounding.AwayFromZero);
            laborTotal = Math.Round(hours * settings.LaborHourlyRate, 2, MidpointRounding.AwayFromZero);

            lines.Add(new CostLine(
                "Manodopera",
                0,
                $"Lavorazione {minutes:0.##} minuti",
                hours,
                CostUnit.PerHour,
                settings.LaborHourlyRate,
                laborTotal));
        }

        if (settings.OverheadPercent > 0m)
        {
            var overheadBase = materialCost + laborTotal;
            var overheadAmount = Math.Round(
                overheadBase * settings.OverheadPercent / 100m,
                2,
                MidpointRounding.AwayFromZero);

            lines.Add(new CostLine(
                "Spese generali",
                0,
                $"Spese generali {settings.OverheadPercent:0.##}%",
                1m,
                CostUnit.PerPiece,
                overheadAmount,
                overheadAmount));
        }

        return lines;
    }
}
