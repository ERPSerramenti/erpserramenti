namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la visualizzazione di messaggi di errore.
/// </summary>
public sealed class ErrorViewModel : ViewModelBase
{
    /// <summary>
    /// Il messaggio di errore da visualizzare.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="ErrorViewModel"/>.
    /// </summary>
    /// <param name="message">Il messaggio di errore.</param>
    public ErrorViewModel(string message)
    {
        Message = message ?? throw new ArgumentNullException(nameof(message));
    }
}
