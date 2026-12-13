using ErpSerramenti.Application.Assistant;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Infrastructure.Assistant;

/// <summary>
/// Factory per la creazione di client di chat AI in base al provider configurato.
/// Supporta provider Local (OpenAI-compatible), OpenAI e Anthropic.
/// </summary>
public sealed class AiChatClientFactory : IAiChatClientFactory
{
    /// <summary>
    /// Crea un'istanza di <see cref="IChatClient"/> per il provider specificato.
    /// </summary>
    /// <param name="provider">Il tipo di provider AI da utilizzare.</param>
    /// <param name="settings">Le impostazioni AI contenenti endpoint e modelli configurati.</param>
    /// <param name="apiKey">La chiave API per il provider (null per provider locali).</param>
    /// <returns>Un'istanza di <see cref="IChatClient"/> pronta all'uso.</returns>
    /// <exception cref="InvalidOperationException">Se la chiave API è mancante per OpenAI o Anthropic.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Se il provider non è riconosciuto.</exception>
    public IChatClient Create(AiProviderKind provider, AiSettings settings, string? apiKey)
    {
        return provider switch
        {
            AiProviderKind.Local => new OpenAI.OpenAIClient(
                new System.ClientModel.ApiKeyCredential(string.IsNullOrWhiteSpace(apiKey) ? "local" : apiKey),
                new OpenAI.OpenAIClientOptions
                {
                    Endpoint = new Uri(settings.LocalEndpoint),
                    NetworkTimeout = TimeSpan.FromMinutes(5)
                }).GetChatClient(settings.LocalModel).AsIChatClient(),

            AiProviderKind.OpenAi => string.IsNullOrWhiteSpace(apiKey)
                ? throw new InvalidOperationException("Chiave API mancante.")
                : new OpenAI.OpenAIClient(new System.ClientModel.ApiKeyCredential(apiKey))
                    .GetChatClient(settings.OpenAiModel).AsIChatClient(),

            AiProviderKind.Anthropic => string.IsNullOrWhiteSpace(apiKey)
                ? throw new InvalidOperationException("Chiave API mancante.")
                : new Anthropic.AnthropicClient { ApiKey = apiKey }.AsIChatClient(settings.AnthropicModel, 4096),

            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, $"Provider sconosciuto: {provider}")
        };
    }
}
