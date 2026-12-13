using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Servizio applicativo per la gestione delle impostazioni dei costi.
/// </summary>
public sealed class CostSettingsService(ICostSettingsRepository repository)
{
    /// <summary>
    /// Recupera le impostazioni dei costi salvate, oppure restituisce un'istanza vuota non salvata se non presente.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le impostazioni dei costi.</returns>
    public async Task<CostSettings> GetAsync(CancellationToken ct)
    {
        var existing = await repository.GetAsync(ct);
        return existing ?? new CostSettings();
    }

    /// <summary>
    /// Salva le impostazioni dei costi: crea una nuova riga se non esiste, aggiorna quella esistente.
    /// </summary>
    /// <param name="input">I dati di input delle impostazioni.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le impostazioni salvate.</returns>
    public async Task<CostSettings> SaveAsync(CostSettingsInput input, CancellationToken ct)
    {
        var settings = await repository.GetAsync(ct);
        if (settings is null)
        {
            settings = new CostSettings();
            await repository.AddAsync(settings, ct);
        }

        settings.Update(
            input.LaborHourlyRate,
            input.LaborMinutesPerPiece,
            input.LaborMinutesPerSash,
            input.LaborMinutesPerSquareMeter,
            input.OverheadPercent,
            input.MarkupPercent);

        await repository.SaveChangesAsync(ct);

        return settings;
    }
}
