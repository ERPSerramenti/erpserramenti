using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Documento di vendita (preventivo o ordine): aggregato principale con righe e totali.
/// </summary>
public class SalesDocument : Entity
{
    private readonly List<SalesDocumentLine> _lines = [];

    /// <summary>Tipologia del documento.</summary>
    public SalesDocumentKind Kind { get; private set; }

    /// <summary>Anno del documento.</summary>
    public int Year { get; private set; }

    /// <summary>Numero progressivo del documento.</summary>
    public int Number { get; private set; }

    /// <summary>Data del documento.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Identificatore del cliente.</summary>
    public int CustomerId { get; private set; }

    /// <summary>Identificatore del listino di vendita.</summary>
    public int PriceListId { get; private set; }

    /// <summary>Stato del documento.</summary>
    public SalesDocumentStatus Status { get; private set; }

    /// <summary>Riferimento esterno (opzionale).</summary>
    public string? Reference { get; private set; }

    /// <summary>Note libere (opzionale).</summary>
    public string? Notes { get; private set; }

    /// <summary>Sconto percentuale sull'intero documento (0..100).</summary>
    public decimal DiscountPercent { get; private set; }

    /// <summary>Aliquota IVA (0..100, default 22).</summary>
    public decimal VatRate { get; private set; }

    /// <summary>Identificatore del documento di origine (opzionale).</summary>
    public int? SourceDocumentId { get; private set; }

    /// <summary>Collezione delle righe del documento.</summary>
    public IReadOnlyList<SalesDocumentLine> Lines => _lines.OrderBy(l => l.Sequence).ToList().AsReadOnly();

    /// <summary>Numero visualizzato (es. P2025/0001 o O2025/0001).</summary>
    public string DisplayNumber => $"{(Kind == SalesDocumentKind.Quote ? "P" : "O")}{Year}/{Number:D4}";

    /// <summary>Totale delle righe al netto degli sconti di riga.</summary>
    public decimal LinesTotal => _lines.Sum(l => l.LineTotal);

    /// <summary>Importo dello sconto sul documento.</summary>
    public decimal DiscountAmount =>
        Math.Round(LinesTotal * DiscountPercent / 100m, 2, MidpointRounding.AwayFromZero);

    /// <summary>Imponibile (LinesTotal - DiscountAmount).</summary>
    public decimal Taxable => LinesTotal - DiscountAmount;

    /// <summary>Importo IVA.</summary>
    public decimal VatAmount =>
        Math.Round(Taxable * VatRate / 100m, 2, MidpointRounding.AwayFromZero);

    /// <summary>Totale documento (imponibile + IVA).</summary>
    public decimal Total => Taxable + VatAmount;

    /// <summary>Totale costo delle righe.</summary>
    public decimal TotalCost => _lines.Sum(l => l.LineCost);

    /// <summary>Margine (imponibile - costo totale).</summary>
    public decimal Margin => Taxable - TotalCost;

    /// <summary>Percentuale di margine (null se imponibile zero).</summary>
    public decimal? MarginPercent =>
        Taxable == 0
            ? null
            : Math.Round(Margin / Taxable * 100m, 2, MidpointRounding.AwayFromZero);

    /// <summary>Costruttore privato per EF Core.</summary>
    private SalesDocument() { }

    /// <summary>
    /// Crea un nuovo documento di vendita.
    /// </summary>
    /// <param name="kind">Tipologia del documento.</param>
    /// <param name="year">Anno del documento.</param>
    /// <param name="number">Numero progressivo (deve essere > 0).</param>
    /// <param name="date">Data del documento.</param>
    /// <param name="customerId">Identificatore del cliente.</param>
    /// <param name="priceListId">Identificatore del listino di vendita.</param>
    /// <exception cref="DomainException">Se il numero non è positivo.</exception>
    public SalesDocument(SalesDocumentKind kind, int year, int number, DateOnly date,
        int customerId, int priceListId)
    {
        if (number <= 0)
            throw new DomainException("Il numero del documento deve essere positivo.");
        Kind = kind;
        Year = year;
        Number = number;
        Date = date;
        CustomerId = customerId;
        PriceListId = priceListId;
        Status = SalesDocumentStatus.Draft;
        VatRate = 22m;
    }

