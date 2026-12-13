using System.ComponentModel;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Technical;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Provider di strumenti per la gestione degli accessori tecnici.
/// </summary>
public sealed class AccessoryTools(AccessoryService accessories) : IAssistantToolProvider
{
    /// <summary>
    /// Restituisce gli strumenti disponibili per gli accessori.
    /// </summary>
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(ListAccessoriesAsync, "list_accessories", "Elenca gli accessori tecnici, con filtro opzionale per codice o nome."),
            AssistantToolKind.Read,
            AssistantAreas.Technical);

        yield return new AssistantTool(
            AIFunctionFactory.Create(CreateAccessoryAsync, "create_accessory", "Crea un nuovo accessorio tecnico."),
            AssistantToolKind.Write,
            AssistantAreas.Technical);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdateAccessoryAsync, "update_accessory", "Aggiorna un accessorio tecnico esistente; sostituisce solo i parametri non null."),
            AssistantToolKind.Write,
            AssistantAreas.Technical);
    }

    private async Task<IReadOnlyList<AccessorySummary>> ListAccessoriesAsync(
        [Description("Filtro testuale per codice o nome (case-insensitive).")] string? text = null,
        CancellationToken ct = default)
    {
        var includeInactive = false;
        var all = await accessories.ListAsync(includeInactive, ct);
        var filtered = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(text))
        {
            filtered = filtered.Where(a =>
                a.Code.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                a.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        return filtered.Take(30)
            .Select(a => new AccessorySummary(
                a.Id, a.Code, a.Name, a.Category, a.QuantityMode,
                a.FixedQuantity, a.ArticleId, a.WidthSource, a.WidthCorrectionMm,
                a.HeightSource, a.HeightCorrectionMm, a.DepthMm,
                a.CostUnit, a.CostAmount))
            .ToList();
    }

    private async Task<AccessorySummary> CreateAccessoryAsync(
        [Description("Codice univoco dell'accessorio.")] string code,
        [Description("Nome descrittivo dell'accessorio.")] string name,
        [Description("Categoria dell'accessorio.")] AccessoryCategory category,
        [Description("Modalità di calcolo della quantità.")] QuantityMode quantityMode,
        [Description("Costo unitario dell'accessorio.")] decimal costAmount,
        [Description("Unità di misura del costo.")] CostUnit costUnit,
        [Description("Quantità fissa per pezzo (default 1).")] decimal fixedQuantity = 1,
        [Description("Id dell'articolo collegato (opzionale).")] int? articleId = null,
        [Description("Fonte della larghezza: WindowWidth = correzione in mm sulla larghezza finestra, WindowHeight = correzione in mm sull'altezza finestra, Fixed = misura fissa in mm.")] AccessoryDimensionSource widthSource = AccessoryDimensionSource.WindowWidth,
        [Description("Valore larghezza in mm: correzione (se WindowWidth/WindowHeight) o misura fissa (se Fixed).")] decimal widthValueMm = 0,
        [Description("Fonte dell'altezza: WindowWidth = correzione in mm sulla larghezza finestra, WindowHeight = correzione in mm sull'altezza finestra, Fixed = misura fissa in mm.")] AccessoryDimensionSource heightSource = AccessoryDimensionSource.WindowHeight,
        [Description("Valore altezza in mm: correzione (se WindowWidth/WindowHeight) o misura fissa (se Fixed).")] decimal heightValueMm = 0,
        [Description("Profondità in mm (opzionale).")] decimal? depthMm = null,
        CancellationToken ct = default)
    {
        var accessory = await accessories.CreateAsync(
            code, name, category, quantityMode, fixedQuantity, articleId,
            widthSource, widthValueMm, heightSource, heightValueMm, depthMm,
            costUnit, costAmount, ct);

        return new AccessorySummary(
            accessory.Id, accessory.Code, accessory.Name, accessory.Category,
            accessory.QuantityMode, accessory.FixedQuantity, accessory.ArticleId,
            accessory.WidthSource, accessory.WidthCorrectionMm,
            accessory.HeightSource, accessory.HeightCorrectionMm, accessory.DepthMm,
            accessory.CostUnit, accessory.CostAmount);
    }

    private async Task<AccessorySummary> UpdateAccessoryAsync(
        [Description("Id dell'accessorio da aggiornare.")] int id,
        [Description("Nuovo codice (opzionale).")] string? code = null,
        [Description("Nuovo nome (opzionale).")] string? name = null,
        [Description("Nuova categoria (opzionale).")] AccessoryCategory? category = null,
        [Description("Nuova modalità di quantità (opzionale).")] QuantityMode? quantityMode = null,
        [Description("Nuova quantità fissa (opzionale).")] decimal? fixedQuantity = null,
        [Description("Nuovo id articolo collegato (opzionale).")] int? articleId = null,
        [Description("Nuova fonte larghezza (opzionale).")] AccessoryDimensionSource? widthSource = null,
        [Description("Nuovo valore larghezza in mm (opzionale).")] decimal? widthValueMm = null,
        [Description("Nuova fonte altezza (opzionale).")] AccessoryDimensionSource? heightSource = null,
        [Description("Nuovo valore altezza in mm (opzionale).")] decimal? heightValueMm = null,
        [Description("Nuova profondità in mm (opzionale).")] decimal? depthMm = null,
        [Description("Nuova unità di costo (opzionale).")] CostUnit? costUnit = null,
        [Description("Nuovo costo unitario (opzionale).")] decimal? costAmount = null,
        CancellationToken ct = default)
    {
        var existing = await accessories.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Accessorio non trovato.");

        var updated = await accessories.UpdateAsync(
            id,
            code ?? existing.Code,
            name ?? existing.Name,
            category ?? existing.Category,
            quantityMode ?? existing.QuantityMode,
            fixedQuantity ?? existing.FixedQuantity,
            articleId ?? existing.ArticleId,
            widthSource ?? existing.WidthSource,
            widthValueMm ?? existing.WidthCorrectionMm,
            heightSource ?? existing.HeightSource,
            heightValueMm ?? existing.HeightCorrectionMm,
            depthMm ?? existing.DepthMm,
            costUnit ?? existing.CostUnit,
            costAmount ?? existing.CostAmount,
            ct);

        return new AccessorySummary(
            updated.Id, updated.Code, updated.Name, updated.Category,
            updated.QuantityMode, updated.FixedQuantity, updated.ArticleId,
            updated.WidthSource, updated.WidthCorrectionMm,
            updated.HeightSource, updated.HeightCorrectionMm, updated.DepthMm,
            updated.CostUnit, updated.CostAmount);
    }
}

/// <summary>
/// Riepilogo di un accessorio tecnico.
/// </summary>
public sealed record AccessorySummary(
    int Id,
    string Code,
    string Name,
    AccessoryCategory Category,
    QuantityMode QuantityMode,
    decimal FixedQuantity,
    int? ArticleId,
    AccessoryDimensionSource WidthSource,
    decimal WidthCorrectionMm,
    AccessoryDimensionSource HeightSource,
    decimal HeightCorrectionMm,
    decimal? DepthMm,
    CostUnit CostUnit,
    decimal CostAmount);
