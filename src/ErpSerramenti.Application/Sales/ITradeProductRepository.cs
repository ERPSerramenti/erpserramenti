using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Repository per l'accesso ai dati dei prodotti commercializzati.
/// </summary>
public interface ITradeProductRepository
{
    /// <summary>
    /// Elenca i prodotti commercializzati.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i prodotti disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei prodotti commercializzati.</returns>
    Task<IReadOnlyList<TradeProduct>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera un prodotto commercializzato per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del prodotto.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il prodotto trovato, oppure <c>null</c>.</returns>
    Task<TradeProduct?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se un codice prodotto esiste già.
    /// </summary>
    /// <param name="code">Codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per l'aggiornamento).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>true</c> se il codice esiste.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge un nuovo prodotto commercializzato.
    /// </summary>
    /// <param name="product">Il prodotto da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(TradeProduct product, CancellationToken ct);

    /// <summary>
    /// Rimuove un prodotto commercializzato.
    /// </summary>
    /// <param name="product">Il prodotto da rimuovere.</param>
    void Remove(TradeProduct product);

    /// <summary>
    /// Salva le modifiche sul database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
