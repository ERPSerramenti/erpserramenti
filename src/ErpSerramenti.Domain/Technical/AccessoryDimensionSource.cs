namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Origine della misura per un accessorio.
/// </summary>
public enum AccessoryDimensionSource
{
    /// <summary>Larghezza della finestra più la correzione.</summary>
    WindowWidth,

    /// <summary>Altezza della finestra più la correzione.</summary>
    WindowHeight,

    /// <summary>Valore fisso.</summary>
    Fixed
}
