namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Dati di input per il salvataggio delle impostazioni dei costi.
/// </summary>
/// <param name="LaborHourlyRate">Tariffa oraria di manodopera.</param>
/// <param name="LaborMinutesPerPiece">Minuti di manodopera per pezzo.</param>
/// <param name="LaborMinutesPerSash">Minuti di manodopera per anta.</param>
/// <param name="LaborMinutesPerSquareMeter">Minuti di manodopera per metro quadro.</param>
/// <param name="OverheadPercent">Percentuale di spese generali.</param>
/// <param name="MarkupPercent">Percentuale di ricarico.</param>
public sealed record CostSettingsInput(
    decimal LaborHourlyRate,
    decimal LaborMinutesPerPiece,
    decimal LaborMinutesPerSash,
    decimal LaborMinutesPerSquareMeter,
    decimal OverheadPercent,
    decimal MarkupPercent);
