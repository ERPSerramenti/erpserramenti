namespace ErpSerramenti.Application.Production;

/// <summary>Interfaccia per la generazione PDF della distinta accessori.</summary>
public interface IAccessoryReportPdfRenderer
{
    /// <summary>Genera il PDF della distinta accessori.</summary>
    /// <param name="report">Il report da renderizzare.</param>
    /// <returns>Rappresentazione binaria del PDF.</returns>
    byte[] Render(AccessoryReport report);
}
