using System.ComponentModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Sales;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Strumenti AI per l'analisi dei costi e dei margini.
/// </summary>
public sealed class CostTools(
    SalesDocumentService documents,
    CostAnalysisService costAnalysis,
    TradeProductService products,
    CostSettingsService costSettings,
    TradeProductCategoryService categories) : IAssistantToolProvider
{
    /// <inheritdoc />
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(GetDocumentMarginsAsync, "get_document_margins", "Costi, ricavi e margini di un preventivo o ordine, riga per riga."),
            AssistantToolKind.Read,
            AssistantAreas.Sales);

        yield return new AssistantTool(
            AIFunctionFactory.Create(GetLineCostAnalysisAsync, "get_line_cost_analysis", "Analisi dettagliata dei costi di una riga configurata (profili, vetri, ferramenta, accessori, finiture, manodopera, spese generali) con costi mancanti e margine."),
            AssistantToolKind.Read,
            AssistantAreas.Sales);

        yield return new AssistantTool(
            AIFunctionFactory.Create(ListTradeProductCategoriesAsync, "list_trade_product_categories", "Elenca le categorie dei prodotti commercializzati (per esempio Porte interne) e se mostrano i campi delle porte."),
            AssistantToolKind.Read,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(ListTradeProductsAsync, "list_trade_products", "Elenca i prodotti commercializzati (acquistati e rivenduti, per esempio porte interne) con categoria, costo e prezzo di vendita; filtri opzionali per testo e categoria."),
            AssistantToolKind.Read,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(CreateTradeProductAsync, "create_trade_product", "Crea un prodotto commercializzato."),
            AssistantToolKind.Write,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdateTradeProductAsync, "update_trade_product", "Aggiorna un prodotto commercializzato modificando solo i valori indicati."),
            AssistantToolKind.Write,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(SetTradeProductListPriceAsync, "set_trade_product_list_price", "Imposta il prezzo di un prodotto commercializzato in un listino; senza prezzo lo toglie dal listino e vale il prezzo base."),
            AssistantToolKind.Write,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(GetCostSettingsAsync, "get_cost_settings", "Legge costo orario e minuti di manodopera, spese generali % e ricarico % sul costo."),
            AssistantToolKind.Read,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdateCostSettingsAsync, "update_cost_settings", "Aggiorna manodopera, spese generali e ricarico modificando solo i valori indicati."),
            AssistantToolKind.Write,
            AssistantAreas.PriceLists);
    }

    private async Task<DocumentMargins> GetDocumentMarginsAsync(
        [Description("ID del documento")] int documentId,
        CancellationToken ct = default)
    {
        var doc = await documents.GetAsync(documentId, ct)
            ?? throw new InvalidOperationException("Documento non trovato.");

        var lines = doc.Lines.Select(line =>
        {
            var lineMargin = line.LineMargin;
            var marginPercent = line.LineTotal == 0
                ? (decimal?)null
                : Math.Round(lineMargin / line.LineTotal * 100m, 2);

            return new DocumentLineMargin(
                line.Id,
                line.Description,
                line.Quantity,
                line.NetUnitPrice,
                line.UnitCost,
                line.LineTotal,
                line.LineCost,
                line.LineMargin,
                marginPercent);
        }).ToList();

        return new DocumentMargins(doc.Id, doc.DisplayNumber, doc.Taxable, doc.TotalCost, doc.Margin, doc.MarginPercent, lines);
    }

    private async Task<CostAnalysis> GetLineCostAnalysisAsync(
        [Description("ID del documento")] int documentId,
        [Description("ID della riga")] int lineId,
        CancellationToken ct = default)
    {
        var doc = await documents.GetAsync(documentId, ct)
            ?? throw new InvalidOperationException("Documento non trovato.");

        var line = doc.Lines.FirstOrDefault(l => l.Id == lineId)
            ?? throw new InvalidOperationException("Riga non trovata.");

        if (line.Configuration is null)
            throw new InvalidOperationException("La riga non è un serramento configurato.");

        return await costAnalysis.AnalyzeAsync(line.Configuration, doc.Date, line.NetUnitPrice, ct);
    }

    private async Task<IReadOnlyList<TradeProductCategorySummary>> ListTradeProductCategoriesAsync(
        CancellationToken ct = default)
    {
        var all = await categories.ListAsync(ct);
        return all.Select(c => new TradeProductCategorySummary(c.Id, c.Name, c.ShowsDoorFields)).ToList();
    }

    private async Task<IReadOnlyList<TradeProductSummary>> ListTradeProductsAsync(
        [Description("Testo da cercare nel codice o nel nome del prodotto")] string? text = null,
        [Description("Nome della categoria, per esempio Porte interne (opzionale)")] string? category = null,
        CancellationToken ct = default)
    {
        var all = await products.ListAsync(false, ct);
        var filtered = all
            .Where(p => string.IsNullOrEmpty(text)
                || p.Code.Contains(text, StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Where(p => string.IsNullOrEmpty(category)
                || string.Equals(p.Category?.Name, category, StringComparison.OrdinalIgnoreCase))
            .Take(30)
            .Select(p => ToSummary(p, p.Category?.Name))
            .ToList();
        return filtered;
    }

    private async Task<TradeProductSummary> CreateTradeProductAsync(
        [Description("Codice del prodotto")] string code,
        [Description("Nome del prodotto")] string name,
        [Description("Costo di acquisto")] decimal purchaseCost,
        [Description("Prezzo di vendita")] decimal salePrice,
        [Description("Unità di misura (pz, m, kg, m2, h)")] string unit = "pz",
        [Description("Note del prodotto")] string? notes = null,
        [Description("Nome della categoria, per esempio Porte interne (opzionale)")] string? category = null,
        [Description("Modello del prodotto (opzionale)")] string? model = null,
        [Description("Finitura del prodotto (opzionale)")] string? finish = null,
        [Description("Tipo di apertura (opzionale: battente, scorrevole a scomparsa, scorrevole esterno muro, a libro)")] string? opening = null,
        [Description("Fornitore del prodotto (opzionale)")] string? supplier = null,
        CancellationToken ct = default)
    {
        var categoryId = await ResolveCategoryIdAsync(category, ct);
        var input = new TradeProductInput(code, name, ParseUnit(unit), purchaseCost, salePrice, notes, categoryId, model, finish, ParseOpening(opening), supplier);
        var result = await products.CreateAsync(input, ct);
        return ToSummary(result, category);
    }

    private async Task<TradeProductSummary> UpdateTradeProductAsync(
        [Description("ID del prodotto da aggiornare")] int id,
        [Description("Nuovo codice (opzionale)")] string? code = null,
        [Description("Nuovo nome (opzionale)")] string? name = null,
        [Description("Nuovo costo di acquisto (opzionale)")] decimal? purchaseCost = null,
        [Description("Nuovo prezzo di vendita (opzionale)")] decimal? salePrice = null,
        [Description("Nuova unità di misura (opzionale)")] string? unit = null,
        [Description("Nuove note (opzionale)")] string? notes = null,
        [Description("Nome della categoria, per esempio Porte interne (opzionale)")] string? category = null,
        [Description("Nuovo modello (opzionale)")] string? model = null,
        [Description("Nuova finitura (opzionale)")] string? finish = null,
        [Description("Nuovo tipo di apertura (opzionale: battente, scorrevole a scomparsa, scorrevole esterno muro, a libro)")] string? opening = null,
        [Description("Nuovo fornitore (opzionale)")] string? supplier = null,
        CancellationToken ct = default)
    {
        var existing = await products.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Prodotto non trovato.");

        var categoryId = category is null ? existing.CategoryId : await ResolveCategoryIdAsync(category, ct);
        var input = new TradeProductInput(
            code ?? existing.Code,
            name ?? existing.Name,
            unit is not null ? ParseUnit(unit) : existing.Unit,
            purchaseCost ?? existing.PurchaseCost,
            salePrice ?? existing.SalePrice,
            notes ?? existing.Notes,
            categoryId,
            model ?? existing.Model,
            finish ?? existing.Finish,
            opening is null ? existing.OpeningType : ParseOpening(opening),
            supplier ?? existing.Supplier);

        await products.UpdateAsync(id, input, ct);

        var reloaded = await products.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Prodotto non trovato dopo l'aggiornamento.");

        return ToSummary(reloaded, reloaded.Category?.Name);
    }

    private async Task<string> SetTradeProductListPriceAsync(
        [Description("ID del listino prezzi")] int priceListId,
        [Description("ID del prodotto")] int productId,
        [Description("Prezzo di listino (opzionale, se omesso il prodotto viene rimosso dal listino)")] decimal? price = null,
        CancellationToken ct = default)
    {
        await products.SetListPriceAsync(priceListId, productId, price, ct);
        return price.HasValue ? "Prezzo aggiornato." : "Prezzo di listino rimosso.";
    }

    private async Task<CostSettingsSummary> GetCostSettingsAsync(
        CancellationToken ct = default)
    {
        var settings = await costSettings.GetAsync(ct);
        return new CostSettingsSummary(
            settings.LaborHourlyRate,
            settings.LaborMinutesPerPiece,
            settings.LaborMinutesPerSash,
            settings.LaborMinutesPerSquareMeter,
            settings.OverheadPercent,
            settings.MarkupPercent);
    }

    private async Task<CostSettingsSummary> UpdateCostSettingsAsync(
        [Description("Costo orario manodopera (opzionale)")] decimal? laborHourlyRate = null,
        [Description("Minuti di manodopera per pezzo (opzionale)")] decimal? laborMinutesPerPiece = null,
        [Description("Minuti di manodopera per anta (opzionale)")] decimal? laborMinutesPerSash = null,
        [Description("Minuti di manodopera per metro quadro (opzionale)")] decimal? laborMinutesPerSquareMeter = null,
        [Description("Percentuale spese generali (opzionale)")] decimal? overheadPercent = null,
        [Description("Percentuale ricarico sul costo (opzionale)")] decimal? markupPercent = null,
        CancellationToken ct = default)
    {
        var existing = await costSettings.GetAsync(ct);
        var input = new CostSettingsInput(
            laborHourlyRate ?? existing.LaborHourlyRate,
            laborMinutesPerPiece ?? existing.LaborMinutesPerPiece,
            laborMinutesPerSash ?? existing.LaborMinutesPerSash,
            laborMinutesPerSquareMeter ?? existing.LaborMinutesPerSquareMeter,
            overheadPercent ?? existing.OverheadPercent,
            markupPercent ?? existing.MarkupPercent);

        var saved = await costSettings.SaveAsync(input, ct);
        return new CostSettingsSummary(
            saved.LaborHourlyRate,
            saved.LaborMinutesPerPiece,
            saved.LaborMinutesPerSash,
            saved.LaborMinutesPerSquareMeter,
            saved.OverheadPercent,
            saved.MarkupPercent);
    }

    private async Task<int?> ResolveCategoryIdAsync(string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var all = await categories.ListAsync(ct);
        var match = all.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        if (match is null)
            throw new InvalidOperationException($"Categoria {name} non trovata.");

        return match.Id;
    }

    private static TradeProductSummary ToSummary(TradeProduct p, string? categoryName)
    {
        return new TradeProductSummary(
            p.Id,
            p.Code,
            p.Name,
            categoryName,
            UnitLabel(p.Unit),
            p.PurchaseCost,
            p.SalePrice,
            p.SalePrice == 0
                ? null
                : Math.Round((p.SalePrice - p.PurchaseCost) / p.SalePrice * 100m, 2),
            p.Model,
            p.Finish,
            p.OpeningType?.ToString(),
            p.Supplier,
            p.Notes);
    }

    private static CostUnit ParseUnit(string unit)
    {
        var normalized = unit.Trim().ToLowerInvariant();
        return normalized switch
        {
            "pz" => CostUnit.PerPiece,
            "m" => CostUnit.PerMeter,
            "kg" => CostUnit.PerKilogram,
            "m2" or "m²" => CostUnit.PerSquareMeter,
            "h" => CostUnit.PerHour,
            _ => throw new InvalidOperationException("Unità non valida: usa pz, m, kg, m2 o h."),
        };
    }

    private static string UnitLabel(CostUnit u) => u switch
    {
        CostUnit.PerPiece => "pz",
        CostUnit.PerMeter => "m",
        CostUnit.PerKilogram => "kg",
        CostUnit.PerSquareMeter => "m²",
        CostUnit.PerHour => "h",
        _ => throw new InvalidOperationException($"Unità sconosciuta: {u}"),
    };

    private static DoorOpeningType? ParseOpening(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = value.Trim().ToLowerInvariant();
        return normalized switch
        {
            "battente" or "hinged" => DoorOpeningType.Hinged,
            "scomparsa" or "scorrevole a scomparsa" or "pocketsliding" => DoorOpeningType.PocketSliding,
            "esterno muro" or "scorrevole esterno muro" or "wallsliding" => DoorOpeningType.WallSliding,
            "libro" or "a libro" or "folding" => DoorOpeningType.Folding,
            _ => throw new InvalidOperationException("Apertura non riconosciuta: usa battente, scorrevole a scomparsa, scorrevole esterno muro o a libro."),
        };
    }
}

/// <summary>
/// Margini di un documento di vendita.
/// </summary>
public sealed record DocumentMargins(
    int Id,
    string Number,
    decimal Taxable,
    decimal TotalCost,
    decimal Margin,
    decimal? MarginPercent,
    IReadOnlyList<DocumentLineMargin> Lines);

/// <summary>
/// Margini di una singola riga di documento.
/// </summary>
public sealed record DocumentLineMargin(
    int LineId,
    string Description,
    int Quantity,
    decimal NetUnitPrice,
    decimal UnitCost,
    decimal LineTotal,
    decimal LineCost,
    decimal LineMargin,
    decimal? MarginPercent);

/// <summary>
/// Riepilogo di un prodotto commercializzato.
/// </summary>
public sealed record TradeProductSummary(
    int Id,
    string Code,
    string Name,
    string? Category,
    string Unit,
    decimal PurchaseCost,
    decimal SalePrice,
    decimal? MarginPercent,
    string? Model,
    string? Finish,
    string? OpeningType,
    string? Supplier,
    string? Notes);

/// <summary>
/// Riepilogo di una categoria di prodotti commercializzati.
/// </summary>
public sealed record TradeProductCategorySummary(int Id, string Name, bool ShowsDoorFields);

/// <summary>
/// Riepilogo delle impostazioni di costo.
/// </summary>
public sealed record CostSettingsSummary(
    decimal LaborHourlyRate,
    decimal LaborMinutesPerPiece,
    decimal LaborMinutesPerSash,
    decimal LaborMinutesPerSquareMeter,
    decimal OverheadPercent,
    decimal MarkupPercent);
