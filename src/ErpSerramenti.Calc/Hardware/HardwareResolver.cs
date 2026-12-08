using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Calc.Hardware;

/// <summary>
/// Risolve la ferramenta necessaria per una finestra a partire dalle regole hardware.
/// </summary>
public sealed class HardwareResolver
{
    /// <summary>
    /// Risolve le righe di ferramenta per tutte le ante della finestra.
    /// </summary>
    /// <param name="ruleSet">Insieme di regole hardware da applicare.</param>
    /// <param name="sashes">Elenco delle ante della finestra.</param>
    /// <param name="mainSashSide">Lato dell'anta principale (indice 1).</param>
    /// <param name="selectedOptionValueIds">Valori opzionali selezionati.</param>
    /// <param name="kitsById">Dizionario KitId → Kit per l'espansione dei kit.</param>
    /// <returns>Lista di righe di ferramenta aggregate per ArticleId, ordinate per ArticleId.</returns>
    public IReadOnlyList<HardwareLine> Resolve(
        HardwareRuleSet ruleSet,
        IReadOnlyList<SashSize> sashes,
        HandSide mainSashSide,
        IReadOnlyCollection<int> selectedOptionValueIds,
        IReadOnlyDictionary<int, Kit> kitsById)
    {
        if (sashes.Count == 0)
        {
            return Array.Empty<HardwareLine>();
        }

        var totals = new Dictionary<int, decimal>();

        for (int i = 0; i < sashes.Count; i++)
        {
            var sash = sashes[i];
            int sashIndex = i + 1;
            var side = sashIndex == 1 ? mainSashSide : OppositeSide(mainSashSide);
            int widthMm = (int)Math.Round(sash.WidthMm);
            int heightMm = (int)Math.Round(sash.HeightMm);

            foreach (var rule in ruleSet.Match(sashIndex, side, widthMm, heightMm, selectedOptionValueIds))
            {
                if (rule.ArticleId.HasValue)
                {
                    AddToTotals(totals, rule.ArticleId.Value, rule.Quantity);
                }

                if (rule.KitId.HasValue)
                {
                    if (!kitsById.TryGetValue(rule.KitId.Value, out var kit))
                    {
                        throw new InvalidOperationException($"Kit {rule.KitId.Value} non trovato.");
                    }

                    foreach (var item in kit.ItemsFor(widthMm, heightMm))
                    {
                        AddToTotals(totals, item.ArticleId, item.Quantity * rule.Quantity);
                    }
                }
            }
        }

        return totals
            .OrderBy(kv => kv.Key)
            .Select(kv => new HardwareLine(kv.Key, kv.Value))
            .ToList();
    }

    private static HandSide OppositeSide(HandSide side) => side switch
    {
        HandSide.Left => HandSide.Right,
        HandSide.Right => HandSide.Left,
        _ => HandSide.None
    };

    private static void AddToTotals(Dictionary<int, decimal> totals, int articleId, decimal quantity)
    {
        if (totals.TryGetValue(articleId, out var existing))
        {
            totals[articleId] = existing + quantity;
        }
        else
        {
            totals[articleId] = quantity;
        }
    }
}
