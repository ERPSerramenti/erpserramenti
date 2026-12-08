namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Tipologia di apertura di un serramento.
/// </summary>
public enum OpeningKind
{
    /// <summary>Finestra fissa.</summary>
    Fixed,

    /// <summary>Anta battente.</summary>
    Casement,

    /// <summary>Anta-ribalta.</summary>
    TiltTurn,

    /// <summary>Vasistas.</summary>
    Tilt,

    /// <summary>Finestra scorrevole.</summary>
    Sliding,

    /// <summary>Finestra alzante scorrevole.</summary>
    LiftSliding,

    /// <summary>Porta.</summary>
    Door
}