    /// <summary>
    /// Aggiorna i dati del documento (solo in stato bozza).
    /// </summary>
    /// <param name="date">Data del documento.</param>
    /// <param name="customerId">Identificatore del cliente.</param>
    /// <param name="priceListId">Identificatore del listino.</param>
    /// <param name="reference">Riferimento esterno (opzionale).</param>
    /// <param name="notes">Note libere (opzionale).</param>
    /// <param name="discountPercent">Sconto percentuale (0..100).</param>
    /// <param name="vatRate">Aliquota IVA (0..100).</param>
    /// <exception cref="DomainException">Se il documento non è in bozza o i parametri non sono validi.</exception>
    public void Update(DateOnly date, int customerId, int priceListId,
        string? reference, string? notes, decimal discountPercent, decimal vatRate)
    {
        EnsureDraft();
        if (discountPercent < 0 || discountPercent > 100)
            throw new DomainException("Lo sconto percentuale deve essere tra 0 e 100.");
        if (vatRate < 0 || vatRate > 100)
            throw new DomainException("L'aliquota IVA deve essere tra 0 e 100.");
        Date = date;
        CustomerId = customerId;
        PriceListId = priceListId;
        Reference = reference?.Trim();
        Notes = notes?.Trim();
        DiscountPercent = discountPercent;
        VatRate = vatRate;
    }

    /// <summary>
    /// Aggiunge una riga al documento (solo in stato bozza).
    /// </summary>
    /// <param name="description">Descrizione (obbligatoria, max 500 caratteri).</param>
    /// <param name="quantity">Quantità (deve essere > 0).</param>
    /// <param name="configuration">Configurazione della posizione (opzionale).</param>
    /// <param name="unitPrice">Prezzo unitario (>= 0).</param>
    /// <param name="unitCost">Costo unitario (>= 0).</param>
    /// <returns>La riga creata.</returns>
    /// <exception cref="DomainException">Se il documento non è in bozza o i parametri non sono validi.</exception>
    public SalesDocumentLine AddLine(string description, int quantity,
        PositionConfiguration? configuration, decimal unitPrice, decimal unitCost)
    {
        EnsureDraft();
        var sequence = _lines.Count > 0 ? _lines.Max(l => l.Sequence) + 1 : 1;
        var line = new SalesDocumentLine(sequence, description, quantity, configuration, unitPrice, unitCost);
        _lines.Add(line);
        return line;
    }

    /// <summary>
    /// Aggiorna una riga del documento (solo in stato bozza).
    /// </summary>
    /// <param name="lineId">Identificatore della riga.</param>
    /// <param name="description">Descrizione (obbligatoria, max 500 caratteri).</param>
    /// <param name="quantity">Quantità (deve essere > 0).</param>
    /// <param name="configuration">Configurazione della posizione (opzionale).</param>
    /// <param name="discountPercent">Sconto percentuale (0..100).</param>
    /// <exception cref="DomainException">Se il documento non è in bozza o la riga non esiste.</exception>
    public void UpdateLine(int lineId, string description, int quantity,
        PositionConfiguration? configuration, decimal discountPercent)
    {
        EnsureDraft();
        var line = FindLine(lineId);
        line.Update(description, quantity, configuration, discountPercent);
    }

