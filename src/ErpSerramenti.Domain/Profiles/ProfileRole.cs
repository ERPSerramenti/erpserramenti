namespace ErpSerramenti.Domain.Profiles;

/// <summary>
/// Ruolo del profilo all'interno del serramento.
/// </summary>
public enum ProfileRole
{
    /// <summary>Telaio.</summary>
    Frame,

    /// <summary>Anta.</summary>
    Sash,

    /// <summary>Montante o traverso fisso.</summary>
    Mullion,

    /// <summary>Traverso.</summary>
    Transom,

    /// <summary>Fermavetro.</summary>
    GlazingBead,

    /// <summary>Zoccolo.</summary>
    BottomRail,

    /// <summary>Giunzione o riporto.</summary>
    Coupling,

    /// <summary>Soglia.</summary>
    Threshold,

    /// <summary>Altro.</summary>
    Other
}
