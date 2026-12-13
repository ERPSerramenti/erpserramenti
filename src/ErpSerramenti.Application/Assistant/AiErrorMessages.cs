using System.Net.Http;
using System.Net.Sockets;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Fornisce messaggi di errore chiari e in italiano per i fallimenti di collegamento AI.
/// </summary>
public static class AiErrorMessages
{
    /// <summary>
    /// Descrive un errore di collegamento AI come messaggio comprensibile per l'utente finale.
    /// </summary>
    /// <param name="ex">L'eccezione originale che ha causato l'errore.</param>
    /// <param name="provider">Il provider AI interessato (locale, OpenAI o Anthropic).</param>
    /// <param name="settings">Le impostazioni AI correnti, usate per endpoint e nome del modello.</param>
    /// <returns>Un messaggio di errore in italiano pronto per essere mostrato all'utente.</returns>
    public static string Describe(Exception ex, AiProviderKind provider, AiSettings settings)
    {
        var exceptions = Chain(ex).ToList();

        foreach (var exception in exceptions)
        {
            if (exception is SocketException socketEx)
            {
                if (socketEx.SocketErrorCode is SocketError.ConnectionRefused
                    or SocketError.HostNotFound
                    or SocketError.NetworkUnreachable
                    or SocketError.TimedOut)
                {
                    return provider switch
                    {
                        AiProviderKind.Local =>
                            $"L'AI locale non risponde all'indirizzo {settings.LocalEndpoint}. Controlla che il server (Qwen con llama.cpp, Ollama o LM Studio) sia acceso e riprova.",
                        _ =>
                            $"{Name(provider)} non è raggiungibile. Controlla la connessione a internet e riprova."
                    };
                }
            }

            if (exception is HttpRequestException httpEx)
            {
                if (httpEx.HttpRequestError is HttpRequestError.ConnectionError
                    or HttpRequestError.NameResolutionError)
                {
                    return provider switch
                    {
                        AiProviderKind.Local =>
                            $"L'AI locale non risponde all'indirizzo {settings.LocalEndpoint}. Controlla che il server (Qwen con llama.cpp, Ollama o LM Studio) sia acceso e riprova.",
                        _ =>
                            $"{Name(provider)} non è raggiungibile. Controlla la connessione a internet e riprova."
                    };
                }
            }
        }

        foreach (var exception in exceptions)
        {
            var message = exception.Message;

            if (message.Contains("401", StringComparison.OrdinalIgnoreCase)
                || message.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase)
                || message.Contains("invalid x-api-key", StringComparison.OrdinalIgnoreCase)
                || message.Contains("Incorrect API key", StringComparison.OrdinalIgnoreCase))
            {
                return $"La chiave API di {Name(provider)} non è valida. Controllala nelle impostazioni dell'assistente.";
            }

            if (message.Contains("404", StringComparison.OrdinalIgnoreCase)
                && message.Contains("model", StringComparison.OrdinalIgnoreCase))
            {
                return $"Il modello \"{settings.ModelFor(provider)}\" non esiste per {Name(provider)}. Controlla il nome del modello nelle impostazioni.";
            }

            if (message.Contains("429", StringComparison.OrdinalIgnoreCase))
            {
                return $"{Name(provider)} ha ricevuto troppe richieste o il credito è finito. Riprova tra poco.";
            }
        }

        if (ex is TimeoutException or TaskCanceledException)
        {
            return $"{Name(provider)} non ha risposto in tempo. Riprova.";
        }

        return ex.Message;
    }

    private static IEnumerable<Exception> Chain(Exception ex)
    {
        if (ex is AggregateException aggregate)
        {
            yield return aggregate;
            foreach (var inner in aggregate.InnerExceptions)
            {
                foreach (var chained in Chain(inner))
                {
                    yield return chained;
                }
            }

            yield break;
        }

        for (Exception? current = ex; current is not null; current = current.InnerException)
        {
            yield return current;
        }
    }

    private static string Name(AiProviderKind provider) => provider switch
    {
        AiProviderKind.Local => "AI locale",
        AiProviderKind.OpenAi => "ChatGPT",
        AiProviderKind.Anthropic => "Claude",
        _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Provider AI non riconosciuto.")
    };
}