    /// <summary>
    /// Imposta i prezzi di una riga (solo in stato bozza).
    /// </summary>
    /// <param name="lineId">Identificatore della riga.</param>
    /// <param name="unitPrice">Prezzo unitario (>= 0).</param>
    /// <param name="unitCost">Costo unitario (>= 0).</param>
    /// <exception cref="DomainException">Se il documento non è in bozza o la riga non esiste.</exception>
    public void SetLinePricing(int lineId, decimal unitPrice, decimal unitCost)
    {
        EnsureDraft();
        var line = FindLine(lineId);
        line.SetPricing(unitPrice, unitCost);
    }

    /// <summary>
    /// Collega o scollega un prodotto commercializzato a una riga del documento.
    /// </summary>
    /// <param name="lineId">Identificativo della riga.</param>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato, o null per scollegare.</param>
    public void SetLineProduct(int lineId, int? tradeProductId)
    {
        EnsureDraft();
        FindLine(lineId).SetTradeProduct(tradeProductId);
    }

    /// <summary>
    /// Rimuove una riga dal documento e rinumera i progressivi (solo in stato bozza).
    /// </summary>
    /// <param name="lineId">Identificatore della riga da rimuovere.</param>
    /// <exception cref="DomainException">Se il documento non è in bozza o la riga non esiste.</exception>
    public void RemoveLine(int lineId)
    {
        EnsureDraft();
        var line = FindLine(lineId);
        _lines.Remove(line);
        RenumberSequences();
    }

    /// <summary>
    /// Sposta una riga in alto o in basso scambiando il progressivo con la riga adiacente (solo in stato bozza).
    /// </summary>
    /// <param name="lineId">Identificatore della riga da spostare.</param>
    /// <param name="delta">Scostamento: -1 per salire, +1 per scendere.</param>
    /// <exception cref="DomainException">Se il documento non è in bozza, la riga non esiste o lo spostamento non è possibile.</exception>
    public void MoveLine(int lineId, int delta)
    {
        EnsureDraft();
        var line = FindLine(lineId);
        var targetSequence = line.Sequence + delta;
        var target = _lines.FirstOrDefault(l => l.Sequence == targetSequence)
            ?? throw new DomainException("Non è possibile spostare la riga in questa posizione.");

        var temp = line.Sequence;
        line.SetSequence(target.Sequence);
        target.SetSequence(temp);
    }

    /// <summary>
    /// Emette il documento (da bozza a emesso).
    /// </summary>
    /// <exception cref="DomainException">Se il documento non è in bozza o non ha righe.</exception>
    public void Issue()
    {
        if (Status != SalesDocumentStatus.Draft)
            throw new DomainException("Il documento non è in bozza.");
        if (_lines.Count == 0)
            throw new DomainException("Il documento deve avere almeno una riga.");
        Status = SalesDocumentStatus.Issued;
    }

    /// <summary>
    /// Accetta il documento (solo preventivi emessi).
    /// </summary>
    /// <exception cref="DomainException">Se il documento non è un preventivo emesso.</exception>
    public void Accept()
    {
        if (Kind != SalesDocumentKind.Quote)
            throw new DomainException("Solo i preventivi possono essere accettati.");
        if (Status != SalesDocumentStatus.Issued)
            throw new DomainException("Il preventivo deve essere emesso per essere accettato.");
        Status = SalesDocumentStatus.Accepted;
    }

    /// <summary>
    /// Rifiuta il documento (solo preventivi emessi).
    /// </summary>
    /// <exception cref="DomainException">Se il documento non è un preventivo emesso.</exception>
    public void Reject()
    {
        if (Kind != SalesDocumentKind.Quote)
            throw new DomainException("Solo i preventivi possono essere rifiutati.");
        if (Status != SalesDocumentStatus.Issued)
            throw new DomainException("Il preventivo deve essere emesso per essere rifiutato.");
        Status = SalesDocumentStatus.Rejected;
    }

    /// <summary>
    /// Annulla il documento (da qualsiasi stato tranne annullato).
    /// </summary>
    /// <exception cref="DomainException">Se il documento è già annullato.</exception>
    public void Cancel()
    {
        if (Status == SalesDocumentStatus.Cancelled)
            throw new DomainException("Il documento è già annullato.");
        Status = SalesDocumentStatus.Cancelled;
    }

