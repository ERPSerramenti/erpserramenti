using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Profiles;

/// <summary>
/// Repository per l'accesso ai profili.
/// </summary>
public interface IProfileRepository
{
    /// <summary>
    /// Elenca i profili di un sistema, ordinati per codice.
    /// </summary>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="includeInactive">Se includere anche i profili disattivi.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei profili.</returns>
    Task<IReadOnlyList<Profile>> ListBySystemAsync(int systemId, bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera un profilo per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del profilo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il profilo trovato, oppure <c>null</c>.</returns>
    Task<Profile?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se il codice del profilo esiste nel sistema indicato.
    /// </summary>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="code">Codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per aggiornamenti).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>true</c> se il codice esiste già.</returns>
    Task<bool> CodeExistsAsync(int systemId, string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge un nuovo profilo.
    /// </summary>
    /// <param name="profile">Il profilo da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(Profile profile, CancellationToken ct);

    /// <summary>
    /// Rimuove un profilo.
    /// </summary>
    /// <param name="profile">Il profilo da rimuovere.</param>
    void Remove(Profile profile);

    /// <summary>
    /// Salva le modifiche sul database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
