namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Tipo di provider AI disponibile per l'assistente.
/// </summary>
public enum AiProviderKind
{
    /// <summary>Server locale compatibile OpenAI (es. Qwen con llama.cpp, Ollama, LM Studio).</summary>
    Local,

    /// <summary>OpenAI (ChatGPT).</summary>
    OpenAi,

    /// <summary>Anthropic (Claude).</summary>
    Anthropic
}
