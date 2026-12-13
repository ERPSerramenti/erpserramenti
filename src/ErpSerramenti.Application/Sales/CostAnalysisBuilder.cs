using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Costruisce un'analisi costi a partire dalle righe di costo e dagli avvisi di calcolo.
/// </summary>
public static class CostAnalysisBuilder
{
    private static readonly (string Kind, string GroupName)[] KnownOrder =
    [
        ("Profilo", "Profili"),
        ("Vetro", "Vetri"),
        ("Ferramenta", "Ferramenta"),
        ("Accessorio", "Accessori"),
        ("Finitura", "Finiture"),
        ("Manodopera", "Manodopera"),
        ("Spese generali", "Spese generali"),
    ];

    /// <summary>
    /// Costruisce l'analisi costi raggruppando le righe per categoria.
    /// </summary>
    /// <param name="lines">Righe di costo da analizzare.</param>
    /// <param name="warnings">Avvisi dal calcolo (per estrarre i costi mancanti).</param>
    /// <param name="netUnitPrice">Prezzo netto unitario di vendita, opzionale.</param>
    /// <returns>L'analisi costi completa.</returns>
    public static CostAnalysis Build(
        IReadOnlyList<CostLine> lines,
        IReadOnlyList<string> warnings,
        decimal? netUnitPrice)
    {
        var groups = BuildGroups(lines);
        var totalCost = groups.Count > 0
            ? Math.Round(groups.Sum(g => g.Total), 2, MidpointRounding.AwayFromZero)
            : 0m;

        decimal? margin = null;
        decimal? marginPercent = null;

        if (netUnitPrice.HasValue)
        {
            margin = Math.Round(netUnitPrice.Value - totalCost, 2, MidpointRounding.AwayFromZero);
            marginPercent = netUnitPrice.Value == 0m
                ? null
                : Math.Round(margin.Value / netUnitPrice.Value * 100m, 1, MidpointRounding.AwayFromZero);
        }

        var missingCosts = warnings
            .Where(w => w.StartsWith("Costo mancante", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();

        return new CostAnalysis(groups, totalCost, netUnitPrice, margin, marginPercent, missingCosts);
    }

    private static List<CostAnalysisGroup> BuildGroups(IReadOnlyList<CostLine> lines)
    {
        var result = new List<CostAnalysisGroup>();

        foreach (var (kind, groupName) in KnownOrder)
        {
            var groupLines = lines.Where(l => l.Kind == kind).ToList();
            if (groupLines.Count > 0)
            {
                result.Add(BuildGroup(groupName, groupLines));
            }
        }

        var knownKinds = KnownOrder.Select(k => k.Kind).ToHashSet();
        var unknownGroups = lines
            .Where(l => !knownKinds.Contains(l.Kind))
            .GroupBy(l => l.Kind)
            .OrderBy(g => g.Key, StringComparer.Ordinal);

        foreach (var g in unknownGroups)
        {
            result.Add(BuildGroup(g.Key, g.ToList()));
        }

        return result;
    }

    private static CostAnalysisGroup BuildGroup(string name, List<CostLine> lines)
    {
        var items = lines
            .Select(l => new CostAnalysisItem(
                l.Description,
                l.Quantity,
                GetUnitLabel(l.Unit),
                l.UnitAmount,
                l.Total))
            .ToList();

        var total = Math.Round(items.Sum(i => i.Total), 2, MidpointRounding.AwayFromZero);
        return new CostAnalysisGroup(name, items, total);
    }

    private static string GetUnitLabel(CostUnit unit) => unit switch
    {
        CostUnit.PerPiece => "pz",
        CostUnit.PerMeter => "m",
        CostUnit.PerKilogram => "kg",
        CostUnit.PerSquareMeter => "m²",
        CostUnit.PerHour => "h",
        _ => unit.ToString(),
    };
}
