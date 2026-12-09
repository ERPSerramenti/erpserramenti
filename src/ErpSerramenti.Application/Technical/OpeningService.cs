using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Servizio applicativo per la gestione delle aperture.
/// </summary>
public sealed class OpeningService
{
    private readonly IOpeningRepository repository;
    private readonly IOpeningTypeRepository openingTypes;

    /// <summary>
    /// Costruttore del servizio aperture.
    /// </summary>
    /// <param name="repository">Repository delle aperture.</param>
    /// <param name="openingTypes">Repository dei tipi di apertura.</param>
    public OpeningService(IOpeningRepository repository, IOpeningTypeRepository openingTypes)
    {
        this.repository = repository;
        this.openingTypes = openingTypes;
    }

    /// <summary>
    /// Elenca le aperture ordinate per categoria e codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche le aperture disattivate.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle aperture.</returns>
    public Task<IReadOnlyList<Opening>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene un'apertura per identificativo.
    /// </summary>
    /// <param name="id">Identificativo dell'apertura.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'apertura, o null se non trovata.</returns>
    public Task<Opening?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Crea una nuova apertura.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="category">Categoria dell'apertura.</param>
    /// <param name="movement">Movimento dell'apertura.</param>
    /// <param name="hasHandle">Se l'apertura ha maniglia.</param>
    /// <param name="handleSide">Lato della maniglia.</param>
    /// <param name="hingeSide">Lato della cerniera.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'apertura creata.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<Opening> CreateAsync(
        string code,
        string name,
        OpeningCategory category,
        OpeningMovement movement,
        bool hasHandle,
        SashSide? handleSide,
        SashSide hingeSide,
        CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato da un'altra apertura.");
        }

        var opening = new Opening(normalizedCode, name, category, movement, hasHandle, handleSide, hingeSide);

        await repository.AddAsync(opening, ct);
        await repository.SaveChangesAsync(ct);

        return opening;
    }

    /// <summary>
    /// Aggiorna un'apertura esistente.
    /// </summary>
    /// <param name="id">Identificativo dell'apertura.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="category">Categoria dell'apertura.</param>
    /// <param name="movement">Movimento dell'apertura.</param>
    /// <param name="hasHandle">Se l'apertura ha maniglia.</param>
    /// <param name="handleSide">Lato della maniglia.</param>
    /// <param name="hingeSide">Lato della cerniera.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'apertura aggiornata.</returns>
    /// <exception cref="DomainException">Se l'apertura non esiste o il codice è duplicato.</exception>
    public async Task<Opening> UpdateAsync(
        int id,
        string code,
        string name,
        OpeningCategory category,
        OpeningMovement movement,
        bool hasHandle,
        SashSide? handleSide,
        SashSide hingeSide,
        CancellationToken ct)
    {
        var opening = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Apertura non trovata.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato da un'altra apertura.");
        }

        opening.Update(normalizedCode, name, category, movement, hasHandle, handleSide, hingeSide);

        await repository.SaveChangesAsync(ct);

        return opening;
    }

    /// <summary>
    /// Attiva o disattiva un'apertura.
    /// </summary>
    /// <param name="id">Identificativo dell'apertura.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se l'apertura non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var opening = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Apertura non trovata.");

        if (active)
        {
            opening.Activate();
        }
        else
        {
            opening.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un'apertura. Se non trovata non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo dell'apertura.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se l'apertura è usata in una tipologia.</exception>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var opening = await repository.GetAsync(id, ct);

        if (opening is null)
        {
            return;
        }

        var allTypes = await openingTypes.ListAsync(true, ct);

        foreach (var type in allTypes)
        {
            if (type.Layout.AllOpeningIds().Contains(id))
            {
                throw new DomainException($"L'apertura è usata nella tipologia {type.Code}: toglila prima dalla tipologia.");
            }
        }

        repository.Remove(opening);
        await repository.SaveChangesAsync(ct);
    }
}
