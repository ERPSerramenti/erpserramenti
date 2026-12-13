using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la pagina delle impostazioni di manodopera, spese generali e ricarico.
/// </summary>
public partial class CostSettingsViewModel : ViewModelBase
{
    private readonly CostSettingsService _service;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="CostSettingsViewModel"/>.
    /// </summary>
    /// <param name="service">Servizio per caricare e salvare le impostazioni dei costi.</param>
    public CostSettingsViewModel(CostSettingsService service)
    {
        _service = service;
    }

    /// <summary>Costo orario della manodopera in euro.</summary>
    [ObservableProperty]
    public partial decimal? LaborHourlyRate { get; set; }

    /// <summary>Minuti di manodopera per ogni serramento.</summary>
    [ObservableProperty]
    public partial decimal? LaborMinutesPerPiece { get; set; }

    /// <summary>Minuti di manodopera aggiuntivi per ogni anta.</summary>
    [ObservableProperty]
    public partial decimal? LaborMinutesPerSash { get; set; }

    /// <summary>Minuti di manodopera aggiuntivi per ogni metro quadrato.</summary>
    [ObservableProperty]
    public partial decimal? LaborMinutesPerSquareMeter { get; set; }

    /// <summary>Percentuale di spese generali.</summary>
    [ObservableProperty]
    public partial decimal? OverheadPercent { get; set; }

    /// <summary>Percentuale di ricarico sul costo.</summary>
    [ObservableProperty]
    public partial decimal? MarkupPercent { get; set; }

    /// <summary>Messaggio di errore da mostrare all'utente.</summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>Messaggio di stato da mostrare all'utente.</summary>
    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    /// <summary>
    /// Testo di esempio che mostra il calcolo della manodopera per una finestra 1200×1400 a 2 ante.
    /// </summary>
    public string ExampleText
    {
        get
        {
            int widthMm = 1200;
            int heightMm = 1400;
            int sashCount = 2;
            decimal perPiece = LaborMinutesPerPiece ?? 0m;
            decimal perSash = LaborMinutesPerSash ?? 0m;
            decimal perSqm = LaborMinutesPerSquareMeter ?? 0m;
            decimal areaSqm = (decimal)widthMm * heightMm / 1_000_000m;
            decimal minuti = perPiece + sashCount * perSash + areaSqm * perSqm;
            decimal hourlyRate = LaborHourlyRate ?? 0m;
            decimal costo = minuti / 60m * hourlyRate;
            decimal overhead = OverheadPercent ?? 0m;
            string overheadText = overhead > 0m
                ? $", più spese generali {overhead:0.##}% su materiali e manodopera"
                : "";
            return $"Esempio: finestra 1200 × 1400 a 2 ante = {minuti:0.#} minuti, manodopera {costo:N2} €{overheadText}.";
        }
    }

    /// <summary>
    /// Testo descrittivo del ricarico attualmente impostato.
    /// </summary>
    public string MarkupText
    {
        get
        {
            decimal markup = MarkupPercent ?? 0m;
            return markup > 0m
                ? $"Se una misura o una tipologia non è nel listino, il prezzo sarà costo × {1 + markup / 100m:0.###} (ricarico {markup:0.##}%)."
                : "Ricarico spento: se la misura non è nel listino il prezzo resta 0 e lo scrivi tu.";
        }
    }

    partial void OnLaborHourlyRateChanged(decimal? value) => OnPropertyChanged(nameof(ExampleText));
    partial void OnLaborMinutesPerPieceChanged(decimal? value) => OnPropertyChanged(nameof(ExampleText));
    partial void OnLaborMinutesPerSashChanged(decimal? value) => OnPropertyChanged(nameof(ExampleText));
    partial void OnLaborMinutesPerSquareMeterChanged(decimal? value) => OnPropertyChanged(nameof(ExampleText));
    partial void OnOverheadPercentChanged(decimal? value) => OnPropertyChanged(nameof(ExampleText));
    partial void OnMarkupPercentChanged(decimal? value)
    {
        OnPropertyChanged(nameof(ExampleText));
        OnPropertyChanged(nameof(MarkupText));
    }

    /// <summary>
    /// Carica le impostazioni dei costi dal servizio e riempie i campi.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            var settings = await _service.GetAsync(CancellationToken.None);
            LaborHourlyRate = settings.LaborHourlyRate;
            LaborMinutesPerPiece = settings.LaborMinutesPerPiece;
            LaborMinutesPerSash = settings.LaborMinutesPerSash;
            LaborMinutesPerSquareMeter = settings.LaborMinutesPerSquareMeter;
            OverheadPercent = settings.OverheadPercent;
            MarkupPercent = settings.MarkupPercent;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Salva le impostazioni dei costi correnti.
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            var input = new CostSettingsInput(
                LaborHourlyRate ?? 0m,
                LaborMinutesPerPiece ?? 0m,
                LaborMinutesPerSash ?? 0m,
                LaborMinutesPerSquareMeter ?? 0m,
                OverheadPercent ?? 0m,
                MarkupPercent ?? 0m);
            await _service.SaveAsync(input, CancellationToken.None);
            StatusMessage = "Impostazioni salvate: valgono per i prossimi calcoli. Per i preventivi già fatti usa \"Ricalcola prezzi\".";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
