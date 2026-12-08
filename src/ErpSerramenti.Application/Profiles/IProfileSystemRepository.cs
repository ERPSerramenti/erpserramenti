using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Profiles;

/// <summary>
/// Repository per l'accesso ai sistemi di profilati.
/// </summary>
public interface IProfileSystemRepository
{
    /// <summary>
    /// Elenca i sistemi di profilati, ordinati per nome.
    /// </summary>
    /// <param name="manufacturerId">Filtro opzionale per produttore.</param>
    /// <param name="includeInactive">Se includere anche i sistemi disattivi.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei sistemi.</returns>
    Task<IReadOnlyList<ProfileSystem>> ListAsync(int? manufacturerId, bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera un sistema di profilati per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del sistema.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il sistema trovato, oppure <c>null</c>.</returns>
    Task<ProfileSystem?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se il nome del sistema esiste per il produttore indicato.
    /// </summary>
    /// <param name="manufacturerId">Identificativo del produttore.</param>
    /// <param name="name">Nome da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per aggiornamenti).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>true</c> se il nome esiste già.</returns>
    Task<bool> NameExistsAsync(int manufacturerId, string name, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge un nuovo sistema di profilati.
    /// </summary>
    /// <param name="system">Il sistema da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(ProfileSystem system, CancellationToken ct);

    /// <summary>
    /// Rimuove un sistema di profilati.
    /// </summary>
    /// <param name="system">Il sistema da rimuovere.</param>
    void Remove(ProfileSystem system);

    /// <summary>
    /// Salva le modifiche sul database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
