using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Categoria di prodotti commercializzati.
/// </summary>
public class TradeProductCategory : Entity
{
    /// <summary>Costruttore privato vuoto per EF Core.</summary>
    private TradeProductCategory() { }

    /// <summary>Crea una nuova categoria di prodotti commercializzati.</summary>
    /// <param name="name">Nome della categoria.</param>
    /// <param name="sortOrder">Ordine di visualizzazione.</param>
    /// <param name="showsDoorFields">Se true i prodotti della categoria mostrano i campi delle porte interne.</param>
    public TradeProductCategory(string name, int sortOrder, bool showsDoorFields)
    {
        Update(name, sortOrder, showsDoorFields);
    }

    /// <summary>Nome della categoria.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Ordine di visualizzazione.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Se true i prodotti della categoria mostrano i campi delle porte interne.</summary>
    public bool ShowsDoorFields { get; private set; }

    /// <summary>
    /// Aggiorna i dati della categoria.
    /// </summary>
    /// <param name="name">Nome della categoria.</param>
    /// <param name="sortOrder">Ordine di visualizzazione.</param>
    /// <param name="showsDoorFields">Se true i prodotti della categoria mostrano i campi delle porte interne.</param>
    public void Update(string name, int sortOrder, bool showsDoorFields)
    {
        Name = ValidateName(name);
        SortOrder = ValidateSortOrder(sortOrder);
        ShowsDoorFields = showsDoorFields;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome della categoria è obbligatorio.");

        var trimmed = name.Trim();
        if (trimmed.Length > 60)
            throw new DomainException("Il nome della categoria non può superare 60 caratteri.");

        return trimmed;
    }

    private static int ValidateSortOrder(int sortOrder)
    {
        if (sortOrder < 0)
            throw new DomainException("L'ordine di visualizzazione non può essere negativo.");

        return sortOrder;
    }
}
