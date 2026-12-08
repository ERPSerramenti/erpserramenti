using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Calc.Costing;

/// <summary>
/// Riga di costo materiale con quantità, unità e totale.
/// </summary>
public sealed record CostLine(
    string Kind,
    int ItemId,
    string Description,
    decimal Quantity,
    CostUnit Unit,
    decimal UnitAmount,
    decimal Total);
