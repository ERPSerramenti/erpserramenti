using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Calc.Costing;

/// <summary>
/// Costo unitario di un materiale con unità di misura e quantità minima.
/// </summary>
public sealed record UnitCost(CostUnit Unit, decimal Amount, decimal MinimumQuantity);
