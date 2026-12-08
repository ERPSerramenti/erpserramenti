using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Profiles;

/// <summary>
/// Quote dimensionali del profilo in millimetri (decimali), usate dal calcolo.
/// </summary>
/// <param name="FaceWidth">Larghezza in vista.</param>
/// <param name="Depth">Profondità.</param>
/// <param name="Overlap">Sormonto telaio/anta.</param>
/// <param name="Rebate">Battuta.</param>
/// <param name="GlazingDepth">Sede vetro.</param>
/// <param name="Clearance">Gioco.</param>
public sealed record ProfileDimensions(
    decimal FaceWidth,
    decimal Depth,
    decimal Overlap,
    decimal Rebate,
    decimal GlazingDepth,
    decimal Clearance)
{
    /// <summary>
    /// Istanza vuota con valori neutri (FaceWidth = 1, tutti gli altri a 0).
    /// </summary>
    public static ProfileDimensions Empty => new(1, 0, 0, 0, 0, 0);

    /// <summary>
    /// Valida le quote dimensionali.
    /// Tutte le quote devono essere >= 0 e FaceWidth deve essere > 0.
    /// </summary>
    /// <exception cref="DomainException">Se una quota non è valida.</exception>
    public void Validate()
    {
        if (FaceWidth <= 0)
            throw new DomainException("La larghezza in vista deve essere maggiore di zero.");
        if (Depth < 0)
            throw new DomainException("La profondità non può essere negativa.");
        if (Overlap < 0)
            throw new DomainException("Il sormonto non può essere negativo.");
        if (Rebate < 0)
            throw new DomainException("La battuta non può essere negativa.");
        if (GlazingDepth < 0)
            throw new DomainException("La sede vetro non può essere negativa.");
        if (Clearance < 0)
            throw new DomainException("Il gioco non può essere negativo.");
    }
}
