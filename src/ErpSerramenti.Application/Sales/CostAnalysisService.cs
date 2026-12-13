using ErpSerramenti.Application.Positions;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio di analisi costi per una posizione di serramento.
/// </summary>
public sealed class CostAnalysisService(PositionCalculationService calculation)
{
    /// <summary>
    /// Esegue il calcolo e restituisce l'analisi costi per la configurazione indicata.
    /// </summary>
    /// <param name="configuration">Configurazione della posizione.</param>
    /// <param name="date">Data di riferimento per il calcolo.</param>
    /// <param name="netUnitPrice">Prezzo netto unitario di vendita, opzionale.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'analisi costi completa.</returns>
    public async Task<CostAnalysis> AnalyzeAsync(
        PositionConfiguration configuration,
        DateOnly date,
        decimal? netUnitPrice,
        CancellationToken ct)
    {
        var request = configuration.ToRequest(date);
        var calc = await calculation.CalculateAsync(request, ct);
        return CostAnalysisBuilder.Build(calc.CostLines, calc.Warnings, netUnitPrice);
    }
}
