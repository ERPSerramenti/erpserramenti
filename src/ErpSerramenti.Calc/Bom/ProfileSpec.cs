using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Specifica di un profilo estruso utilizzato nella distinta base.
/// </summary>
/// <param name="MeetingOverlapMm">Sormonto centrale tra due ante (solo per il profilo anta).</param>
/// <param name="CornerJoint">Giunzione degli angoli del telaio o dell'anta fatta con questo profilo.</param>
public sealed record ProfileSpec(
    int ProfileId,
    string Code,
    ProfileDimensions Dimensions,
    decimal WeightKgPerMeter,
    decimal WeldAllowanceMm,
    decimal MeetingOverlapMm = 0,
    CornerJoint CornerJoint = CornerJoint.Miter45);
