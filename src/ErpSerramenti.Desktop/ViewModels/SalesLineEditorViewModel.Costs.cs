using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;
public sealed partial class SalesLineEditorViewModel
{
    private CostAnalysisService? costAnalysis;
    private DateOnly costDate;

    /// <summary>
    /// Indica se il pannello dei costi è visibile.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowCosts { get; set; }

    /// <summary>
    /// Indica se il margine è visibile.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowMargin { get; set; }

    /// <summary>
    /// Risultato dell'analisi costi corrente.
    /// </summary>
    [ObservableProperty]
    public partial CostAnalysis? Analysis { get; set; }

    /// <summary>
    /// Messaggio di stato o di errore per il pannello costi.
    /// </summary>
    [ObservableProperty]
    public partial string? CostMessage { get; set; }

    /// <summary>
    /// Indica se è presente un'analisi costi.
    /// </summary>
    public bool HasAnalysis => Analysis is not null;

    /// <summary>
    /// Indica se mancano dei costi nell'analisi.
    /// </summary>
    public bool HasMissingCosts => Analysis?.MissingCosts.Count > 0;

    /// <summary>
    /// Testo che elenca i costi mancanti.
    /// </summary>
    public string MissingCostsText =>
        Analysis is not null && Analysis.MissingCosts.Count > 0
            ? "Costi mancanti: " + string.Join("; ", Analysis.MissingCosts.Select(m => m.Replace("Costo mancante: ", "").TrimEnd('.')))
            : string.Empty;

    /// <summary>
    /// Testo formattato del costo totale.
    /// </summary>
    public string TotalCostText =>
        Analysis is not null ? $"{Analysis.TotalCost:N2} €" : string.Empty;

    /// <summary>
    /// Testo formattato del margine.
    /// </summary>
    public string MarginText
    {
        get
        {
            if (Analysis is null || Analysis.Margin is null)
                return "Margine: salva la riga per calcolarlo";

            var text = $"Prezzo netto {Analysis.NetUnitPrice:N2} €  ·  margine {Analysis.Margin:N2} €";
            if (Analysis.MarginPercent is not null)
                text += $" ({Analysis.MarginPercent:N1}%)";
            return text;
        }
    }

    /// <summary>
    /// Configura il servizio di analisi costi e la data di riferimento.
    /// </summary>
    /// <param name="service">Servizio per l'analisi dei costi.</param>
    /// <param name="date">Data di riferimento per il calcolo.</param>
    /// <param name="showCosts">Se il pannello costi è visibile.</param>
    /// <param name="showMargin">Se il margine è visibile.</param>
    public void ConfigureCosts(CostAnalysisService service, DateOnly date, bool showCosts, bool showMargin)
    {
        costAnalysis = service;
        costDate = date;
        ShowCosts = showCosts && IsConfigured;
        ShowMargin = showMargin;
    }

    /// <summary>
    /// Notifica il cambiamento dell'analisi costi ai membri derivati.
    /// </summary>
    partial void OnAnalysisChanged(CostAnalysis? value)
    {
        OnPropertyChanged(nameof(HasAnalysis));
        OnPropertyChanged(nameof(HasMissingCosts));
        OnPropertyChanged(nameof(MissingCostsText));
        OnPropertyChanged(nameof(TotalCostText));
        OnPropertyChanged(nameof(MarginText));
    }

    /// <summary>
    /// Ricalcola l'analisi costi in base alla configurazione corrente.
    /// </summary>
    [RelayCommand]
    private async Task RefreshCostsAsync()
    {
        if (costAnalysis is null || !IsConfigured || !ShowCosts)
            return;

        var config = Editor.Build();
        if (config is null)
        {
            Analysis = null;
            CostMessage = "Completa la posizione per vedere i costi.";
            return;
        }

        try
        {
            CostMessage = null;
            Analysis = await costAnalysis.AnalyzeAsync(
                config, costDate, line?.NetUnitPrice, CancellationToken.None);
        }
        catch (DomainException ex)
        {
            Analysis = null;
            CostMessage = ex.Message;
        }
    }
}
