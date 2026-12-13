namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Impostazioni di configurazione per i provider AI.
/// </summary>
public sealed record AiSettings
{
    /// <summary>Provider AI selezionato.</summary>
    public AiProviderKind Provider { get; init; } = AiProviderKind.Local;

    /// <summary>Endpoint del server locale compatibile OpenAI.</summary>
    public string LocalEndpoint { get; init; } = "http://127.0.0.1:8089/v1";

    /// <summary>Nome del modello locale.</summary>
    public string LocalModel { get; init; } = "qwen4";

    /// <summary>Nome del modello OpenAI.</summary>
    public string OpenAiModel { get; init; } = "gpt-5.6-terra";

    /// <summary>Nome del modello Anthropic.</summary>
    public string AnthropicModel { get; init; } = "claude-sonnet-5-5";

    /// <summary>Istanza predefinita delle impostazioni.</summary>
    public static AiSettings Default { get; } = new();

    /// <summary>
    /// Restituisce il nome del modello per il provider specificato.
    /// </summary>
    /// <param name="provider">Il provider AI.</param>
    /// <returns>Il nome del modello corrispondente.</returns>
    public string ModelFor(AiProviderKind provider) => provider switch
    {
        AiProviderKind.Local => LocalModel,
        AiProviderKind.OpenAi => OpenAiModel,
        AiProviderKind.Anthropic => AnthropicModel,
        _ => throw new ArgumentOutOfRangeException(nameof(provider))
    };
}
