using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Repository per i vetri di catalogo.
/// </summary>
public interface IGlassRepository
{
    /// <summary>
    /// Elenca i vetri ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i vetri disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei vetri.</returns>
    Task<IReadOnlyList<Glass>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera un vetro per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del vetro.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il vetro trovato, oppure null.</returns>
    Task<Glass?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se un codice vetro è già in uso.
    /// </summary>
    /// <param name="code">Codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere (per l'aggiornamento).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>true se il codice esiste già.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge un nuovo vetro.
    /// </summary>
    /// <param name="glass">Il vetro da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(Glass glass, CancellationToken ct);

    /// <summary>
    /// Rimuove un vetro.
    /// </summary>
    /// <param name="glass">Il vetro da rimuovere.</param>
    void Remove(Glass glass);

    /// <summary>
    /// Salva le modifiche.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
