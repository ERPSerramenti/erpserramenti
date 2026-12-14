using ErpSerramenti.Application.Organization;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio per la generazione PDF dei documenti di vendita.
/// </summary>
public sealed class SalesDocumentPrintService
{
    private readonly ISalesDocumentRepository _documents;
    private readonly IPartyRepository _parties;
    private readonly ICompanyProfileReader _company;
    private readonly ISalesDocumentPdfRenderer _renderer;
    private readonly PositionPrintDetailBuilder _positions;
    private readonly ITradeProductImageRepository _images;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="SalesDocumentPrintService"/>.
    /// </summary>
    public SalesDocumentPrintService(
        ISalesDocumentRepository documents,
        IPartyRepository parties,
        ICompanyProfileReader company,
        ISalesDocumentPdfRenderer renderer,
        PositionPrintDetailBuilder positions,
        ITradeProductImageRepository images)
    {
        _positions = positions;
        _documents = documents;
        _parties = parties;
        _company = company;
        _renderer = renderer;
        _images = images;
    }

    /// <summary>
    /// Genera il PDF del documento di vendita specificato.
    /// </summary>
    /// <param name="documentId">Identificativo del documento.</param>
    /// <param name="includeCosts">Se true include colonne e totali di costo/margine.</param>
    /// <param name="includeImages">Se true stampa l'immagine principale dei prodotti commercializzati collegati alle righe.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Byte del file PDF generato.</returns>
    public async Task<byte[]> RenderAsync(
        int documentId,
        bool includeCosts,
        bool includeImages,
        CancellationToken ct)
    {
        var doc = await _documents.GetAsync(documentId, ct)
            ?? throw new DomainException("Documento non trovato.");

        var customer = await _parties.GetAsync(doc.CustomerId, ct)
            ?? throw new DomainException("Cliente non trovato.");

        var company = await _company.GetAsync(ct);

        // Per ogni posizione: disegno, misure e materiali, ricalcolati dalla configurazione.
        var positions = new Dictionary<int, PositionPrintDetail>();
        foreach (var line in doc.Lines)
        {
            var detail = await _positions.BuildAsync(line, doc.Date, ct);
            if (detail is not null)
                positions[line.Id] = detail;
        }

        // Immagini principali dei prodotti commercializzati collegati alle righe.
        IReadOnlyDictionary<int, byte[]>? lineImages = null;
        if (includeImages)
        {
            var eligibleLines = doc.Lines
                .Where(l => l.TradeProductId != null && l.Configuration == null)
                .ToList();

            if (eligibleLines.Count > 0)
            {
                var productIds = eligibleLines
                    .Select(l => l.TradeProductId!.Value)
                    .Distinct()
                    .ToList();

                var byProduct = await _images.MainImagesAsync(productIds, ct);

                var imgDict = new Dictionary<int, byte[]>();
                foreach (var line in eligibleLines)
                {
                    if (byProduct.TryGetValue(line.TradeProductId!.Value, out var img))
                        imgDict[line.Id] = img;
                }

                if (imgDict.Count > 0)
                    lineImages = imgDict;
            }
        }

        return _renderer.Render(
            new SalesDocumentPrintData(doc, customer, company, positions, lineImages),
            includeCosts);
    }

    /// <summary>
    /// Restituisce il nome file suggerito per il documento.
    /// </summary>
    public static string SuggestedFileName(SalesDocument doc)
    {
        return doc.DisplayNumber.Replace('/', '-') + ".pdf";
    }
}
