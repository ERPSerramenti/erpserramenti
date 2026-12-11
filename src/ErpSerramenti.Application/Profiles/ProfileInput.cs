using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Profiles;

/// <summary>
/// Dati di ingresso per la creazione o aggiornamento di un profilo.
/// </summary>
/// <param name="Code">Codice del profilo.</param>
/// <param name="Description">Descrizione del profilo.</param>
/// <param name="Role">Ruolo del profilo.</param>
/// <param name="Dimensions">Quote dimensionali del profilo.</param>
/// <param name="WeightKgPerMeter">Peso in kg per metro lineare.</param>
/// <param name="BarLengthMm">Lunghezza barra in millimetri.</param>
/// <param name="WeldAllowanceMm">Tolleranza di saldatura in millimetri.</param>
public record ProfileInput(
    string Code,
    string Description,
    ProfileRole Role,
    ProfileDimensions Dimensions,
    decimal WeightKgPerMeter,
    int BarLengthMm,
    decimal WeldAllowanceMm,
    decimal? HardwareChannelMm = null,
    decimal? FrameInnerRebateMm = null,
    decimal? MeetingOverlapMm = null,
    CornerJoint CornerJoint = CornerJoint.Miter45);
