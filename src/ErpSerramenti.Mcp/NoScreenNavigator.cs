using ErpSerramenti.Application.Assistant;

namespace ErpSerramenti.Mcp;

/// <summary>
/// Implementazione di <see cref="IAssistantNavigator"/> che non esegue alcuna navigazione.
/// Nel server MCP non esistono schermate, quindi tutte le operazioni restituiscono <c>false</c>.
/// </summary>
internal sealed class NoScreenNavigator : IAssistantNavigator
{
    /// <summary>
    /// Non apre nessuna schermata; restituisce sempre <c>false</c>.
    /// </summary>
    /// <param name="screenKey">Chiave della schermata da aprire (ignorata).</param>
    /// <returns>Sempre <c>false</c>.</returns>
    public bool Open(string screenKey) => false;
}
