namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Mano/lato dell'anta principale vista dall'interno dell'ambiente.
/// </summary>
public enum HandSide
{
    /// <summary>Non applicabile (es. finestra fissa).</summary>
    None,

    /// <summary>Cerniera a sinistra, maniglia a destra.</summary>
    Left,

    /// <summary>Cerniera a destra, maniglia a sinistra.</summary>
    Right
}
