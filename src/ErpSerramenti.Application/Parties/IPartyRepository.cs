using ErpSerramenti.Domain.Parties;

namespace ErpSerramenti.Application.Parties;

/// <summary>
/// Contratto del repository per la persistenza dei soggetti anagrafici.
/// </summary>
public interface IPartyRepository
{
    /// <summary>
    /// Cerca i soggetti per testo, ruolo e stato di attività, ordinati per nome.
    /// </summary>
    /// <param name="text">Testo di ricerca (vuoto o null per nessun filtro).</param>
    /// <param name="role">Filtro per ruolo.</param>
    /// <param name="includeInactive">Se includere anche i soggetti disattivi.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei soggetti trovati.</returns>
    Task<IReadOnlyList<Party>> SearchAsync(string? text, PartyRoleFilter role, bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera un soggetto per identificativo, includendo indirizzi e contatti.
    /// </summary>
    /// <param name="id">Identificativo del soggetto.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il soggetto trovato oppure null.</returns>
    Task<Party?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se un codice è già in uso, escludendo eventualmente un identificativo.
    /// </summary>
    /// <param name="code">Codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere dal controllo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>True se il codice esiste già.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge un nuovo soggetto al repository.
    /// </summary>
    /// <param name="party">Il soggetto da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(Party party, CancellationToken ct);

    /// <summary>
    /// Rimuove un soggetto dal repository.
    /// </summary>
    /// <param name="party">Il soggetto da rimuovere.</param>
    void Remove(Party party);

    /// <summary>
    /// Salva le modifiche pendenti.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
