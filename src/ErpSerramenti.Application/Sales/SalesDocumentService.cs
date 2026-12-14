using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio applicativo per la gestione dei documenti di vendita.
/// </summary>
public sealed class SalesDocumentService
{
    private readonly ErpSerramenti.Application.Catalog.ICostSettingsRepository? costSettings;
    private readonly ISalesDocumentRepository documents;
    private readonly PositionPricingService pricing;
    private readonly PositionCalculationService calculation;
    private readonly IClock clock;

    /// <summary>
    /// Costruttore del servizio documenti di vendita.
    /// </summary>
    /// <param name="documents">Repository dei documenti di vendita.</param>
    /// <param name="pricing">Servizio di calcolo dei prezzi.</param>
    /// <param name="calculation">Servizio di calcolo delle posizioni.</param>
    /// <param name="clock">Orologio di sistema.</param>
    public SalesDocumentService(
        ISalesDocumentRepository documents,
        PositionPricingService pricing,
        PositionCalculationService calculation,
        IClock clock,
        ErpSerramenti.Application.Catalog.ICostSettingsRepository? costSettings = null)
    {
        this.costSettings = costSettings;
        this.documents = documents;
        this.pricing = pricing;
        this.calculation = calculation;
        this.clock = clock;
    }

    /// <summary>
    /// Elenca i documenti di vendita, opzionalmente filtrati per tipo.
    /// </summary>
    /// <param name="kind">Tipo di documento da filtrare.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei documenti di vendita.</returns>
    public Task<IReadOnlyList<SalesDocument>> ListAsync(SalesDocumentKind? kind, CancellationToken ct)
        => documents.ListAsync(kind, ct);

    /// <summary>
    /// Ottiene un documento di vendita per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il documento, o null se non trovato.</returns>
    public Task<SalesDocument?> GetAsync(int id, CancellationToken ct)
        => documents.GetAsync(id, ct);

    /// <summary>
    /// Crea un nuovo documento di vendita.
    /// </summary>
    /// <param name="kind">Tipo di documento.</param>
    /// <param name="customerId">Identificativo del cliente.</param>
    /// <param name="priceListId">Identificativo del listino.</param>
    /// <param name="date">Data del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il documento creato.</returns>
    public async Task<SalesDocument> CreateAsync(
        SalesDocumentKind kind,
        int customerId,
        int priceListId,
        DateOnly date,
        CancellationToken ct)
    {
        var year = date.Year;
        var number = await documents.NextNumberAsync(kind, year, ct);

        var document = new SalesDocument(kind, year, number, date, customerId, priceListId);

        await documents.AddAsync(document, ct);
        await documents.SaveChangesAsync(ct);

        return document;
    }

    /// <summary>
    /// Aggiorna un documento di vendita esistente.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="date">Data del documento.</param>
    /// <param name="customerId">Identificativo del cliente.</param>
    /// <param name="priceListId">Identificativo del listino.</param>
    /// <param name="reference">Riferimento opzionale.</param>
    /// <param name="notes">Note opzionali.</param>
    /// <param name="discountPercent">Percentuale di sconto.</param>
    /// <param name="vatRate">Aliquota IVA.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il documento aggiornato.</returns>
    /// <exception cref="DomainException">Se il documento non esiste.</exception>
    public async Task<SalesDocument> UpdateAsync(
        int id,
        DateOnly date,
        int customerId,
        int priceListId,
        string? reference,
        string? notes,
        decimal discountPercent,
        decimal vatRate,
        CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.Update(date, customerId, priceListId, reference, notes, discountPercent, vatRate);

        await documents.SaveChangesAsync(ct);

        return document;
    }

    /// <summary>
    /// Aggiunge una riga libera a un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="description">Descrizione della riga.</param>
    /// <param name="quantity">Quantità.</param>
    /// <param name="unitPrice">Prezzo unitario.</param>
    /// <param name="unitCost">Costo unitario.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il documento aggiornato.</returns>
    /// <exception cref="DomainException">Se il documento non esiste.</exception>
    public async Task<SalesDocument> AddFreeLineAsync(
        int id,
        string description,
        int quantity,
        decimal unitPrice,
        decimal unitCost,
        CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.AddLine(description, quantity, null, unitPrice, unitCost);

        await documents.SaveChangesAsync(ct);

        return document;
    }

