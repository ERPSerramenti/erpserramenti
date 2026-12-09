namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Tipo di zona del telaio.
/// </summary>
public enum ZoneKind
{
    /// <summary>Zona finale con le aperture.</summary>
    Leaf,

    /// <summary>Divisa da piantoni in parti affiancate da sinistra a destra.</summary>
    Mullions,

    /// <summary>Divisa da traversi in parti sovrapposte dall'alto in basso.</summary>
    Transoms
}
