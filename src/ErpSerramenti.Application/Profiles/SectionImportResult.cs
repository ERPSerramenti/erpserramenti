namespace ErpSerramenti.Application.Profiles;

/// <summary>
/// Risultato dell'importazione di una sezione di profilo da file DXF/DWG.
/// </summary>
/// <param name="Width">Larghezza dell'ingombro in millimetri.</param>
/// <param name="Height">Altezza dell'ingombro in millimetri.</param>
/// <param name="SvgPath">Contorno in formato SVG path (attributo "d").</param>
/// <param name="EntityCount">Numero di entità geometriche lette.</param>
/// <param name="Warnings">Avvisi generati durante l'importazione.</param>
public sealed record SectionImportResult(
    decimal Width,
    decimal Height,
    string SvgPath,
    int EntityCount,
    IReadOnlyList<string> Warnings);