    /// <summary>
    /// Aggiunge una riga configurata a un documento di vendita, calcolando prezzo e costo.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="description">Descrizione della riga.</param>
    /// <param name="quantity">Quantità.</param>
    /// <param name="configuration">Configurazione della posizione.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le avvertenze generate durante il calcolo.</returns>
    /// <exception cref="DomainException">Se il documento non esiste o la configurazione non è valida.</exception>
    public async Task<IReadOnlyList<string>> AddConfiguredLineAsync(
        int id,
        string description,
        int quantity,
        PositionConfiguration configuration,
        CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        configuration.Validate();

        var (unitPrice, unitCost, warnings) = await PriceAndCostAsync(document, configuration, ct);

        document.AddLine(description, quantity, configuration, unitPrice, unitCost);

        await documents.SaveChangesAsync(ct);

        return warnings;
    }

    /// <summary>
    /// Aggiorna una riga di un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="lineId">Identificativo della riga.</param>
    /// <param name="description">Descrizione della riga.</param>
    /// <param name="quantity">Quantità.</param>
    /// <param name="configuration">Configurazione opzionale; se non null ricalcola prezzo e costo.</param>
    /// <param name="discountPercent">Percentuale di sconto sulla riga.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le avvertenze generate durante il ricalcolo, se applicato.</returns>
    /// <exception cref="DomainException">Se il documento non esiste.</exception>
    public async Task<IReadOnlyList<string>> UpdateLineAsync(
        int id,
        int lineId,
        string description,
        int quantity,
        PositionConfiguration? configuration,
        decimal discountPercent,
        CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.UpdateLine(lineId, description, quantity, configuration, discountPercent);

        IReadOnlyList<string> warnings = [];

        if (configuration is not null)
        {
            configuration.Validate();

            var (unitPrice, unitCost, calcWarnings) = await PriceAndCostAsync(document, configuration, ct);

            document.SetLinePricing(lineId, unitPrice, unitCost);

            warnings = calcWarnings;
        }

        await documents.SaveChangesAsync(ct);

        return warnings;
    }