    /// <summary>
    /// Riapre il documento (da emesso o rifiutato a bozza).
    /// </summary>
    /// <exception cref="DomainException">Se il documento non è emesso o rifiutato.</exception>
    public void Reopen()
    {
        if (Status != SalesDocumentStatus.Issued && Status != SalesDocumentStatus.Rejected
            && Status != SalesDocumentStatus.Accepted)
            throw new DomainException("Il documento può essere riaperto solo se emesso, accettato o rifiutato.");
        Status = SalesDocumentStatus.Draft;
    }

    /// <summary>
    /// Crea un ordine a partire da un preventivo accettato.
    /// </summary>
    /// <param name="quote">Il preventivo accettato.</param>
    /// <param name="year">Anno del nuovo ordine.</param>
    /// <param name="number">Numero del nuovo ordine.</param>
    /// <param name="date">Data del nuovo ordine.</param>
    /// <returns>Il nuovo ordine creato.</returns>
    /// <exception cref="DomainException">Se il documento non è un preventivo accettato.</exception>
    public static SalesDocument CreateOrderFrom(SalesDocument quote, int year, int number, DateOnly date)
    {
        if (quote.Kind != SalesDocumentKind.Quote)
            throw new DomainException("Il documento di origine deve essere un preventivo.");
        if (quote.Status != SalesDocumentStatus.Accepted)
            throw new DomainException("Il preventivo deve essere accettato per creare un ordine.");

        var order = new SalesDocument(SalesDocumentKind.Order, year, number, date,
            quote.CustomerId, quote.PriceListId);
        order.Reference = quote.Reference;
        order.Notes = quote.Notes;
        order.DiscountPercent = quote.DiscountPercent;
        order.VatRate = quote.VatRate;
        order.SourceDocumentId = quote.Id;

        foreach (var line in quote.Lines)
        {
            var newLine = new SalesDocumentLine(line.Sequence, line.Description, line.Quantity,
                line.Configuration, line.UnitPrice, line.UnitCost);
            newLine.Update(line.Description, line.Quantity, line.Configuration, line.DiscountPercent);
            newLine.SetTradeProduct(line.TradeProductId);
            order._lines.Add(newLine);
        }

        return order;
    }

    private void EnsureDraft()
    {
        if (Status == SalesDocumentStatus.Draft)
            return;

        throw new DomainException(Status switch
        {
            SalesDocumentStatus.Cancelled => "Il documento è annullato e non si può modificare.",
            SalesDocumentStatus.Accepted when Kind == SalesDocumentKind.Quote =>
                "Il preventivo è accettato: premi \"Riapri\" per modificarlo. Se è già diventato un ordine, modifica l'ordine.",
            _ => $"Il documento è {StatusLabel(Status)}: premi \"Riapri\" per rimetterlo in bozza e modificarlo."
        });
    }

    /// <summary>Nome dello stato come si legge nei messaggi.</summary>
    public static string StatusLabel(SalesDocumentStatus status) => status switch
    {
        SalesDocumentStatus.Draft => "in bozza",
        SalesDocumentStatus.Issued => "emesso",
        SalesDocumentStatus.Accepted => "accettato",
        SalesDocumentStatus.Rejected => "rifiutato",
        SalesDocumentStatus.Cancelled => "annullato",
        _ => status.ToString()
    };

    private SalesDocumentLine FindLine(int lineId)
    {
        return _lines.FirstOrDefault(l => l.Id == lineId)
            ?? throw new DomainException("Riga del documento non trovata.");
    }

    private void RenumberSequences()
    {
        var sorted = _lines.OrderBy(l => l.Sequence).ToList();
        for (var i = 0; i < sorted.Count; i++)
        {
            sorted[i].SetSequence(i + 1);
        }
    }
}
