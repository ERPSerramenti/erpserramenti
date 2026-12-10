namespace ErpSerramenti.Application.Production;

/// <summary>Interfaccia per il rendering PDF della distinta vetri.</summary>
public interface IGlassReportPdfRenderer
{
    /// <summary>Genera il PDF della distinta vetri a partire dal report fornito.</summary>
    /// <param name="report">Il report della distinta vetri da convertire.</param>
    /// <returns>Array di byte del documento PDF.</returns>
    byte[] Render(GlassReport report);
}
