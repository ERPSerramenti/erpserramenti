using System.Text;
using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Infrastructure.Persistence;

namespace ErpSerramenti.Infrastructure.Assistant;

/// <summary>
/// Store di segreti su file in chiaro per Linux e altri sistemi non-Windows.
/// ATTENZIONE: questo approccio è meno sicuro rispetto all'uso del portachiavi di sistema
/// (es. MacKeychainSecretStore) perché i segreti sono salvati in testo semplice sul disco.
/// I file e le cartelle vengono creati con permessi ristretti all'utente corrente.
/// </summary>
public sealed class FileSecretStore : ISecretStore
{
    private static string SecretsFolder => Path.Combine(DatabaseSetup.SettingsFolder, "secrets");

    /// <summary>
    /// Recupera un segreto da file in chiaro.
    /// </summary>
    /// <param name="key">La chiave del segreto (deve contenere solo caratteri [a-z0-9-]).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il valore del segreto oppure <c>null</c> se il file non esiste.</returns>
    public Task<string?> GetAsync(string key, CancellationToken ct)
    {
        ValidateKey(key);
        var filePath = Path.Combine(SecretsFolder, key + ".txt");

        if (!File.Exists(filePath))
        {
            return Task.FromResult<string?>(null);
        }

        var value = File.ReadAllText(filePath);
        return Task.FromResult<string?>(value);
    }

    /// <summary>
    /// Salva un segreto su file in chiaro con permessi ristretti all'utente corrente.
    /// </summary>
    /// <param name="key">La chiave del segreto (deve contenere solo caratteri [a-z0-9-]).</param>
    /// <param name="value">Il valore da salvare.</param>
    /// <param name="ct">Token di annullamento.</param>
    public Task SetAsync(string key, string value, CancellationToken ct)
    {
        ValidateKey(key);
        Directory.CreateDirectory(SecretsFolder);

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.SetUnixFileMode(SecretsFolder,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var filePath = Path.Combine(SecretsFolder, key + ".txt");
        File.WriteAllText(filePath, value);

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.SetUnixFileMode(filePath,
                UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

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
        var filePath = Path.Combine(SecretsFolder, key + ".txt");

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
