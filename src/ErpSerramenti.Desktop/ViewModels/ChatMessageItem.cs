namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Rappresenta un singolo messaggio nella conversazione dell'assistente.
/// </summary>
/// <param name="IsUser">Indica se il messaggio è dell'utente.</param>
/// <param name="Text">Contenuto testuale del messaggio.</param>
/// <param name="IsError">Indica se il messaggio rappresenta un errore.</param>
public sealed record ChatMessageItem(bool IsUser, string Text, bool IsError = false)
{
    /// <summary>
    /// Indica se il messaggio è dell'assistente (complementare a <see cref="IsUser"/>).
    /// </summary>
    public bool IsAssistant => !IsUser;
}
