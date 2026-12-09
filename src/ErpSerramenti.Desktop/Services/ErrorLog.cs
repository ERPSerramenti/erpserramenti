namespace ErpSerramenti.Desktop.Services;

/// <summary>
/// Scrive le eccezioni non gestite su file di log in ApplicationData.
/// </summary>
public static class ErrorLog
{
    private static readonly object _lock = new();

    /// <summary>
    /// Cartella di destinazione dei file di log.
    /// </summary>
    public static string LogDirectory { get; } =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ErpSerramenti",
            "logs");

    /// <summary>
    /// Scrive l'eccezione nel file di log giornaliero. Non lancia mai eccezioni.
    /// </summary>
    /// <param name="ex">L'eccezione da registrare.</param>
    /// <param name="source">Origine dell'errore (es. "UI", "Task", "AppDomain").</param>
    /// <returns>Percorso del file di log, oppure stringa vuota se la scrittura è fallita.</returns>
    public static string Write(Exception ex, string source)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(LogDirectory);

                var fileName = $"errori-{DateTime.Now:yyyy-MM-dd}.log";
                var filePath = Path.Combine(LogDirectory, fileName);

                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                var line = $"[{timestamp}] [{source}]{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}";

                File.AppendAllText(filePath, line);

                return filePath;
            }
        }
        catch
        {
            return string.Empty;
        }
    }
}
