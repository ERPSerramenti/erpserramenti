namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Persistenza delle impostazioni AI.
/// </summary>
public interface IAiSettingsStore
{
    /// <summary>
    /// Carica le impostazioni AI persistite.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le impostazioni caricate.</returns>
    Task<AiSettings> LoadAsync(CancellationToken ct);

    /// <summary>
    /// Salva le impostazioni AI.
    /// </summary>
    /// <param name="settings">Le impostazioni da salvare.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveAsync(AiSettings settings, CancellationToken ct);
}
