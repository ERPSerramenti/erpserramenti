namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Analisi costi di un pezzo: costo totale, prezzo netto unitario se noto,
/// margine unitario e margine percentuale se il prezzo è noto, elenco dei costi mancanti.
/// </summary>
public sealed record CostAnalysis(
    IReadOnlyList<CostAnalysisGroup> Groups,
    decimal TotalCost,
    decimal? NetUnitPrice,
    decimal? Margin,
    decimal? MarginPercent,
    IReadOnlyList<string> MissingCosts);
