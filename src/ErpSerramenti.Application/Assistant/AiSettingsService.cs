using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Servizio di gestione delle impostazioni AI, chiavi API e test di connessione.
/// </summary>
/// <param name="store">Persistenza delle impostazioni.</param>
/// <param name="secrets">Custodia sicura delle chiavi API.</param>
/// <param name="factory">Factory per la creazione di client chat.</param>
public sealed class AiSettingsService(IAiSettingsStore store, ISecretStore secrets, IAiChatClientFactory factory)
{
    /// <summary>
    /// Restituisce il nome della chiave API per il provider specificato.
    /// </summary>
    /// <param name="provider">Il provider AI.</param>
    /// <returns>Il nome della chiave API.</returns>
    public static string ApiKeyName(AiProviderKind provider) => provider switch
    {
        AiProviderKind.OpenAi => "openai-api-key",
        AiProviderKind.Anthropic => "anthropic-api-key",
        AiProviderKind.Local => "local-api-key",
        _ => throw new ArgumentOutOfRangeException(nameof(provider))
    };

    /// <summary>
    /// Indica se il provider richiede una chiave API.
    /// </summary>
    /// <param name="provider">Il provider AI.</param>
    /// <returns><c>true</c> se la chiave API è obbligatoria.</returns>
    internal static bool RequiresApiKey(AiProviderKind provider) =>
        provider is AiProviderKind.OpenAi or AiProviderKind.Anthropic;

    /// <summary>
    /// Carica le impostazioni AI persistite.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le impostazioni caricate.</returns>
    public Task<AiSettings> LoadAsync(CancellationToken ct) => store.LoadAsync(ct);

    /// <summary>
    /// Verifica se è presente una chiave API salvata per il provider specificato.
    /// </summary>
    /// <param name="provider">Il provider AI.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>true</c> se la chiave è presente e non vuota.</returns>
    public async Task<bool> HasApiKeyAsync(AiProviderKind provider, CancellationToken ct)
    {
        var key = await secrets.GetAsync(ApiKeyName(provider), ct);
        return !string.IsNullOrWhiteSpace(key);
    }

    /// <summary>
    /// Valida e salva le impostazioni AI, aggiornando le chiavi API fornite.
    /// </summary>
    /// <param name="settings">Le impostazioni da salvare.</param>
    /// <param name="newApiKeys">Nuove chiavi API per provider; <c>null</c> per invariata, stringa vuota per eliminare.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="ArgumentException">Se le impostazioni non sono valide.</exception>
    public async Task SaveAsync(AiSettings settings, IReadOnlyDictionary<AiProviderKind, string?> newApiKeys, CancellationToken ct)
    {
        if (!Uri.TryCreate(settings.LocalEndpoint, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("L'endpoint locale deve essere un URI assoluto con protocollo http o https.");
        }

        if (string.IsNullOrWhiteSpace(settings.LocalModel))
            throw new ArgumentException("Il modello locale non può essere vuoto.");

        if (string.IsNullOrWhiteSpace(settings.OpenAiModel))
            throw new ArgumentException("Il modello OpenAI non può essere vuoto.");

        if (string.IsNullOrWhiteSpace(settings.AnthropicModel))
            throw new ArgumentException("Il modello Anthropic non può essere vuoto.");

        await store.SaveAsync(settings, ct);

        foreach (var (provider, value) in newApiKeys)
        {
            if (value is null)
                continue;

            if (string.IsNullOrWhiteSpace(value))
                await secrets.DeleteAsync(ApiKeyName(provider), ct);
            else
                await secrets.SetAsync(ApiKeyName(provider), value.Trim(), ct);
        }
    }

    /// <summary>
    /// Crea un client chat per il provider selezionato nelle impostazioni correnti.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Un'istanza di <see cref="IChatClient"/>.</returns>
    /// <exception cref="InvalidOperationException">Se manca la chiave API richiesta.</exception>
    public async Task<IChatClient> CreateClientAsync(CancellationToken ct)
    {
        var settings = await store.LoadAsync(ct);
        var provider = settings.Provider;
        var apiKey = await secrets.GetAsync(ApiKeyName(provider), ct);

        if (RequiresApiKey(provider) && string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                $"Manca la chiave API per {DisplayName(provider)}. Inseriscila nelle impostazioni dell'assistente.");
        }

        return factory.Create(provider, settings, apiKey);
    }

    /// <summary>
    /// Testa la connessione a un provider AI inviando un prompt di verifica.
    /// </summary>
    /// <param name="provider">Il provider AI da testare.</param>
    /// <param name="settings">Le impostazioni AI da utilizzare.</param>
    /// <param name="apiKey">Chiave API opzionale; se vuota viene usata quella salvata.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il risultato del test di connessione.</returns>
    public async Task<AiConnectionTestResult> TestAsync(
        AiProviderKind provider,
        AiSettings settings,
        string? apiKey,
        CancellationToken ct)
    {
        var effectiveKey = string.IsNullOrWhiteSpace(apiKey)
            ? await secrets.GetAsync(ApiKeyName(provider), ct)
            : apiKey;

        if (RequiresApiKey(provider) && string.IsNullOrWhiteSpace(effectiveKey))
        {
            return new AiConnectionTestResult(false,
                $"Manca la chiave API per {DisplayName(provider)}. Inseriscila nelle impostazioni dell'assistente.");
        }

        try
        {
            using var client = factory.Create(provider, settings, effectiveKey);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(60));

            await client.GetResponseAsync("Rispondi solo con la parola OK.", null, timeoutCts.Token);

            var modelName = settings.ModelFor(provider);
            return new AiConnectionTestResult(true,
                $"Collegamento riuscito con {DisplayName(provider)} ({modelName}).");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new AiConnectionTestResult(false,
                "Collegamento non riuscito: timeout scaduto dopo 60 secondi.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return new AiConnectionTestResult(false,
                "Collegamento non riuscito. " + AiErrorMessages.Describe(ex, provider, settings));
        }
    }

    private static string DisplayName(AiProviderKind provider) => provider switch
    {
        AiProviderKind.Local => "AI locale",
        AiProviderKind.OpenAi => "ChatGPT",
        AiProviderKind.Anthropic => "Claude",
        _ => throw new ArgumentOutOfRangeException(nameof(provider))
    };
}
