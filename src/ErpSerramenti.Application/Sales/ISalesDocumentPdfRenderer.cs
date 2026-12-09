namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Renderer per la generazione PDF dei documenti di vendita.
/// </summary>
public interface ISalesDocumentPdfRenderer
{
    /// <summary>
    /// Genera il PDF del documento di vendita.
    /// </summary>
    /// <param name="data">Dati del documento da stampare.</param>
    /// <param name="includeCosts">Se true include colonne e totali di costo/margine.</param>
    /// <returns>Byte del file PDF generato.</returns>
    byte[] Render(SalesDocumentPrintData data, bool includeCosts);
}
