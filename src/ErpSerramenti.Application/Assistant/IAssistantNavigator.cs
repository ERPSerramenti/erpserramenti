namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Interfaccia per aprire le schermate dell'applicazione.
/// </summary>
public interface IAssistantNavigator
{
    /// <summary>
    /// Apre la schermata identificata dalla chiave specificata.
    /// </summary>
    /// <param name="screenKey">Chiave della schermata da aprire.</param>
    /// <returns>true se la schermata è stata aperta, false se la chiave non esiste.</returns>
    bool Open(string screenKey);
}
