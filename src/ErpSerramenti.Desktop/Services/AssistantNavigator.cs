using ErpSerramenti.Application.Assistant;

namespace ErpSerramenti.Desktop.Services;

/// <summary>
/// Collega la funzione "apri schermata" dell'assistente al menu principale dell'app.
/// </summary>
public sealed class AssistantNavigator : IAssistantNavigator
{
    /// <summary>Gestore impostato dopo l'accesso: apre il modulo con la chiave indicata.</summary>
    public Func<string, bool>? Handler { get; set; }

    /// <inheritdoc />
    public bool Open(string screenKey) => Handler?.Invoke(screenKey) ?? false;
}
