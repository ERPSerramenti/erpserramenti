using System.ComponentModel;
using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Sales;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Strumenti dell'assistente per la consultazione e la gestione dei preventivi di vendita.
/// </summary>
public sealed class SalesTools(
    SalesDocumentService documents,
    ProfileService profiles,
    IClock clock) : IAssistantToolProvider
{
    /// <summary>
    /// Restituisce gli strumenti disponibili per l'area vendite.
    /// </summary>
    /// <returns>L'elenco degli strumenti da esporre al modello.</returns>
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(
                ListQuotesAsync,
                "list_quotes",
                "Elenca i preventivi di vendita, eventualmente filtrati per cliente, ordinati dal più recente."),
            AssistantToolKind.Read,
            AssistantAreas.Sales);

        yield return new AssistantTool(
            AIFunctionFactory.Create(
                GetQuoteAsync,
                "get_quote",
                "Restituisce il dettaglio di un preventivo, comprese le righe configurate e gli importi."),
            AssistantToolKind.Read,
            AssistantAreas.Sales);

        yield return new AssistantTool(
            AIFunctionFactory.Create(
                CreateQuoteAsync,
                "create_quote",
                "Crea un nuovo preventivo per un cliente; la data di default è quella odierna."),
            AssistantToolKind.Write,
            AssistantAreas.Sales);

        yield return new AssistantTool(
            AIFunctionFactory.Create(
                AddPositionAsync,
                "add_position",
                "Aggiunge a un preventivo una posizione configurata (apertura, sistema, dimensioni e vetro), selezionando i profili attivi del sistema."),
            AssistantToolKind.Write,
            AssistantAreas.Sales);

        yield return new AssistantTool(
            AIFunctionFactory.Create(
                RecalculateQuoteAsync,
                "recalculate_quote",
                "Ricalcola gli importi di un preventivo e restituisce il dettaglio aggiornato con gli eventuali avvisi."),
            AssistantToolKind.Write,
            AssistantAreas.Sales);
    }

    private async Task<IReadOnlyList<QuoteSummary>> ListQuotesAsync(
        [Description("Identificativo del cliente di filtro; se omesso elenca tutti i preventivi.")] int? customerId = null,
        CancellationToken cancellationToken = default)
    {
        var all = await documents.ListAsync(SalesDocumentKind.Quote, cancellationToken);

        var query = all.AsEnumerable();

        if (customerId is not null)
        {
            query = query.Where(document => document.CustomerId == customerId.Value);
        }

        return query
            .OrderByDescending(document => document.Date)
            .Take(30)
            .Select(MapSummary)
            .ToList();
    }

    private async Task<QuoteDetail> GetQuoteAsync(
        [Description("Identificativo del preventivo da consultare.")] int quoteId,
        CancellationToken cancellationToken = default)
    {
        var document = await documents.GetAsync(quoteId, cancellationToken)
            ?? throw new InvalidOperationException("Preventivo non trovato.");

        return MapDetail(document);
    }

    private async Task<QuoteSummary> CreateQuoteAsync(
        [Description("Identificativo del cliente a cui intestare il preventivo.")] int customerId,
        [Description("Identificativo della lista prezzi da applicare.")] int priceListId,
        [Description("Data del preventivo in formato AAAA-MM-GG; se omessa viene usata la data odierna.")] DateOnly? date = null,
        CancellationToken cancellationToken = default)
    {
        var documentDate = date ?? DateOnly.FromDateTime(clock.Now.Date);

        var document = await documents.CreateAsync(SalesDocumentKind.Quote, customerId, priceListId, documentDate, cancellationToken);

        return MapSummary(document);
    }

    private async Task<OperationResult> AddPositionAsync(
        [Description("Identificativo del preventivo su cui aggiungere la posizione.")] int quoteId,
        [Description("Descrizione testuale della posizione da inserire nel preventivo.")] string description,
        [Description("Quantità di pezzi per la posizione.")] int quantity,
        [Description("Identificativo del tipo di apertura.")] int openingTypeId,
        [Description("Identificativo del sistema serramento.")] int systemId,
        [Description("Larghezza della posizione in millimetri.")] int widthMm,
        [Description("Altezza della posizione in millimetri.")] int heightMm,
        [Description("Identificativo del vetro da applicare.")] int glassId,
        CancellationToken cancellationToken = default)
    {
        var systemProfiles = await profiles.ListBySystemAsync(systemId, includeInactive: false, cancellationToken);

        var frame = systemProfiles.FirstOrDefault(profile => profile.Role == ProfileRole.Frame)
            ?? throw new InvalidOperationException("Il sistema non ha un profilo telaio.");

        var sash = systemProfiles.FirstOrDefault(profile => profile.Role == ProfileRole.Sash);
        var glazingBead = systemProfiles.FirstOrDefault(profile => profile.Role == ProfileRole.GlazingBead);
        var mullion = systemProfiles.FirstOrDefault(profile => profile.Role == ProfileRole.Mullion)
            ?? systemProfiles.FirstOrDefault(profile => profile.Role == ProfileRole.Transom);

        var configuration = new PositionConfiguration
        {
            OpeningTypeId = openingTypeId,
            SystemId = systemId,
            WidthMm = widthMm,
            HeightMm = heightMm,
            FrameProfileId = frame.Id,
            SashProfileId = sash?.Id,
            GlazingBeadProfileId = glazingBead?.Id,
            MullionProfileId = mullion?.Id,
            GlassId = glassId,
        };

        var warnings = await documents.AddConfiguredLineAsync(quoteId, description, quantity, configuration, cancellationToken);

        return new OperationResult(true, warnings);
    }

    private async Task<RecalculateResult> RecalculateQuoteAsync(
        [Description("Identificativo del preventivo da ricalcolare.")] int quoteId,
        CancellationToken cancellationToken = default)
    {
        var warnings = await documents.RecalculateAsync(quoteId, cancellationToken);

        var document = await documents.GetAsync(quoteId, cancellationToken)
            ?? throw new InvalidOperationException("Preventivo non trovato.");

        return new RecalculateResult(MapDetail(document), warnings);
    }

    private static QuoteSummary MapSummary(SalesDocument document) =>
        new(
            document.Id,
            document.DisplayNumber,
            document.Date,
            document.CustomerId,
            document.Reference,
            SalesDocument.StatusLabel(document.Status));

    private static QuoteDetail MapDetail(SalesDocument document) =>
        new(
            document.Id,
            document.DisplayNumber,
            document.Date,
            document.CustomerId,
            SalesDocument.StatusLabel(document.Status),
            document.Lines
                .OrderBy(line => line.Sequence)
                .Select(line => new QuoteLineSummary(
                    line.Id,
                    line.Sequence,
                    line.Description,
                    line.Quantity,
                    line.NetUnitPrice,
                    line.LineTotal))
                .ToList(),
            document.Taxable,
            document.VatAmount,
            document.Total);
}

/// <summary>
/// Sintesi di un preventivo di vendita.
/// </summary>
public sealed record QuoteSummary(
    int Id,
    string Number,
    DateOnly Date,
    int CustomerId,
    string? Reference,
    string Status);

/// <summary>
/// Dettaglio di un preventivo di vendita con le sue righe.
/// </summary>
public sealed record QuoteDetail(
    int Id,
    string Number,
    DateOnly Date,
    int CustomerId,
    string Status,
    IReadOnlyList<QuoteLineSummary> Lines,
    decimal Taxable,
    decimal VatAmount,
    decimal Total);

/// <summary>
/// Sintesi di una riga di preventivo.
/// </summary>
public sealed record QuoteLineSummary(
    int Id,
    int Sequence,
    string Description,
    int Quantity,
    decimal NetUnitPrice,
    decimal LineTotal);

/// <summary>
/// Esito di un'operazione di scrittura sugli strumenti dell'assistente.
/// </summary>
public sealed record OperationResult(
    bool Ok,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Esito del ricalcolo di un preventivo.
/// </summary>
public sealed record RecalculateResult(
    QuoteDetail Quote,
    IReadOnlyList<string> Warnings);
