namespace ErpSerramenti.Application.Profiles;

/// <summary>
/// Interfaccia per l'importazione di sezioni di profilo da file DXF/DWG.
/// </summary>
public interface ISectionImporter
{
    /// <summary>
    /// Importa una sezione di profilo da un file DXF o DWG.
    /// </summary>
    /// <param name="fileName">Nome del file con estensione .dxf o .dwg.</param>
    /// <param name="content">Contenuto binario del file.</param>
    /// <returns>Il risultato dell'importazione con dimensioni, contorno SVG e avvisi.</returns>
    /// <exception cref="ErpSerramenti.Domain.DomainException">
    /// Se l'estensione non è supportata, se la lettura fallisce o se il disegno non contiene entità geometriche valide.
    /// </exception>
    SectionImportResult Import(string fileName, byte[] content);
}
