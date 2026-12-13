using System.ComponentModel;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Strumenti AI per la gestione di tipologie e aperture.
/// </summary>
public sealed class TechnicalTools(
    OpeningTypeService openingTypes,
    OpeningService openings) : IAssistantToolProvider
{
    /// <inheritdoc />
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(ListOpeningTypesAsync, "list_opening_types", "Elenca le tipologie di apertura attive, con filtro opzionale per testo su codice o nome."),
            AssistantToolKind.Read,
            AssistantAreas.Technical);

        yield return new AssistantTool(
            AIFunctionFactory.Create(CreateOpeningTypeAsync, "create_opening_type", "Crea una nuova tipologia di apertura con codice, nome, categoria e dimensioni minime/massime."),
            AssistantToolKind.Write,
            AssistantAreas.Technical);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdateOpeningTypeAsync, "update_opening_type", "Aggiorna una tipologia di apertura esistente sostituendo solo i parametri specificati."),
            AssistantToolKind.Write,
            AssistantAreas.Technical);

        yield return new AssistantTool(
            AIFunctionFactory.Create(ListOpeningsAsync, "list_openings", "Elenca le aperture attive, con filtro opzionale per testo su codice o nome."),
            AssistantToolKind.Read,
            AssistantAreas.Technical);

        yield return new AssistantTool(
            AIFunctionFactory.Create(CreateOpeningAsync, "create_opening", "Crea una nuova apertura con codice, nome, categoria, movimento e parametri di maniglia/cerniera."),
            AssistantToolKind.Write,
            AssistantAreas.Technical);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdateOpeningAsync, "update_opening", "Aggiorna un'apertura esistente sostituendo solo i parametri specificati."),
            AssistantToolKind.Write,
            AssistantAreas.Technical);
    }

    private async Task<IReadOnlyList<OpeningTypeSummary>> ListOpeningTypesAsync(
        [Description("Testo da cercare nel codice o nel nome della tipologia")] string? text = null,
        CancellationToken ct = default)
    {
        var all = await openingTypes.ListAsync(includeInactive: false, ct);
        var filtered = all
            .Where(ot => string.IsNullOrEmpty(text)
                || ot.Code.Contains(text, StringComparison.OrdinalIgnoreCase)
                || ot.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Take(30)
            .Select(ot => new OpeningTypeSummary(
                ot.Id, ot.Code, ot.Name, ot.Category,
                ot.MinWidthMm, ot.MaxWidthMm, ot.MinHeightMm, ot.MaxHeightMm,
                ot.DefaultGlassId))
            .ToList();
        return filtered;
    }

    private async Task<OpeningTypeSummary> CreateOpeningTypeAsync(
        [Description("Codice della tipologia")] string code,
        [Description("Nome della tipologia")] string name,
        [Description("Categoria (Window o FrenchDoor)")] OpeningCategory category,
        [Description("Larghezza minima in mm")] int minWidthMm,
        [Description("Larghezza massima in mm")] int maxWidthMm,
        [Description("Altezza minima in mm")] int minHeightMm,
        [Description("Altezza massima in mm")] int maxHeightMm,
        CancellationToken ct = default)
    {
        var result = await openingTypes.CreateAsync(
            code, name, category, minWidthMm, maxWidthMm, minHeightMm, maxHeightMm, ct);
        return new OpeningTypeSummary(
            result.Id, result.Code, result.Name, result.Category,
            result.MinWidthMm, result.MaxWidthMm, result.MinHeightMm, result.MaxHeightMm,
            result.DefaultGlassId);
    }

    private async Task<OpeningTypeSummary> UpdateOpeningTypeAsync(
        [Description("ID della tipologia da aggiornare")] int id,
        [Description("Nuovo codice (opzionale)")] string? code = null,
        [Description("Nuovo nome (opzionale)")] string? name = null,
        [Description("Nuova categoria (opzionale)")] OpeningCategory? category = null,
        [Description("Nuova larghezza minima in mm (opzionale)")] int? minWidthMm = null,
        [Description("Nuova larghezza massima in mm (opzionale)")] int? maxWidthMm = null,
        [Description("Nuova altezza minima in mm (opzionale)")] int? minHeightMm = null,
        [Description("Nuova altezza massima in mm (opzionale)")] int? maxHeightMm = null,
        [Description("Nuovo ID vetro predefinito (opzionale)")] int? defaultGlassId = null,
        CancellationToken ct = default)
    {
        var existing = await openingTypes.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Tipologia non trovata.");

        var result = await openingTypes.UpdateAsync(
            id,
            code ?? existing.Code,
            name ?? existing.Name,
            category ?? existing.Category,
            minWidthMm ?? existing.MinWidthMm,
            maxWidthMm ?? existing.MaxWidthMm,
            minHeightMm ?? existing.MinHeightMm,
            maxHeightMm ?? existing.MaxHeightMm,
            defaultGlassId ?? existing.DefaultGlassId,
            ct);

        return new OpeningTypeSummary(
            result.Id, result.Code, result.Name, result.Category,
            result.MinWidthMm, result.MaxWidthMm, result.MinHeightMm, result.MaxHeightMm,
            result.DefaultGlassId);
    }

    private async Task<IReadOnlyList<OpeningSummary>> ListOpeningsAsync(
        [Description("Testo da cercare nel codice o nel nome dell'apertura")] string? text = null,
        CancellationToken ct = default)
    {
        var all = await openings.ListAsync(includeInactive: false, ct);
        var filtered = all
            .Where(o => string.IsNullOrEmpty(text)
                || o.Code.Contains(text, StringComparison.OrdinalIgnoreCase)
                || o.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Take(30)
            .Select(o => new OpeningSummary(
                o.Id, o.Code, o.Name, o.Category, o.Movement,
                o.HasHandle, o.HandleSide, o.HingeSide))
            .ToList();
        return filtered;
    }

    private async Task<OpeningSummary> CreateOpeningAsync(
        [Description("Codice dell'apertura")] string code,
        [Description("Nome dell'apertura")] string name,
        [Description("Categoria (Window o FrenchDoor)")] OpeningCategory category,
        [Description("Movimento (Fixed, Casement, TiltTurn, Tilt, Sliding, LiftSliding, Pivot, Other)")] OpeningMovement movement,
        [Description("Ha maniglia")] bool hasHandle,
        [Description("Lato cerniera (Left, Right, Top, Bottom)")] SashSide hingeSide,
        [Description("Lato maniglia (Left, Right, Top, Bottom)")] SashSide? handleSide = null,
        CancellationToken ct = default)
    {
        var result = await openings.CreateAsync(
            code, name, category, movement, hasHandle, handleSide, hingeSide, ct);
        return new OpeningSummary(
            result.Id, result.Code, result.Name, result.Category, result.Movement,
            result.HasHandle, result.HandleSide, result.HingeSide);
    }

    private async Task<OpeningSummary> UpdateOpeningAsync(
        [Description("ID dell'apertura da aggiornare")] int id,
        [Description("Nuovo codice (opzionale)")] string? code = null,
        [Description("Nuovo nome (opzionale)")] string? name = null,
        [Description("Nuova categoria (opzionale)")] OpeningCategory? category = null,
        [Description("Nuovo movimento (opzionale)")] OpeningMovement? movement = null,
        [Description("Ha maniglia (opzionale)")] bool? hasHandle = null,
        [Description("Nuovo lato maniglia (opzionale)")] SashSide? handleSide = null,
        [Description("Nuovo lato cerniera (opzionale)")] SashSide? hingeSide = null,
        CancellationToken ct = default)
    {
        var existing = await openings.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Apertura non trovata.");

        var result = await openings.UpdateAsync(
            id,
            code ?? existing.Code,
            name ?? existing.Name,
            category ?? existing.Category,
            movement ?? existing.Movement,
            hasHandle ?? existing.HasHandle,
            handleSide ?? existing.HandleSide,
            hingeSide ?? existing.HingeSide,
            ct);

        return new OpeningSummary(
            result.Id, result.Code, result.Name, result.Category, result.Movement,
            result.HasHandle, result.HandleSide, result.HingeSide);
    }
}

/// <summary>
/// Riepilogo di una tipologia di apertura.
/// </summary>
public sealed record OpeningTypeSummary(
    int Id,
    string Code,
    string Name,
    OpeningCategory Category,
    int MinWidthMm,
    int MaxWidthMm,
    int MinHeightMm,
    int MaxHeightMm,
    int? DefaultGlassId);

/// <summary>
/// Riepilogo di un'apertura.
/// </summary>
public sealed record OpeningSummary(
    int Id,
    string Code,
    string Name,
    OpeningCategory Category,
    OpeningMovement Movement,
    bool HasHandle,
    SashSide? HandleSide,
    SashSide HingeSide);
