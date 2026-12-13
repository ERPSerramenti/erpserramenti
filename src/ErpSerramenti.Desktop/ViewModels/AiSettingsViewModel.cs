using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Assistant;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la configurazione dell'assistente AI.
/// </summary>
public partial class AiSettingsViewModel(AiSettingsService service) : ViewModelBase, ILoadablePage
{
    /// <summary>
    /// Indica se il provider locale è selezionato.
    /// </summary>
    [ObservableProperty]
    public partial bool IsLocal { get; set; }

    /// <summary>
    /// Indica se il provider OpenAI è selezionato.
    /// </summary>
    [ObservableProperty]
    public partial bool IsOpenAi { get; set; }

    /// <summary>
    /// Indica se il provider Anthropic è selezionato.
    /// </summary>
    [ObservableProperty]
    public partial bool IsAnthropic { get; set; }

    /// <summary>
    /// Indirizzo del server locale.
    /// </summary>
    [ObservableProperty]
    public partial string LocalEndpoint { get; set; } = string.Empty;

    /// <summary>
    /// Modello locale.
    /// </summary>
    [ObservableProperty]
    public partial string LocalModel { get; set; } = string.Empty;

    /// <summary>
    /// Modello OpenAI.
    /// </summary>
    [ObservableProperty]
    public partial string OpenAiModel { get; set; } = string.Empty;

    /// <summary>
    /// Modello Anthropic.
    /// </summary>
    [ObservableProperty]
    public partial string AnthropicModel { get; set; } = string.Empty;

    /// <summary>
    /// Chiave API locale (nuova, vuota = invariata).
    /// </summary>
    [ObservableProperty]
    public partial string LocalApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Chiave API OpenAI (nuova, vuota = invariata).
    /// </summary>
    [ObservableProperty]
    public partial string OpenAiApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Chiave API Anthropic (nuova, vuota = invariata).
    /// </summary>
    [ObservableProperty]
    public partial string AnthropicApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Indica se è presente una chiave API OpenAI salvata.
    /// </summary>
    [ObservableProperty]
    public partial bool HasOpenAiKey { get; set; }

    /// <summary>
    /// Indica se è presente una chiave API Anthropic salvata.
    /// </summary>
    [ObservableProperty]
    public partial bool HasAnthropicKey { get; set; }

    /// <summary>
    /// Messaggio di stato da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    /// <summary>
    /// Indica se l'ultima operazione è stata un successo.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSuccess { get; set; }

    /// <summary>
    /// Indica se un'operazione è in corso.
    /// </summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    private AiProviderKind SelectedProvider => IsOpenAi
        ? AiProviderKind.OpenAi
        : IsAnthropic
            ? AiProviderKind.Anthropic
            : AiProviderKind.Local;

    private AiSettings BuildSettings() => new()
    {
        Provider = SelectedProvider,
        LocalEndpoint = LocalEndpoint.Trim(),
        LocalModel = LocalModel.Trim(),
        OpenAiModel = OpenAiModel.Trim(),
        AnthropicModel = AnthropicModel.Trim(),
    };

    /// <summary>
    /// Comando per caricare le impostazioni correnti.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var settings = await service.LoadAsync(ct);
            IsLocal = settings.Provider == AiProviderKind.Local;
            IsOpenAi = settings.Provider == AiProviderKind.OpenAi;
            IsAnthropic = settings.Provider == AiProviderKind.Anthropic;
            LocalEndpoint = settings.LocalEndpoint;
            LocalModel = settings.LocalModel;
            OpenAiModel = settings.OpenAiModel;
            AnthropicModel = settings.AnthropicModel;
            HasOpenAiKey = await service.HasApiKeyAsync(AiProviderKind.OpenAi, ct);
            HasAnthropicKey = await service.HasApiKeyAsync(AiProviderKind.Anthropic, ct);
            LocalApiKey = string.Empty;
            OpenAiApiKey = string.Empty;
            AnthropicApiKey = string.Empty;
            StatusMessage = null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Comando per salvare le impostazioni e le eventuali nuove chiavi API.
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var settings = BuildSettings();
            var keys = new Dictionary<AiProviderKind, string?>
            {
                [AiProviderKind.Local] = string.IsNullOrWhiteSpace(LocalApiKey) ? null : LocalApiKey.Trim(),
                [AiProviderKind.OpenAi] = string.IsNullOrWhiteSpace(OpenAiApiKey) ? null : OpenAiApiKey.Trim(),
                [AiProviderKind.Anthropic] = string.IsNullOrWhiteSpace(AnthropicApiKey) ? null : AnthropicApiKey.Trim(),
            };
            await service.SaveAsync(settings, keys, ct);
            LocalApiKey = string.Empty;
            OpenAiApiKey = string.Empty;
            AnthropicApiKey = string.Empty;
            HasOpenAiKey = await service.HasApiKeyAsync(AiProviderKind.OpenAi, ct);
            HasAnthropicKey = await service.HasApiKeyAsync(AiProviderKind.Anthropic, ct);
            StatusMessage = "Impostazioni salvate.";
            IsSuccess = true;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            IsSuccess = false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Comando per testare la connessione al provider selezionato.
    /// </summary>
    [RelayCommand]
    private async Task TestAsync(CancellationToken ct)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            StatusMessage = "Prova in corso…";
            var provider = SelectedProvider;
            var settings = BuildSettings();
            string? apiKey = provider switch
            {
                AiProviderKind.OpenAi => string.IsNullOrWhiteSpace(OpenAiApiKey) ? null : OpenAiApiKey.Trim(),
                AiProviderKind.Anthropic => string.IsNullOrWhiteSpace(AnthropicApiKey) ? null : AnthropicApiKey.Trim(),
                _ => string.IsNullOrWhiteSpace(LocalApiKey) ? null : LocalApiKey.Trim(),
            };
            var result = await service.TestAsync(provider, settings, apiKey, CancellationToken.None);
            StatusMessage = result.Message;
            IsSuccess = result.Success;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Comando per rimuovere la chiave API OpenAI salvata.
    /// </summary>
    [RelayCommand]
    private async Task RemoveOpenAiKeyAsync(CancellationToken ct)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var settings = BuildSettings();
            var keys = new Dictionary<AiProviderKind, string?>
            {
                [AiProviderKind.OpenAi] = "",
            };
            await service.SaveAsync(settings, keys, ct);
            HasOpenAiKey = await service.HasApiKeyAsync(AiProviderKind.OpenAi, ct);
            StatusMessage = "Chiave rimossa.";
            IsSuccess = true;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            IsSuccess = false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Comando per rimuovere la chiave API Anthropic salvata.
    /// </summary>
    [RelayCommand]
    private async Task RemoveAnthropicKeyAsync(CancellationToken ct)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var settings = BuildSettings();
            var keys = new Dictionary<AiProviderKind, string?>
            {
                [AiProviderKind.Anthropic] = "",
            };
            await service.SaveAsync(settings, keys, ct);
            HasAnthropicKey = await service.HasApiKeyAsync(AiProviderKind.Anthropic, ct);
            StatusMessage = "Chiave rimossa.";
            IsSuccess = true;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            IsSuccess = false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
