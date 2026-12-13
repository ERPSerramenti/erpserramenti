using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Infrastructure.Persistence;

namespace ErpSerramenti.Infrastructure.Assistant;

/// <summary>
/// Store di segreti per Windows che utilizza DPAPI (ProtectedData) per cifrare i valori.
/// I file vengono salvati in modo cifrato nella cartella secrets.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiSecretStore : ISecretStore
{
    private static readonly byte[] s_entropy = Encoding.UTF8.GetBytes("ErpSerramenti");

    private static string SecretsFolder => Path.Combine(DatabaseSetup.SettingsFolder, "secrets");

    /// <summary>
    /// Recupera e decifra un segreto dal file binario protetto con DPAPI.
    /// </summary>
    /// <param name="key">La chiave del segreto (deve contenere solo caratteri [a-z0-9-]).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il valore decifrato oppure <c>null</c> se il file non esiste o la decifratura fallisce.</returns>
    public Task<string?> GetAsync(string key, CancellationToken ct)
    {
        ValidateKey(key);
        var filePath = Path.Combine(SecretsFolder, key + ".bin");

        if (!File.Exists(filePath))
        {
            return Task.FromResult<string?>(null);
        }

        try
        {
            var encrypted = File.ReadAllBytes(filePath);
            var decrypted = ProtectedData.Unprotect(encrypted, s_entropy, DataProtectionScope.CurrentUser);
            return Task.FromResult<string?>(Encoding.UTF8.GetString(decrypted));
        }
        catch (CryptographicException)
        {
            return Task.FromResult<string?>(null);
        }
    }

    /// <summary>
    /// Salva un segreto cifrandolo con DPAPI e scrivendolo su file binario.
    /// </summary>
    /// <param name="key">La chiave del segreto (deve contenere solo caratteri [a-z0-9-]).</param>
    /// <param name="value">Il valore da cifrare e salvare.</param>
    /// <param name="ct">Token di annullamento.</param>
    public Task SetAsync(string key, string value, CancellationToken ct)
    {
        ValidateKey(key);
        Directory.CreateDirectory(SecretsFolder);

        var filePath = Path.Combine(SecretsFolder, key + ".bin");
        var plainBytes = Encoding.UTF8.GetBytes(value);
        var encrypted = ProtectedData.Protect(plainBytes, s_entropy, DataProtectionScope.CurrentUser);

        File.WriteAllBytes(filePath, encrypted);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Elimina il file del segreto se esiste.
    /// </summary>
    /// <param name="key">La chiave del segreto da eliminare (deve contenere solo caratteri [a-z0-9-]).</param>
    /// <param name="ct">Token di annullamento.</param>
    public Task DeleteAsync(string key, CancellationToken ct)
    {
        ValidateKey(key);
        var filePath = Path.Combine(SecretsFolder, key + ".bin");

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    private static void ValidateKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Any(c => !('a' <= c && c <= 'z') && !('0' <= c && c <= '9') && c != '-'))
        {
            throw new ArgumentException($"La chiave '{key}' contiene caratteri non validi. Sono ammessi solo [a-z0-9-].", nameof(key));
        }
    }
}
