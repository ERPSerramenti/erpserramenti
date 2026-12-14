namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Tipo di apertura di una porta interna.
/// </summary>
public enum DoorOpeningType
{
    /// <summary>Battente.</summary>
    Hinged,

    /// <summary>Scorrevole a scomparsa (dentro il muro).</summary>
    PocketSliding,

    /// <summary>Scorrevole esterno muro.</summary>
    WallSliding,

    /// <summary>A libro.</summary>
    Folding
}
