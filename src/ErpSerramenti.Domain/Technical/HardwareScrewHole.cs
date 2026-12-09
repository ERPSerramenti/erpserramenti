using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Foro per vite della ferramenta (owned type EF).
/// </summary>
public sealed class HardwareScrewHole
{
    /// <summary>Posizione del foro in millimetri.</summary>
    public decimal XMm { get; private set; }

    /// <summary>Tipo di vite.</summary>
    public string ScrewType { get; private set; } = "";

    /// <summary>Costruttore privato per EF Core.</summary>
    private HardwareScrewHole() { }

    /// <summary>
    /// Crea un nuovo foro per vite.
    /// </summary>
    /// <param name="xMm">Posizione del foro in millimetri (deve essere >= 0).</param>
    /// <param name="screwType">Tipo di vite (massimo 50 caratteri).</param>
    /// <exception cref="DomainException">Se la posizione è negativa.</exception>
    public HardwareScrewHole(decimal xMm, string screwType)
    {
        if (xMm < 0)
            throw new DomainException("La posizione del foro vite non può essere negativa.");
        XMm = xMm;
        ScrewType = screwType?.Trim() is { Length: > 0 } t ? t[..Math.Min(t.Length, 50)] : "";
    }
}
