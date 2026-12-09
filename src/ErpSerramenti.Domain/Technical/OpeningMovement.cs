namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Movimento dell'apertura.
/// </summary>
public enum OpeningMovement
{
    /// <summary>Fisso.</summary>
    Fixed,

    /// <summary>Battente.</summary>
    Casement,

    /// <summary>Anta ribalta.</summary>
    TiltTurn,

    /// <summary>Vasistas.</summary>
    Tilt,

    /// <summary>Scorrevole.</summary>
    Sliding,

    /// <summary>Alzante scorrevole.</summary>
    LiftSliding,

    /// <summary>Bilico.</summary>
    Pivot,

    /// <summary>Altro.</summary>
    Other
}
