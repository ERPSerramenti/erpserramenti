using System.ComponentModel;
using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Sales;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Strumenti AI per la gestione dei listini prezzi.
/// </summary>
public sealed class PriceListTools(
    PriceListService priceLists,
    IClock clock) : IAssistantToolProvider
{
    /// <inheritdoc />
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(ListPriceListsAsync, "list_price_lists", "Elenca i listini prezzi attivi, con filtro opzionale per testo su codice o nome."),
            AssistantToolKind.Read,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(CreatePriceListAsync, "create_price_list", "Crea un nuovo listino prezzi con codice, nome, data di validità e note opzionali."),
            AssistantToolKind.Write,
            AssistantAreas.PriceLists);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdatePriceListAsync, "update_price_list", "Aggiorna un listino prezzi esistente sostituendo solo i parametri specificati."),
            AssistantToolKind.Write,
            AssistantAreas.PriceLists);
    }

    private async Task<IReadOnlyList<PriceListSummary>> ListPriceListsAsync(
        [Description("Testo da cercare nel codice o nel nome del listino")] string? text = null,
        CancellationToken ct = default)
    {
        var all = await priceLists.ListAsync(includeInactive: false, ct);
        var filtered = all
            .Where(pl => string.IsNullOrEmpty(text)
                || pl.Code.Contains(text, StringComparison.OrdinalIgnoreCase)
                || pl.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Take(30)
            .Select(pl => new PriceListSummary(pl.Id, pl.Code, pl.Name, pl.ValidFrom, pl.Notes))
            .ToList();
        return filtered;
    }

    private async Task<PriceListSummary> CreatePriceListAsync(
        [Description("Codice del listino")] string code,
        [Description("Nome del listino")] string name,
        [Description("Data di validità (formato yyyy-MM-dd). Se omessa viene usata la data odierna")] DateOnly? validFrom = null,
        [Description("Note del listino")] string? notes = null,
        CancellationToken ct = default)
    {
        var effectiveDate = validFrom ?? DateOnly.FromDateTime(clock.Now.DateTime);
        var result = await priceLists.CreateAsync(code, name, effectiveDate, notes, ct);
        return new PriceListSummary(result.Id, result.Code, result.Name, result.ValidFrom, result.Notes);
    }

    private async Task<PriceListSummary> UpdatePriceListAsync(
        [Description("ID del listino da aggiornare")] int id,
        [Description("Nuovo codice (opzionale)")] string? code = null,
        [Description("Nuovo nome (opzionale)")] string? name = null,
        [Description("Nuova data di validità (opzionale)")] DateOnly? validFrom = null,
        [Description("Nuove note (opzionale)")] string? notes = null,
        CancellationToken ct = default)
    {
        var existing = await priceLists.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Listino non trovato.");

        var result = await priceLists.UpdateAsync(
            id,
            code ?? existing.Code,
            name ?? existing.Name,
            validFrom ?? existing.ValidFrom,
            notes ?? existing.Notes,
            ct);

        return new PriceListSummary(result.Id, result.Code, result.Name, result.ValidFrom, result.Notes);
    }
}

/// <summary>
/// Riepilogo di un listino prezzi.
/// </summary>
public sealed record PriceListSummary(
    int Id,
    string Code,
    string Name,
    DateOnly ValidFrom,
    string? Notes);
