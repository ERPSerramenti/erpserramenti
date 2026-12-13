namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Custodia sicura delle chiavi API (es. portachiavi di sistema).
/// </summary>
public interface ISecretStore
{
    /// <summary>
    /// Recupera il valore segreto associato alla chiave specificata.
    /// </summary>
    /// <param name="key">Chiave del segreto.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il valore segreto, o <c>null</c> se non presente.</returns>
    Task<string?> GetAsync(string key, CancellationToken ct);

    /// <summary>
    /// Imposta il valore segreto per la chiave specificata.
    /// </summary>
    /// <param name="key">Chiave del segreto.</param>
    /// <param name="value">Valore da salvare.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task SetAsync(string key, string value, CancellationToken ct);

    /// <summary>
    /// Elimina il segreto associato alla chiave specificata.
    /// </summary>
    /// <param name="key">Chiave del segreto.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task DeleteAsync(string key, CancellationToken ct);
}
