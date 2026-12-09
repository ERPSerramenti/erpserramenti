using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Repository per i listini di vendita.
/// </summary>
public interface IPriceListRepository
{
    /// <summary>Elenca i listini ordinati per codice.</summary>
    Task<IReadOnlyList<PriceList>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>Restituisce il listino con l'identificativo specificato, con tabelle, celle e supplementi inclusi, o null.</summary>
    Task<PriceList?> GetAsync(int id, CancellationToken ct);

    /// <summary>Verifica se il codice esiste, escludendo eventualmente un id.</summary>
    Task<bool> ExistsCodeAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>Aggiunge un nuovo listino.</summary>
    Task AddAsync(PriceList priceList, CancellationToken ct);

    /// <summary>Rimuove un listino.</summary>
    void Remove(PriceList priceList);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
