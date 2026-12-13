using System;
using System.Collections.Generic;
using System.Linq;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Seleziona le aree funzionali rilevanti nel testo della richiesta dell'utente.
/// </summary>
public static class AssistantAreaSelector
{
    private static readonly Dictionary<string, string[]> Roots = new(StringComparer.OrdinalIgnoreCase)
    {
        [AssistantAreas.Customers] = ["client", "anagraf", "fornitor", "partita iva", "telefono", "email"],
        [AssistantAreas.Catalog] = ["articol", "vetr", "ferrament", "guarnizion"],
        [AssistantAreas.Sales] = ["preventiv", "ordin", "posizion", "finestr", "portafinestr", "totale", "prezzo", "ricalcol", "cost", "margin", "guadagn"],
        [AssistantAreas.PriceLists] = ["listin", "prezz", "commercializz", "ricaric", "manodoper", "spese generali", "cost"],
        [AssistantAreas.Technical] = ["tipolog", "apertur", "accessor", "anta", "ante", "cassonett", "davanzal", "zanzarier", "tapparell"],
        [AssistantAreas.Profiles] = ["profil", "sistem", "telai"],
    };

    /// <summary>
    /// Restituisce le aree utili per la richiesta dell'utente, cercando nel testo le radici definite.
    /// </summary>
    /// <param name="text">Testo della richiesta dell'utente.</param>
    /// <returns>Insieme delle aree rilevate.</returns>
    public static IReadOnlySet<string> Select(string text)
    {
        var lower = text.ToLowerInvariant();
        var areas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (area, roots) in Roots)
        {
            if (roots.Any(r => lower.Contains(r)))
                areas.Add(area);
        }

        if (areas.Contains(AssistantAreas.Sales))
        {
            areas.Add(AssistantAreas.Customers);
            areas.Add(AssistantAreas.PriceLists);
            areas.Add(AssistantAreas.Technical);
            areas.Add(AssistantAreas.Catalog);
            areas.Add(AssistantAreas.Profiles);
        }

        if (areas.Count == 0)
        {
            areas.Add(AssistantAreas.Customers);
            areas.Add(AssistantAreas.Sales);
        }

        areas.Add(AssistantAreas.Navigation);

        return areas;
    }
}
