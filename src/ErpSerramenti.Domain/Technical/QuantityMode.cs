namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Modalità di calcolo della quantità per un accessorio.
/// </summary>
public enum QuantityMode
{
    /// <summary>Quantità fissa.</summary>
    Fixed,
    /// <summary>Metri di perimetro.</summary>
    PerimeterMeters,
    /// <summary>Metri di larghezza.</summary>
    WidthMeters,
    /// <summary>Metri di altezza.</summary>
    HeightMeters,
    /// <summary>Metri quadrati.</summary>
    AreaSquareMeters,
    /// <summary>Uno per ogni anta.</summary>
    PerSash
}
