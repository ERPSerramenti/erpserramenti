using ErpSerramenti.Domain.Organization;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Production;

/// <summary>Riga della distinta vetri per una singola misura di vetro.</summary>
/// <param name="Position">Posizione del serramento di origine.</param>
/// <param name="WidthMm">Larghezza del vetro in millimetri.</param>
/// <param name="HeightMm">Altezza del vetro in millimetri.</param>
/// <param name="Quantity">Quantità totale di pezzi per questa misura.</param>
/// <param name="AreaM2">Area totale della riga in metri quadri (Larghezza × Altezza / 1.000.000 × Quantità).</param>
public sealed record GlassListRow(string Position, decimal WidthMm, decimal HeightMm, int Quantity, decimal AreaM2, decimal? HeightRightMm = null, decimal? RadiusMm = null, decimal? MaxHeightMm = null)
{
    /// <summary>Altezza da stampare: per i vetri sagomati "sinistra / destra".</summary>
    public string HeightText => RadiusMm is decimal r
        ? $"{HeightMm.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("it-IT"))} / {(HeightRightMm ?? HeightMm).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("it-IT"))} arco R {r.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("it-IT"))}"
        : HeightRightMm is decimal hr && hr != HeightMm
        ? $"{HeightMm.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("it-IT"))} / {hr.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("it-IT"))}"
        : HeightMm.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("it-IT"));
}

/// <summary>Gruppo di vetri raggruppati per tipo di vetro.</summary>
/// <param name="GlassId">Identificativo del tipo di vetro.</param>
/// <param name="Code">Codice del vetro in anagrafica.</param>
/// <param name="Description">Descrizione del vetro.</param>
/// <param name="ThicknessMm">Spessore del vetro in millimetri.</param>
/// <param name="Composition">Composizione del vetro (es. doppio, triplo).</param>
/// <param name="Rows">Righe della distinta per questo tipo di vetro.</param>
public sealed record GlassGroup(
    int GlassId,
    string Code,
    string Description,
    decimal ThicknessMm,
    string? Composition,
    IReadOnlyList<GlassListRow> Rows)
{
    /// <summary>Numero totale di pezzi in questo gruppo.</summary>
    public int TotalPieces => Rows.Sum(r => r.Quantity);

    /// <summary>Area totale in metri quadri di questo gruppo.</summary>
    public decimal TotalAreaM2 => Rows.Sum(r => r.AreaM2);
}

/// <summary>Report completo della distinta vetri per un ordine di vendita.</summary>
/// <param name="Document">Documento di vendita di origine.</param>
/// <param name="Customer">Cliente associato all'ordine.</param>
/// <param name="Company">Profilo aziendale (opzionale).</param>
/// <param name="Groups">Gruppi di vetri ordinati per codice.</param>
/// <param name="Warnings">Avvisi raccolti durante la generazione.</param>
public sealed record GlassReport(
    SalesDocument Document,
    Party Customer,
    CompanyProfile? Company,
    IReadOnlyList<GlassGroup> Groups,
    IReadOnlyList<string> Warnings)
{
    /// <summary>Numero totale di pezzi di vetro da ordinare.</summary>
    public int TotalPieces => Groups.Sum(g => g.TotalPieces);

    /// <summary>Area totale in metri quadri di tutti i vetri.</summary>
    public decimal TotalAreaM2 => Groups.Sum(g => g.TotalAreaM2);
}
