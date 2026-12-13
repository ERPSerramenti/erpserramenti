using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Repository per l'accesso ai dati delle impostazioni dei costi.
/// </summary>
public interface ICostSettingsRepository
{
    /// <summary>
    /// Restituisce la prima riga di impostazioni dei costi, ordinata per Id, oppure null se non presente.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le impostazioni dei costi o null.</returns>
    Task<CostSettings?> GetAsync(CancellationToken ct);

    /// <summary>
    /// Aggiunge nuove impostazioni dei costi al contesto.
    /// </summary>
    /// <param name="settings">Le impostazioni da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(CostSettings settings, CancellationToken ct);

    /// <summary>
    /// Salva le modifiche pendenti sul database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
