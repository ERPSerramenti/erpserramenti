namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Rappresenta una singola riga di supplemento nel prezzo di una posizione.
/// </summary>
/// <param name="Description">Descrizione della riga.</param>
/// <param name="Amount">Importo del supplemento.</param>
public record PositionPriceLine(string Description, decimal Amount);
