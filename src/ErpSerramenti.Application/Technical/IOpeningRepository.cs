using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Repository per l'accesso ai dati delle aperture.
/// </summary>
public interface IOpeningRepository
{
    /// <summary>
    /// Elenca le aperture ordinate per categoria e codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche le aperture disattivate.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle aperture.</returns>
    Task<IReadOnlyList<Opening>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Ottiene un'apertura per identificativo.
    /// </summary>
    /// <param name="id">Identificativo dell'apertura.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'apertura, o null se non trovata.</returns>
    Task<Opening?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Ottiene più aperture per identificativi.
    /// </summary>
    /// <param name="ids">Identificativi delle aperture.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle aperture trovate.</returns>
    Task<IReadOnlyList<Opening>> GetManyAsync(IEnumerable<int> ids, CancellationToken ct);

    /// <summary>
    /// Verifica se un codice è già in uso da un'altra apertura.
    /// </summary>
    /// <param name="code">Codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per aggiornamento).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>true se il codice esiste già.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge una nuova apertura.
    /// </summary>
    /// <param name="opening">L'apertura da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(Opening opening, CancellationToken ct);

    /// <summary>
    /// Rimuove un'apertura.
    /// </summary>
    /// <param name="opening">L'apertura da rimuovere.</param>
    void Remove(Opening opening);

    /// <summary>
    /// Salva le modifiche sul database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
