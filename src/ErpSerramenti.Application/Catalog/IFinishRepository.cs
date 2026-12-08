using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Repository per l'accesso ai dati delle finiture.
/// </summary>
public interface IFinishRepository
{
    /// <summary>
    /// Elenca le finiture ordinate per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche le finiture disattivate.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle finiture.</returns>
    Task<IReadOnlyList<Finish>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera una finitura per identificativo.
    /// </summary>
    /// <param name="id">Identificativo della finitura.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La finitura trovata oppure <c>null</c>.</returns>
    Task<Finish?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se un codice finitura esiste già.
    /// </summary>
    /// <param name="code">Il codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per l'aggiornamento).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>true</c> se il codice esiste.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge una nuova finitura.
    /// </summary>
    /// <param name="finish">La finitura da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(Finish finish, CancellationToken ct);

    /// <summary>
    /// Rimuove una finitura dal contesto.
    /// </summary>
    /// <param name="finish">La finitura da rimuovere.</param>
    void Remove(Finish finish);

    /// <summary>
    /// Salva le modifiche al database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
