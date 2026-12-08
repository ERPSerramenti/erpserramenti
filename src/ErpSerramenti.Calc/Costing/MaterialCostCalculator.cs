using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Hardware;
using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Calc.Costing;

/// <summary>
/// Calcola i costi materiali a partire dalla distinta base e dalla ferramenta risolta.
/// </summary>
public sealed class MaterialCostCalculator
{
    /// <summary>
    /// Calcola le righe di costo per profili, vetri e ferramenta.
    /// </summary>
    /// <param name="bom">Risultato della distinta base.</param>
    /// <param name="hardware">Righe di ferramenta risolta.</param>
    /// <param name="glassId">Identificativo del vetro.</param>
    /// <param name="weightKgPerMeterByProfileId">Dizionario ProfileId → peso in kg/m.</param>
    /// <param name="costLookup">Funzione di ricerca del costo per kind e id.</param>
    /// <returns>Lista di righe di costo.</returns>
    public IReadOnlyList<CostLine> Calculate(
        BomResult bom,
        IReadOnlyList<HardwareLine> hardware,
        int glassId,
        IReadOnlyDictionary<int, decimal> weightKgPerMeterByProfileId,
        Func<string, int, UnitCost?> costLookup)
    {
        var lines = new List<CostLine>();

        // --- Profili ---
        var profileMeters = new Dictionary<int, decimal>();
        var profileCodes = new Dictionary<int, string>();

        foreach (var cut in bom.Cuts)
        {
            decimal meters = cut.CutLengthMm * cut.Quantity / 1000m;

            if (profileMeters.TryGetValue(cut.ProfileId, out var existing))
            {
                profileMeters[cut.ProfileId] = existing + meters;
            }
            else
            {
                profileMeters[cut.ProfileId] = meters;
                profileCodes[cut.ProfileId] = cut.Code;
            }
        }

        foreach (var (profileId, meters) in profileMeters.OrderBy(kv => kv.Key))
        {
            var cost = costLookup("Profilo", profileId)
                ?? throw new InvalidOperationException($"Costo mancante per Profilo {profileId}.");

            decimal quantity;
            switch (cost.Unit)
            {
                case CostUnit.PerMeter:
                    quantity = meters;
                    break;
                case CostUnit.PerKilogram:
                    if (!weightKgPerMeterByProfileId.TryGetValue(profileId, out var kgPerMeter))
                    {
                        throw new InvalidOperationException($"Peso kg/m mancante per profilo {profileId}.");
                    }
                    quantity = meters * kgPerMeter;
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Unità non supportata per Profilo {profileId}: {cost.Unit}.");
            }

            quantity = Math.Round(quantity, 4, MidpointRounding.AwayFromZero);
            decimal total = Math.Round(quantity * cost.Amount, 2, MidpointRounding.AwayFromZero);

            lines.Add(new CostLine(
                "Profilo", profileId, profileCodes[profileId],
                quantity, cost.Unit, cost.Amount, total));
        }

        // --- Vetro ---
        if (bom.Glass.Count > 0)
        {
            var cost = costLookup("Vetro", glassId)
                ?? throw new InvalidOperationException($"Costo mancante per Vetro {glassId}.");

            if (cost.Unit != CostUnit.PerSquareMeter)
            {
                throw new InvalidOperationException(
                    $"Unità non supportata per Vetro {glassId}: {cost.Unit}.");
            }

            decimal totalArea = 0m;
            foreach (var pane in bom.Glass)
            {
                decimal paneArea = Math.Max(pane.AreaSquareMeters, cost.MinimumQuantity);
                totalArea += paneArea * pane.Quantity;
            }

            totalArea = Math.Round(totalArea, 4, MidpointRounding.AwayFromZero);
            decimal total = Math.Round(totalArea * cost.Amount, 2, MidpointRounding.AwayFromZero);

            lines.Add(new CostLine(
                "Vetro", glassId, "Vetro",
                totalArea, cost.Unit, cost.Amount, total));
        }

        // --- Ferramenta ---
        foreach (var hw in hardware.OrderBy(h => h.ArticleId))
        {
            var cost = costLookup("Ferramenta", hw.ArticleId)
                ?? throw new InvalidOperationException($"Costo mancante per Ferramenta {hw.ArticleId}.");

            decimal quantity;
            switch (cost.Unit)
            {
                case CostUnit.PerPiece:
                case CostUnit.PerMeter:
                    quantity = hw.Quantity;
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Unità non supportata per Ferramenta {hw.ArticleId}: {cost.Unit}.");
            }

            quantity = Math.Round(quantity, 4, MidpointRounding.AwayFromZero);
            decimal total = Math.Round(quantity * cost.Amount, 2, MidpointRounding.AwayFromZero);

            lines.Add(new CostLine(
                "Ferramenta", hw.ArticleId, $"Art. {hw.ArticleId}",
                quantity, cost.Unit, cost.Amount, total));
        }

        return lines;
    }

    /// <summary>
    /// Somma i totali di una serie di righe di costo.
    /// </summary>
    /// <param name="lines">Righe di costo da sommare.</param>
    /// <returns>Totale complessivo.</returns>
    public static decimal Sum(IEnumerable<CostLine> lines)
    {
        decimal total = 0m;
        foreach (var line in lines)
        {
            total += line.Total;
        }
        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }
}
