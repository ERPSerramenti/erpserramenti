namespace ErpSerramenti.Application.Sales;

/// <summary>Riga di dettaglio per la stampa del preventivo (etichetta – valore).</summary>
public sealed record PrintDetailRow(string Label, string Value);

/// <summary>Riga di materiale per la stampa del preventivo.</summary>
public sealed record PrintMaterialRow(string Kind, string Code, string Description, string Quantity, string Measure);

/// <summary>Dati completi di una posizione per la stampa del preventivo.</summary>
public sealed record PositionPrintDetail(
    int LineId,
    ErpSerramenti.Calc.Bom.WindowGeometry Geometry,
    decimal SashFaceMm,
    decimal? HandleHeightMm,
    IReadOnlyList<PrintDetailRow> Details,
    IReadOnlyList<PrintMaterialRow> Materials,
    decimal MaterialCost);
