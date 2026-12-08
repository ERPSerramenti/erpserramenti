namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Dimensioni calcolate di un'anta.
/// </summary>
/// <param name="Index">Indice dell'anta (da 1).</param>
/// <param name="WidthMm">Larghezza anta in mm.</param>
/// <param name="HeightMm">Altezza anta in mm.</param>
public sealed record SashSize(int Index, decimal WidthMm, decimal HeightMm);
