using System.ComponentModel;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Domain.Profiles;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Provider di strumenti per la gestione dei profili e dei sistemi profilo.
/// </summary>
public sealed class ProfileTools(
    ProfileSystemService systems,
    ProfileService profiles) : IAssistantToolProvider
{
    /// <summary>
    /// Restituisce gli strumenti disponibili per i profili.
    /// </summary>
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(ListProfileSystemsAsync, "list_profile_systems", "Elenca i sistemi profilo, con filtro opzionale per nome."),
            AssistantToolKind.Read,
            AssistantAreas.Profiles);

        yield return new AssistantTool(
            AIFunctionFactory.Create(ListProfilesAsync, "list_profiles", "Elenca i profili di un sistema, con filtro opzionale per codice o descrizione."),
            AssistantToolKind.Read,
            AssistantAreas.Profiles);

        yield return new AssistantTool(
            AIFunctionFactory.Create(CreateProfileAsync, "create_profile", "Crea un nuovo profilo in un sistema esistente."),
            AssistantToolKind.Write,
            AssistantAreas.Profiles);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdateProfileAsync, "update_profile", "Aggiorna un profilo esistente; sostituisce solo i parametri non null."),
            AssistantToolKind.Write,
            AssistantAreas.Profiles);
    }

    private async Task<IReadOnlyList<ProfileSystemSummary>> ListProfileSystemsAsync(
        [Description("Filtro testuale per nome (case-insensitive).")] string? text = null,
        CancellationToken ct = default)
    {
        var all = await systems.ListAsync(null, false, ct);
        var filtered = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(text))
        {
            filtered = filtered.Where(s =>
                s.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        return filtered.Take(30)
            .Select(s => new ProfileSystemSummary(s.Id, s.ManufacturerId, s.Name, s.Material))
            .ToList();
    }

    private async Task<IReadOnlyList<ProfileSummary>> ListProfilesAsync(
        [Description("Id del sistema profilo.")] int systemId,
        [Description("Filtro testuale per codice o descrizione (case-insensitive).")] string? text = null,
        CancellationToken ct = default)
    {
        var all = await profiles.ListBySystemAsync(systemId, false, ct);
        var filtered = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(text))
        {
            filtered = filtered.Where(p =>
                p.Code.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        return filtered.Take(30)
            .Select(p => MapToProfileSummary(p))
            .ToList();
    }

    private async Task<ProfileSummary> CreateProfileAsync(
        [Description("Id del sistema profilo a cui appartiene il profilo.")] int systemId,
        [Description("Codice del profilo.")] string code,
        [Description("Descrizione del profilo.")] string description,
        [Description("Ruolo del profilo (Frame, Sash, Mullion, Transom, GlazingBead, BottomRail, Coupling, Threshold, ecc.).")] ProfileRole role,
        [Description("Larghezza in vista in mm.")] decimal faceWidthMm,
        [Description("Profondità in mm.")] decimal depthMm,
        [Description("Sormonto in mm.")] decimal overlapMm,
        [Description("Battuta in mm.")] decimal rebateMm,
        [Description("Sede vetro in mm.")] decimal glazingDepthMm,
        [Description("Gioco in mm.")] decimal clearanceMm,
        [Description("Peso in kg per metro lineare.")] decimal weightKgPerMeter,
        [Description("Lunghezza barra in mm (default 6500).")] int barLengthMm = 6500,
        [Description("Tolleranza di saldatura in mm (default 0).")] decimal weldAllowanceMm = 0,
        [Description("Tipo di giunzione d'angolo (default Miter45).")] CornerJoint cornerJoint = CornerJoint.Miter45,
        [Description("Canale ferramenta in mm (opzionale).")] decimal? hardwareChannelMm = null,
        [Description("Battuta interna telaio in mm (opzionale).")] decimal? frameInnerRebateMm = null,
        [Description("Sovrapposizione incrocio in mm (opzionale).")] decimal? meetingOverlapMm = null,
        CancellationToken ct = default)
    {
        var input = new ProfileInput(
            code, description, role,
            new ProfileDimensions(faceWidthMm, depthMm, overlapMm, rebateMm, glazingDepthMm, clearanceMm),
            weightKgPerMeter, barLengthMm, weldAllowanceMm,
            hardwareChannelMm, frameInnerRebateMm, meetingOverlapMm, cornerJoint);

        var profile = await profiles.CreateAsync(systemId, input, ct);
        return MapToProfileSummary(profile);
    }

    private async Task<ProfileSummary> UpdateProfileAsync(
        [Description("Id del profilo da aggiornare.")] int id,
        [Description("Nuovo codice (opzionale).")] string? code = null,
        [Description("Nuova descrizione (opzionale).")] string? description = null,
        [Description("Nuovo ruolo (opzionale).")] ProfileRole? role = null,
        [Description("Nuova larghezza in vista in mm (opzionale).")] decimal? faceWidthMm = null,
        [Description("Nuova profondità in mm (opzionale).")] decimal? depthMm = null,
        [Description("Nuovo sormonto in mm (opzionale).")] decimal? overlapMm = null,
        [Description("Nuova battuta in mm (opzionale).")] decimal? rebateMm = null,
        [Description("Nuova sede vetro in mm (opzionale).")] decimal? glazingDepthMm = null,
        [Description("Nuovo gioco in mm (opzionale).")] decimal? clearanceMm = null,
        [Description("Nuovo peso in kg/m (opzionale).")] decimal? weightKgPerMeter = null,
        [Description("Nuova lunghezza barra in mm (opzionale).")] int? barLengthMm = null,
        [Description("Nuova tolleranza di saldatura in mm (opzionale).")] decimal? weldAllowanceMm = null,
        [Description("Nuovo tipo di giunzione d'angolo (opzionale).")] CornerJoint? cornerJoint = null,
        [Description("Nuovo canale ferramenta in mm (opzionale, null = mantieni).")] decimal? hardwareChannelMm = null,
        [Description("Nuova battuta interna telaio in mm (opzionale, null = mantieni).")] decimal? frameInnerRebateMm = null,
        [Description("Nuova sovrapposizione incrocio in mm (opzionale, null = mantieni).")] decimal? meetingOverlapMm = null,
        CancellationToken ct = default)
    {
        var existing = await profiles.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Profilo non trovato.");

        var input = new ProfileInput(
            code ?? existing.Code,
            description ?? existing.Description,
            role ?? existing.Role,
            existing.Dimensions with
            {
                FaceWidth = faceWidthMm ?? existing.Dimensions.FaceWidth,
                Depth = depthMm ?? existing.Dimensions.Depth,
                Overlap = overlapMm ?? existing.Dimensions.Overlap,
                Rebate = rebateMm ?? existing.Dimensions.Rebate,
                GlazingDepth = glazingDepthMm ?? existing.Dimensions.GlazingDepth,
                Clearance = clearanceMm ?? existing.Dimensions.Clearance,
            },
            weightKgPerMeter ?? existing.WeightKgPerMeter,
            barLengthMm ?? existing.BarLengthMm,
            weldAllowanceMm ?? existing.WeldAllowanceMm,
            hardwareChannelMm ?? existing.HardwareChannelMm,
            frameInnerRebateMm ?? existing.FrameInnerRebateMm,
            meetingOverlapMm ?? existing.MeetingOverlapMm,
            cornerJoint ?? existing.CornerJoint);

        var updated = await profiles.UpdateAsync(id, input, ct);
        return MapToProfileSummary(updated);
    }

    private static ProfileSummary MapToProfileSummary(Profile p) => new(
        p.Id, p.SystemId, p.Code, p.Description, p.Role,
        p.Dimensions.FaceWidth, p.Dimensions.Depth, p.Dimensions.Overlap,
        p.Dimensions.Rebate, p.Dimensions.GlazingDepth, p.Dimensions.Clearance,
        p.WeightKgPerMeter, p.BarLengthMm, p.WeldAllowanceMm,
        p.CornerJoint, p.HardwareChannelMm, p.FrameInnerRebateMm, p.MeetingOverlapMm);
}

/// <summary>
/// Riepilogo di un sistema profilo.
/// </summary>
public sealed record ProfileSystemSummary(
    int Id,
    int ManufacturerId,
    string Name,
    ProfileMaterial Material);

/// <summary>
/// Riepilogo di un profilo con dimensioni appiattite.
/// </summary>
public sealed record ProfileSummary(
    int Id,
    int SystemId,
    string Code,
    string Description,
    ProfileRole Role,
    decimal FaceWidthMm,
    decimal DepthMm,
    decimal OverlapMm,
    decimal RebateMm,
    decimal GlazingDepthMm,
    decimal ClearanceMm,
    decimal WeightKgPerMeter,
    int BarLengthMm,
    decimal WeldAllowanceMm,
    CornerJoint CornerJoint,
    decimal? HardwareChannelMm,
    decimal? FrameInnerRebateMm,
    decimal? MeetingOverlapMm);
