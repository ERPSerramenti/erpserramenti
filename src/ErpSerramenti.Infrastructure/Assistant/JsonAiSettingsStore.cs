using System.Text.Json;
using System.Text.Json.Serialization;
using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Infrastructure.Persistence;

namespace ErpSerramenti.Infrastructure.Assistant;

/// <summary>
/// Store JSON per le impostazioni AI, con salvataggio atomico tramite file temporaneo.
/// </summary>
public sealed class JsonAiSettingsStore(string? path = null) : IAiSettingsStore
{
    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path = path ?? Path.Combine(DatabaseSetup.SettingsFolder, "ai.json");

    /// <summary>
    /// Carica le impostazioni AI dal file JSON.
    /// Se il file non esiste o non è leggibile/valido restituisce <see cref="AiSettings.Default"/>.
    /// </summary>
    public async Task<AiSettings> LoadAsync(CancellationToken ct)
    {
        try
        {
            if (!File.Exists(_path))
            {
                return AiSettings.Default;
            }

            await using var stream = File.OpenRead(_path);
            var settings = await JsonSerializer.DeserializeAsync<AiSettings>(stream, s_jsonOptions, ct);
            return settings ?? AiSettings.Default;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return AiSettings.Default;
        }
    }

    /// <summary>
    /// Salva le impostazioni AI su file JSON in modo atomico (scrittura su .tmp poi move con overwrite).
    /// </summary>
    public async Task SaveAsync(AiSettings settings, CancellationToken ct)
    {
        var directory = Path.GetDirectoryName(_path);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        var tmpPath = _path + ".tmp";

        await using (var stream = File.Create(tmpPath))
        {
            await JsonSerializer.SerializeAsync(stream, settings, s_jsonOptions, ct);
        }

        File.Move(tmpPath, _path, overwrite: true);
    }
}
