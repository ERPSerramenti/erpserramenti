using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Specifiche complete di una finestra per il calcolo della distinta base.
/// </summary>
/// <param name="WidthMm">Larghezza totale della finestra in millimetri.</param>
/// <param name="HeightMm">Altezza totale della finestra in millimetri.</param>
/// <param name="Layout">Albero delle zone del telaio.</param>
/// <param name="Openings">Mappa delle informazioni di apertura per ogni anta.</param>
/// <param name="Mirrored">Indica se la finestra è speculare.</param>
/// <param name="Frame">Profilo del telaio.</param>
/// <param name="Sash">Profilo dell'anta (opzionale).</param>
/// <param name="GlazingBead">Profilo fermavetro (opzionale).</param>
/// <param name="Mullion">Profilo per montanti e traversi (opzionale).</param>
public sealed record WindowSpec(
    int WidthMm,
    int HeightMm,
    FrameZone Layout,
    IReadOnlyDictionary<int, SashOpeningInfo> Openings,
    bool Mirrored,
    ProfileSpec Frame,
    ProfileSpec? Sash,
    ProfileSpec? GlazingBead,
    ProfileSpec? Mullion,
    ProfileSpec? SashMullion = null,
    IReadOnlyDictionary<string, decimal>? DividerAxes = null,
    int? HeightRightMm = null,
    int? ArchHeightMm = null);
