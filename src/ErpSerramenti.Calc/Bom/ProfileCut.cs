using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Singolo taglio di profilo nella distinta base.
/// </summary>
public sealed record ProfileCut(
    int ProfileId,
    string Code,
    ProfileRole Role,
    int Quantity,
    decimal NetLengthMm,
    decimal CutLengthMm,
    decimal AngleStart,
    decimal AngleEnd,
    decimal? BendRadiusMm = null)
{
    /// <summary>
    /// Lunghezza totale tagliata per questo profilo.
    /// </summary>
    public decimal TotalCutLengthMm => CutLengthMm * Quantity;
}
