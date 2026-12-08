using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Repository per gli articoli di catalogo.
/// </summary>
public interface IArticleRepository
{
    /// <summary>
    /// Elenca gli articoli ordinati per codice.
    /// </summary>
    /// <param name="category">Categoria da filtrare, oppure null per tutte.</param>
    /// <param name="includeInactive">Se includere anche gli articoli disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista degli articoli.</returns>
    Task<IReadOnlyList<Article>> ListAsync(ArticleCategory? category, bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera un articolo per identificativo.
    /// </summary>
    /// <param name="id">Identificativo dell'articolo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'articolo trovato, oppure null.</returns>
    Task<Article?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se un codice articolo è già in uso.
    /// </summary>
    /// <param name="code">Codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per l'aggiornamento).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>true se il codice esiste già.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge un nuovo articolo.
    /// </summary>
    /// <param name="article">L'articolo da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(Article article, CancellationToken ct);

    /// <summary>
    /// Rimuove un articolo.
    /// </summary>
    /// <param name="article">L'articolo da rimuovere.</param>
    void Remove(Article article);

    /// <summary>
    /// Salva le modifiche.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
