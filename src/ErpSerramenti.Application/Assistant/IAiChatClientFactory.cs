using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Factory per la creazione di client chat AI.
/// </summary>
public interface IAiChatClientFactory
{
    /// <summary>
    /// Crea un'istanza di <see cref="IChatClient"/> per il provider specificato.
    /// </summary>
    /// <param name="provider">Il provider AI da utilizzare.</param>
    /// <param name="settings">Le impostazioni AI correnti.</param>
    /// <param name="apiKey">La chiave API, se richiesta.</param>
    /// <returns>Un'istanza di <see cref="IChatClient"/>.</returns>
    IChatClient Create(AiProviderKind provider, AiSettings settings, string? apiKey);
}
