namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Rappresenta il prezzo calcolato per una posizione.
/// </summary>
/// <param name="BasePrice">Prezzo base al metro quadro.</param>
/// <param name="Surcharges">Righe di supplemento applicate.</param>
/// <param name="Totale">Prezzo totale (base + supplementi).</param>
public record PositionPrice(decimal BasePrice, IReadOnlyList<PositionPriceLine> Surcharges, decimal Total);
