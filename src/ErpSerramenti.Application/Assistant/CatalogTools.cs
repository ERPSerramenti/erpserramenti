using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using Microsoft.Extensions.AI;
using System.ComponentModel;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Provider di strumenti per la consultazione del catalogo articoli e vetri.
/// </summary>
public sealed class CatalogTools(ArticleService articleService, GlassService glassService) : IAssistantToolProvider
{
    /// <inheritdoc />
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(SearchArticlesAsync, "search_articles", "Cerca articoli di catalogo attivi per testo e categoria"),
            AssistantToolKind.Read,
            AssistantAreas.Catalog);

        yield return new AssistantTool(
            AIFunctionFactory.Create(SearchGlassesAsync, "search_glasses", "Cerca vetri di catalogo attivi per testo"),
            AssistantToolKind.Read,
            AssistantAreas.Catalog);
    }

    /// <summary>
    /// Cerca articoli attivi filtrando per testo e categoria opzionale.
    /// </summary>
    public async Task<IReadOnlyList<ArticleSummary>> SearchArticlesAsync(
        [Description("Testo di ricerca per codice o descrizione")] string? text = null,
        [Description("Categoria dell'articolo")] ArticleCategory? category = null,
        CancellationToken ct = default)
    {
        var results = await articleService.ListAsync(category, false, ct);

        if (!string.IsNullOrWhiteSpace(text))
        {
            results = results
                .Where(a => a.Code.Contains(text, StringComparison.OrdinalIgnoreCase)
                         || a.Description.Contains(text, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return results.Take(30).Select(a => new ArticleSummary(a.Id, a.Code, a.Description, a.Category, a.Unit)).ToList();
    }

    /// <summary>
    /// Cerca vetri attivi filtrando per testo opzionale.
    /// </summary>
    public async Task<IReadOnlyList<GlassSummary>> SearchGlassesAsync(
        [Description("Testo di ricerca per codice o descrizione")] string? text = null,
        CancellationToken ct = default)
    {
        var results = await glassService.ListAsync(false, ct);

        if (!string.IsNullOrWhiteSpace(text))
        {
            results = results
                .Where(g => g.Code.Contains(text, StringComparison.OrdinalIgnoreCase)
                         || g.Description.Contains(text, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return results.Take(30).Select(g => new GlassSummary(g.Id, g.Code, g.Description, g.ThicknessMm, g.Ug)).ToList();
    }
}

/// <summary>
/// Riepilogo sintetico di un articolo di catalogo.
/// </summary>
public sealed record ArticleSummary(int Id, string Code, string Description, ArticleCategory Category, CostUnit Unit);

/// <summary>
/// Riepilogo sintetico di un vetro di catalogo.
/// </summary>
public sealed record GlassSummary(int Id, string Code, string Description, decimal ThicknessMm, decimal? Ug);
