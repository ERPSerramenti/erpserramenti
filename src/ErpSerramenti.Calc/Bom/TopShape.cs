namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Rappresenta la forma del lato alto di una finestra e fornisce i metodi
/// per tagliare (slant) i pezzi geometrici che toccano il lato superiore.
/// </summary>
public abstract record TopShape
{
    /// <summary>
    /// Larghezza totale della finestra (mm).
    /// </summary>
    public abstract decimal WidthMm { get; }

    /// <summary>
    /// Altezza del telaio sul lato sinistro (mm).
    /// </summary>
    public abstract decimal HeightLeftMm { get; }

    /// <summary>
    /// Altezza del telaio sul lato destro (mm).
    /// </summary>
    public abstract decimal HeightRightMm { get; }

    /// <summary>
    /// Altezza del rettangolo inglobante (mm).
    /// </summary>
    public abstract decimal BoxHeightMm { get; }

    /// <summary>
    /// Calcola la coordinata Y della linea parallela al lato alto, spostata
    /// perpendicolarmente di <paramref name="offsetMm"/> verso il basso.
    /// </summary>
    /// <param name="x">Posizione orizzontale in mm.</param>
    /// <param name="offsetMm">Distanza perpendicolare dal lato alto (mm).</param>
    /// <returns>Coordinata Y della linea parallela.</returns>
    public abstract decimal TopY(decimal x, decimal offsetMm);

    /// <summary>
    /// Applica il taglio a un rettangolo: imposta le proprietà del lato alto
    /// in base alla posizione del rettangolo.
    /// </summary>
    /// <param name="r">Rettangolo da tagliare.</param>
    /// <returns>Una nuova istanza di <see cref="GeoRect"/> con il lato alto tagliato.</returns>
    public abstract GeoRect Slant(GeoRect r);

    /// <summary>
    /// Restituisce il valore massimo tra le coordinate Y del lato alto
    /// ai bordi sinistro e destro del rettangolo (il punto più basso del taglio).
    /// </summary>
    /// <param name="r">Rettangolo di riferimento.</param>
    /// <param name="offsetMm">Offset perpendicolare dal lato alto (mm).</param>
    /// <returns>Coordinata Y massima del lato alto nel rettangolo.</returns>
    protected decimal LowestTop(GeoRect r, decimal offsetMm)
    {
        return Math.Max(TopY(r.X, offsetMm), TopY(r.X + r.Width, offsetMm));
    }

    /// <summary>
    /// Applica il taglio a tutti i pezzi di una geometria di finestra
    /// che toccano il lato superiore (anta, vetrate fisse, divisori, zone).
    /// </summary>
    /// <param name="g">Geometria della finestra da modificare.</param>
    /// <param name="sashFaceMm">Spessore della faccia dell'anta (mm).</param>
    /// <returns>La geometria aggiornata con la proprietà <c>Top</c> impostata.</returns>
    /// <exception cref="ArgumentException">
    /// Se un traverso orizzontale dell'anta o del telaio è troppo in alto rispetto al taglio.
    /// </exception>
    public WindowGeometry Apply(WindowGeometry g, decimal sashFaceMm)
    {
        const decimal eps = 0.01m;
        var frameFace = g.FrameFaceMm;

        // --- Ante ---
        var newSashes = g.Sashes.Select(s =>
        {
            if (s.Rect.Y > frameFace + eps)
            {
                return s;
            }

            var slantedRect = Slant(s.Rect);

            var newLights = s.Lights
                .Select(l => l.Y <= s.Rect.Y + sashFaceMm + eps ? Slant(l) : l)
                .ToList();

            var newDividers = s.Dividers
                .Select(d =>
                {
                    if (!d.IsVertical)
                    {
                        if (d.Rect.Y < LowestTop(d.Rect, s.Rect.Y + sashFaceMm))
                        {
                            throw new ArgumentException(
                                "Un traverso dell'anta è troppo in alto per l'inclinazione: abbassalo sotto il punto più basso.");
                        }

                        return d;
                    }

                    return d.Rect.Y <= s.Rect.Y + sashFaceMm + eps ? d with { Rect = Slant(d.Rect) } : d;
                })
                .ToList();

            return s with { Rect = slantedRect, Lights = newLights, Dividers = newDividers };
        }).ToList();

        // --- Vetrate fisse ---
        var newFixedGlasses = g.FixedGlasses
            .Select(fg => fg.Rect.Y <= frameFace + eps ? fg with { Rect = Slant(fg.Rect) } : fg)
            .ToList();

        // --- Divisori del telaio ---
        var newDividers = g.Dividers
            .Select(d =>
            {
                if (!d.IsVertical)
                {
                    if (d.Rect.Y < LowestTop(d.Rect, frameFace))
                    {
                        throw new ArgumentException(
                            "Un traverso è troppo in alto per l'inclinazione: abbassalo sotto il punto più basso.");
                    }

                    return d;
                }

                return d.Rect.Y <= frameFace + eps ? d with { Rect = Slant(d.Rect) } : d;
            })
            .ToList();

        // --- Zone ---
        var newZones = g.Zones
            .Select(z => z.LightRect.Y <= frameFace + eps
                ? z with { LightRect = Slant(z.LightRect) }
                : z)
            .ToList();

        return g with
        {
            Sashes = newSashes,
            FixedGlasses = newFixedGlasses,
            Dividers = newDividers,
            Zones = newZones,
            Top = this
        };
    }
}
