using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio applicativo per la gestione delle categorie di prodotti commercializzati.
/// </summary>
public sealed class TradeProductCategoryService
{
    private readonly ITradeProductCategoryRepository repository;

    /// <summary>Crea una nuova istanza del servizio.</summary>
    /// <param name="repository">Repository delle categorie.</param>
    public TradeProductCategoryService(ITradeProductCategoryRepository repository)
    {
        this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <summary>
    /// Elenca le categorie ordinate per ordine di visualizzazione e nome.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle categorie.</returns>
    public Task<IReadOnlyList<TradeProductCategory>> ListAsync(CancellationToken ct)
        => repository.ListAsync(ct);

    /// <summary>
    /// Crea una nuova categoria di prodotti commercializzati.
    /// </summary>
    /// <param name="name">Nome della categoria.</param>
    /// <param name="showsDoorFields">Se true la categoria mostra i campi delle porte interne.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La categoria creata.</returns>
    /// <exception cref="DomainException">Se il nome esiste già.</exception>
    public async Task<TradeProductCategory> CreateAsync(string name, bool showsDoorFields, CancellationToken ct)
    {
        var trimmed = name.Trim();

        if (await repository.NameExistsAsync(trimmed, null, ct))
            throw new DomainException($"La categoria {trimmed} esiste già.");

        var existing = await repository.ListAsync(ct);
        var maxSortOrder = existing.Count > 0
            ? existing.Max(c => c.SortOrder)
            : 0;

        var category = new TradeProductCategory(trimmed, maxSortOrder + 1, showsDoorFields);
        await repository.AddAsync(category, ct);
        await repository.SaveChangesAsync(ct);
        return category;
    }

    /// <summary>
    /// Aggiorna una categoria di prodotti commercializzati esistente.
    /// </summary>
    /// <param name="id">Identificativo della categoria.</param>
    /// <param name="name">Nuovo nome della categoria.</param>
    /// <param name="showsDoorFields">Se true la categoria mostra i campi delle porte interne.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La categoria aggiornata.</returns>
    /// <exception cref="DomainException">Se la categoria non esiste o il nome è duplicato.</exception>
    public async Task<TradeProductCategory> UpdateAsync(int id, string name, bool showsDoorFields, CancellationToken ct)
    {
        var category = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Categoria non trovata.");

        var trimmed = name.Trim();

        if (await repository.NameExistsAsync(trimmed, id, ct))
            throw new DomainException($"La categoria {trimmed} esiste già.");

        category.Update(trimmed, category.SortOrder, showsDoorFields);
        await repository.SaveChangesAsync(ct);
        return category;
    }

    /// <summary>
    /// Elimina una categoria di prodotti commercializzati.
    /// </summary>
    /// <param name="id">Identificativo della categoria.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se la categoria è in uso da prodotti commercializzati.</exception>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var category = await repository.GetAsync(id, ct);
        if (category is null)
            return;

        if (await repository.IsInUseAsync(id, ct))
            throw new DomainException("La categoria è usata da alcuni prodotti: spostali in un'altra categoria prima di eliminarla.");

        repository.Remove(category);
        await repository.SaveChangesAsync(ct);
    }
}
