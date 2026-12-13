namespace ErpSerramenti.Domain.Catalog;

/// <summary>
/// Unità di misura del costo, comune a tutto il catalogo.
/// </summary>
public enum CostUnit
{
    /// <summary>Costo per pezzo.</summary>
    PerPiece,

    /// <summary>Costo per metro lineare.</summary>
    PerMeter,

    /// <summary>Costo per chilogrammo.</summary>
    PerKilogram,

    /// <summary>Costo per metro quadrato.</summary>
    PerSquareMeter,

    /// <summary>All'ora (manodopera, posa).</summary>
    PerHour
}
