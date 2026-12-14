using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Repository per l'accesso ai dati delle categorie di prodotti commercializzati.
/// </summary>
public interface ITradeProductCategoryRepository
{
    /// <summary>
    /// Elenca le categorie ordinate per <see cref="TradeProductCategory.SortOrder"/> e <see cref="TradeProductCategory.Name"/>.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle categorie di prodotti commercializzati.</returns>
    Task<IReadOnlyList<TradeProductCategory>> ListAsync(CancellationToken ct);

    /// <summary>
    /// Recupera una categoria per identificativo.
    /// </summary>
    /// <param name="id">Identificativo della categoria.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La categoria trovata, oppure <c>null</c>.</returns>
    Task<TradeProductCategory?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se un nome di categoria esiste già (senza distinzione tra maiuscole e minuscole).
    /// </summary>
    /// <param name="name">Nome da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per l'aggiornamento).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>true</c> se il nome esiste.</returns>
    Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Verifica se la categoria è utilizzata da almeno un prodotto commercializzato.
    /// </summary>
    /// <param name="id">Identificativo della categoria.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>true</c> se la categoria è in uso.</returns>
    Task<bool> IsInUseAsync(int id, CancellationToken ct);

    /// <summary>
    /// Aggiunge una nuova categoria di prodotti commercializzati.
    /// </summary>
    /// <param name="category">La categoria da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(TradeProductCategory category, CancellationToken ct);

    /// <summary>
    /// Rimuove una categoria di prodotti commercializzati.
    /// </summary>
    /// <param name="category">La categoria da rimuovere.</param>
    void Remove(TradeProductCategory category);

    /// <summary>
    /// Salva le modifiche sul database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
