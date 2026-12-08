namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Specifica completa di una finestra per il calcolo della distinta base.
/// </summary>
/// <param name="WidthMm">Larghezza esterna del telaio in mm.</param>
/// <param name="HeightMm">Altezza esterna del telaio in mm.</param>
/// <param name="SashCount">Numero di ante (0 = finestra fissa).</param>
/// <param name="Frame">Profilo del telaio.</param>
/// <param name="Sash">Profilo dell'anta (obbligatorio se SashCount > 0).</param>
/// <param name="GlazingBead">Profilo fermavetri (opzionale).</param>
/// <param name="Mullion">Profilo montante fisso tra le ante (null = ante a battuta centrale).</param>
/// <param name="SashMeetingOverlapMm">Sovrapposizione tra ante adiacenti in mm.</param>
public sealed record WindowSpec(
    int WidthMm,
    int HeightMm,
    int SashCount,
    ProfileSpec Frame,
    ProfileSpec? Sash,
    ProfileSpec? GlazingBead,
    ProfileSpec? Mullion,
    decimal SashMeetingOverlapMm);
