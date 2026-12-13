using System.Text.Json;
using ErpSerramenti.Desktop.Models;

namespace ErpSerramenti.Desktop.Services;

/// <summary>
/// Persiste su file JSON la preferenza di visualizzazione degli importi per ogni utente.
/// </summary>
public sealed class AmountsViewStore(string? path = null)
{
    private static readonly string DefaultPath =
        Path.Combine(ErpSerramenti.Infrastructure.Persistence.DatabaseSetup.SettingsFolder, "vista-importi.json");

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private string FilePath => path ?? DefaultPath;

    /// <summary>
    /// Carica la preferenza di visualizzazione importi per l'utente specificato.
    /// </summary>
    /// <param name="userName">Nome dell'utente; se null o vuoto usa la chiave vuota.</param>
    /// <returns>Il valore salvato, oppure <see cref="AmountsView.Both"/> se non disponibile.</returns>
    public AmountsView Load(string? userName)
    {
        var dict = ReadDictionary();
        var key = (userName ?? string.Empty).ToLowerInvariant();

        if (dict.TryGetValue(key, out var value) && Enum.TryParse<AmountsView>(value, ignoreCase: true, out var result))
        {
            return result;
        }

        return AmountsView.Both;
    }

    /// <summary>
    /// Salva la preferenza di visualizzazione importi per l'utente specificato.
    /// </summary>
    /// <param name="userName">Nome dell'utente; se null o vuoto usa la chiave vuota.</param>
    /// <param name="view">La preferenza da salvare.</param>
    public void Save(string? userName, AmountsView view)
    {
        try
        {
            var dict = ReadDictionary();
            var key = (userName ?? string.Empty).ToLowerInvariant();
            dict[key] = view.ToString();

            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(dict, SerializerOptions));
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch (IOException)
        {
            // Preferenza non essenziale: si ignora in silenzio.
        }
        catch (UnauthorizedAccessException)
        {
            // Preferenza non essenziale: si ignora in silenzio.
        }
    }

    private Dictionary<string, string> ReadDictionary()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return [];
            }

            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
