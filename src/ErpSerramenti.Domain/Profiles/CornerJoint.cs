namespace ErpSerramenti.Domain.Profiles;

/// <summary>
/// Tipo di giunzione degli angoli per profili di telaio o anta.
/// </summary>
public enum CornerJoint
{
    /// <summary>Taglio a 45° (giunzione a cartella).</summary>
    Miter45,

    /// <summary>Taglio a 90°: montanti (verticali) passanti, traversi (orizzontali) tra i montanti.</summary>
    Butt90VerticalThrough,

    /// <summary>Taglio a 90°: traversi (orizzontali) passanti, montanti (verticali) tra i traversi.</summary>
    Butt90HorizontalThrough
}
