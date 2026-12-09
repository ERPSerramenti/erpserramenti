namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Posizione della ferramenta sul serramento.
/// </summary>
public enum HardwarePlacement
{
    /// <summary>Lato maniglia.</summary>
    Handle,

    /// <summary>Lato cerniere.</summary>
    Hinges,

    /// <summary>Sopra.</summary>
    Top,

    /// <summary>Sotto.</summary>
    Bottom,

    /// <summary>Destra.</summary>
    Right,

    /// <summary>Sinistra.</summary>
    Left
}
