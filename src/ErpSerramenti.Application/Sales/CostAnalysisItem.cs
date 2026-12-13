namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Riga di costo di un materiale: descrizione, quantità, unità leggibile, costo unitario e totale.
/// </summary>
public sealed record CostAnalysisItem(string Description, decimal Quantity, string Unit, decimal UnitAmount, decimal Total);
