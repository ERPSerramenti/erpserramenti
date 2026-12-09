namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Modalità di connessione al servizio esterno per l'importazione della ferramenta.
/// </summary>
public enum HardwareConnectionKind
{
    /// <summary>File CSV.</summary>
    CsvFile,

    /// <summary>Servizio web (API).</summary>
    Api,

    /// <summary>Libreria DLL.</summary>
    Dll
}