    /// <summary>
    /// Collega o scollega un prodotto commercializzato a una riga del documento.
    /// </summary>
    /// <param name="id">Identificativo del documento di vendita.</param>
    /// <param name="lineId">Identificativo della riga.</param>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato, o null per scollegare.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task SetLineProductAsync(int id, int lineId, int? tradeProductId, CancellationToken ct)
    {
        var doc = await GetOrThrowAsync(id, ct);
        doc.SetLineProduct(lineId, tradeProductId);
        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Imposta manualmente il prezzo e il costo di una riga.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="lineId">Identificativo della riga.</param>
    /// <param name="unitPrice">Prezzo unitario.</param>
    /// <param name="unitCost">Costo unitario.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste.</exception>
    public async Task SetLinePriceAsync(
        int id,
        int lineId,
        decimal unitPrice,
        decimal unitCost,
        CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.SetLinePricing(lineId, unitPrice, unitCost);

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Rimuove una riga da un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="lineId">Identificativo della riga.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste.</exception>
    public async Task RemoveLineAsync(int id, int lineId, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.RemoveLine(lineId);

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Sposta una riga in una posizione diversa nel documento.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="lineId">Identificativo della riga.</param>
    /// <param name="delta">Scostamento posizione.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste.</exception>
    public async Task MoveLineAsync(int id, int lineId, int delta, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.MoveLine(lineId, delta);

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Ricalcola prezzo e costo di tutte le righe configurate del documento.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Le avvertenze generate durante il ricalcolo.</returns>
    /// <exception cref="DomainException">Se il documento non esiste.</exception>
    public async Task<IReadOnlyList<string>> RecalculateAsync(int id, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        var allWarnings = new List<string>();

        foreach (var line in document.Lines)
        {
            if (line.Configuration is null)
            {
                continue;
            }

            var (unitPrice, unitCost, warnings) = await PriceAndCostAsync(document, line.Configuration, ct);

            document.SetLinePricing(line.Id, unitPrice, unitCost);

            allWarnings.AddRange(warnings);
        }

        await documents.SaveChangesAsync(ct);

        return allWarnings;
    }

    /// <summary>
    /// Emette un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste o non è in stato valido.</exception>
    public async Task IssueAsync(int id, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.Issue();

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Accetta un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste o non è in stato valido.</exception>
    public async Task AcceptAsync(int id, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.Accept();

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Rifiuta un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste o non è in stato valido.</exception>
    public async Task RejectAsync(int id, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.Reject();

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Annulla un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste o non è in stato valido.</exception>
    public async Task CancelAsync(int id, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        document.Cancel();

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Riapre un documento di vendita.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste o non è in stato valido.</exception>
    public async Task ReopenAsync(int id, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        // Un preventivo già diventato ordine non si riapre: le modifiche vanno sull'ordine.
        if (document.Kind == SalesDocumentKind.Quote)
        {
            var order = (await documents.ListAsync(SalesDocumentKind.Order, ct))
                .FirstOrDefault(o => o.SourceDocumentId == document.Id && o.Status != SalesDocumentStatus.Cancelled);
            if (order is not null)
                throw new DomainException($"Questo preventivo è già diventato l'ordine {order.DisplayNumber}: le modifiche vanno fatte sull'ordine.");
        }

        document.Reopen();

        await documents.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Crea un ordine di vendita a partire da un preventivo esistente.
    /// </summary>
    /// <param name="quoteId">Identificativo del preventivo di origine.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il nuovo ordine di vendita.</returns>
    /// <exception cref="DomainException">Se il preventivo non esiste.</exception>
    public async Task<SalesDocument> CreateOrderFromQuoteAsync(int quoteId, CancellationToken ct)
    {
        var quote = await GetOrThrowAsync(quoteId, ct);

        if (quote.Kind != SalesDocumentKind.Quote)
            throw new DomainException("Il documento di origine deve essere un preventivo.");

        // Un preventivo diventa ordine una volta sola (gli ordini annullati non contano).
        var existing = (await documents.ListAsync(SalesDocumentKind.Order, ct))
            .FirstOrDefault(o => o.SourceDocumentId == quote.Id && o.Status != SalesDocumentStatus.Cancelled);
        if (existing is not null)
            throw new DomainException($"Da questo preventivo è già stato creato l'ordine {existing.DisplayNumber}.");

        // Trasformarlo in ordine vuol dire che il cliente l'ha accettato: se serve lo emette e lo accetta.
        if (quote.Status == SalesDocumentStatus.Draft)
            quote.Issue();
        if (quote.Status == SalesDocumentStatus.Issued)
            quote.Accept();

        var date = DateOnly.FromDateTime(clock.Now.LocalDateTime);
        var number = await documents.NextNumberAsync(SalesDocumentKind.Order, date.Year, ct);

        var order = SalesDocument.CreateOrderFrom(quote, date.Year, number, date);

        await documents.AddAsync(order, ct);
        await documents.SaveChangesAsync(ct);

        return order;
    }

    /// <summary>
    /// Elimina un documento di vendita. Solo i documenti in bozza possono essere eliminati.
    /// </summary>
    /// <param name="id">Identificativo del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il documento non esiste o non è in bozza.</exception>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var document = await GetOrThrowAsync(id, ct);

        if (document.Status != SalesDocumentStatus.Draft)
        {
            throw new DomainException("Si possono eliminare solo documenti in bozza.");
        }

        documents.Remove(document);
        await documents.SaveChangesAsync(ct);
    }

    private async Task<SalesDocument> GetOrThrowAsync(int id, CancellationToken ct)
        => await documents.GetAsync(id, ct)
            ?? throw new DomainException("Documento non trovato.");

    private async Task<(decimal unitPrice, decimal unitCost, List<string> warnings)> PriceAndCostAsync(
        SalesDocument doc,
        PositionConfiguration c,
        CancellationToken ct)
    {
        // Senza un prezzo a listino la posizione si salva lo stesso, con prezzo 0 e un avviso.
        decimal unitPrice;
        string? priceWarning = null;
        try
        {
            var price = await pricing.PriceAsync(
                doc.PriceListId,
                c.OpeningTypeId,
                c.SystemId,
                c.WidthMm,
                c.MaxHeightMm,
                c.FinishId,
                c.AccessoryIds,
                c.OptionValueIds,
                c.EffectiveShape,
                ct,
                c.GlassId);
            unitPrice = price.Total;
        }
        catch (DomainException ex)
        {
            unitPrice = 0m;
            priceWarning = $"Prezzo 0: {ex.Message.TrimEnd('.')}. Puoi scriverlo a mano nella riga.";
        }

        var calc = await calculation.CalculateAsync(
            c.ToRequest(doc.Date),
            ct);

        var unitCost = calc.MaterialCost;

        // Misura o tipologia senza prezzo a listino: se c'è un ricarico, il prezzo viene dal costo.
        if (priceWarning is not null && costSettings is not null
            && await costSettings.GetAsync(ct) is { } settings
            && settings.MarkupPriceFor(unitCost) is decimal markupPrice)
        {
            unitPrice = markupPrice;
            priceWarning = $"Prezzo dal costo con ricarico del {settings.MarkupPercent:0.##}%: la misura o la tipologia non è nel listino.";
        }

        var warnings = calc.Warnings.ToList();
        if (priceWarning is not null)
            warnings.Insert(0, priceWarning);

        return (unitPrice, unitCost, warnings);
    }
}
