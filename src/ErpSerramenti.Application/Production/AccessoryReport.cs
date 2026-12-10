using ErpSerramenti.Domain.Organization;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Production;

/// <summary>Riga della distinta accessori per una singola misura di accessorio.</summary>
/// <param name="Position">Posizione del serramento di origine.</param>
/// <param name="WidthMm">Larghezza della posizione in millimetri.</param>
/// <param name="HeightMm">Altezza della posizione in millimetri.</param>
/// <param name="DepthMm">Profondità dell'accessorio in millimetri (opzionale).</param>
/// <param name="Pieces">Numero di pezzi della posizione (line.Quantity).</param>
/// <param name="Quantity">Quantità totale dell'accessorio per questa riga.</param>
public sealed record AccessoryListRow(
    string Position,
    decimal WidthMm,
    decimal HeightMm,
    decimal? DepthMm,
    int Pieces,
    decimal Quantity);

/// <summary>Gruppo di accessori raggruppati per tipo di accessorio.</summary>
/// <param name="AccessoryId">Identificativo dell'accessorio in anagrafica.</param>
/// <param name="Code">Codice dell'accessorio.</param>
/// <param name="Name">Nome dell'accessorio.</param>
/// <param name="Category">Categoria in italiano.</param>
/// <param name="Unit">Unità di misura della quantità.</param>
/// <param name="Rows">Righe della distinta per questo accessorio.</param>
public sealed record AccessoryGroup(
    int AccessoryId,
    string Code,
    string Name,
    string Category,
    string Unit,
    IReadOnlyList<AccessoryListRow> Rows)
{
    /// <summary>Quantità totale di questo gruppo.</summary>
    public decimal TotalQuantity => Rows.Sum(r => r.Quantity);
}

/// <summary>Report completo della distinta accessori per un ordine di vendita.</summary>
/// <param name="Document">Documento di vendita di origine.</param>
/// <param name="Customer">Cliente associato all'ordine.</param>
/// <param name="Company">Profilo aziendale (opzionale).</param>
/// <param name="Groups">Gruppi di accessori ordinati per categoria e codice.</param>
/// <param name="Warnings">Avvisi raccolti durante la generazione.</param>
public sealed record AccessoryReport(
    SalesDocument Document,
    Party Customer,
    CompanyProfile? Company,
    IReadOnlyList<AccessoryGroup> Groups,
    IReadOnlyList<string> Warnings)
{
    /// <summary>Quantità totale di tutti gli accessori.</summary>
    public decimal TotalQuantity => Groups.Sum(g => g.TotalQuantity);
}
