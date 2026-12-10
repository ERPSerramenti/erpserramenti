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

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="SalesDocumentPrintService"/>.
    /// </summary>
    public SalesDocumentPrintService(
        ISalesDocumentRepository documents,
        IPartyRepository parties,
        ICompanyProfileReader company,
        ISalesDocumentPdfRenderer renderer,
        PositionPrintDetailBuilder positions)
    {
        _positions = positions;
        _documents = documents;
        _parties = parties;
        _company = company;
        _renderer = renderer;
    }

    /// <summary>
    /// Genera il PDF del documento di vendita specificato.
    /// </summary>
    /// <param name="documentId">Identificativo del documento.</param>
    /// <param name="includeCosts">Se true include colonne e totali di costo/margine.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Byte del file PDF generato.</returns>
    public async Task<byte[]> RenderAsync(
        int documentId,
        bool includeCosts,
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

        return _renderer.Render(
            new SalesDocumentPrintData(doc, customer, company, positions),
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
