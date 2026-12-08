using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Servizio applicativo per la gestione degli articoli.
/// </summary>
public sealed class ArticleService
{
    private readonly IArticleRepository repository;

    /// <summary>
    /// Costruttore del servizio articoli.
    /// </summary>
    /// <param name="repository">Repository degli articoli.</param>
    public ArticleService(IArticleRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca gli articoli ordinati per codice.
    /// </summary>
    /// <param name="category">Categoria da filtrare, oppure null per tutte.</param>
    /// <param name="includeInactive">Se includere anche gli articoli disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista degli articoli.</returns>
    public Task<IReadOnlyList<Article>> ListAsync(ArticleCategory? category, bool includeInactive, CancellationToken ct)
        => repository.ListAsync(category, includeInactive, ct);

    /// <summary>
    /// Crea un nuovo articolo.
    /// </summary>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'articolo creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<Article> CreateAsync(ArticleInput input, CancellationToken ct)
    {
        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var article = new Article(normalizedCode, input.Description, input.Category, input.Unit);
        article.SetSupplier(input.SupplierId, input.SupplierCode);

        await repository.AddAsync(article, ct);
        await repository.SaveChangesAsync(ct);

        return article;
    }

    /// <summary>
    /// Aggiorna un articolo esistente.
    /// </summary>
    /// <param name="id">Identificativo dell'articolo.</param>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'articolo aggiornato.</returns>
    /// <exception cref="DomainException">Se l'articolo non esiste o il codice è duplicato.</exception>
    public async Task<Article> UpdateAsync(int id, ArticleInput input, CancellationToken ct)
    {
        var article = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Articolo non trovato.");

        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        article.Update(normalizedCode, input.Description, input.Category, input.Unit);
        article.SetSupplier(input.SupplierId, input.SupplierCode);

        await repository.SaveChangesAsync(ct);

        return article;
    }

    /// <summary>
    /// Attiva o disattiva un articolo.
    /// </summary>
    /// <param name="id">Identificativo dell'articolo.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se l'articolo non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var article = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Articolo non trovato.");

        if (active)
        {
            article.Activate();
        }
        else
        {
            article.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un articolo. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo dell'articolo.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var article = await repository.GetAsync(id, ct);

        if (article is null)
        {
            return;
        }

        repository.Remove(article);
        await repository.SaveChangesAsync(ct);
    }
}
