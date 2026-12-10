namespace ErpSerramenti.Application.Production;

/// <summary>
/// Renderer per il report PDF di ottimizzazione del taglio dei profili.
/// </summary>
public interface ICuttingReportPdfRenderer
{
    /// <summary>
    /// Genera il PDF del report di taglio a partire dal report fornito.
    /// </summary>
    /// <param name="report">Il report di taglio da rendere.</param>
    /// <returns>Array di byte del PDF generato.</returns>
    byte[] Render(CuttingReport report);
}
