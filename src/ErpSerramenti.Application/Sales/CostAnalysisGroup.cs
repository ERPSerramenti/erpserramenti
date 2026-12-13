namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Gruppo di righe di costo per una categoria (es. Profili, Vetri, Ferramenta).
/// </summary>
public sealed record CostAnalysisGroup(string Name, IReadOnlyList<CostAnalysisItem> Items, decimal Total);
