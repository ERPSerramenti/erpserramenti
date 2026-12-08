using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Specifica di un profilo estruso utilizzato nella distinta base.
/// </summary>
public sealed record ProfileSpec(
    int ProfileId,
    string Code,
    ProfileDimensions Dimensions,
    decimal WeightKgPerMeter,
    decimal WeldAllowanceMm);
