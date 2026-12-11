namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Rappresenta il lato alto inclinato di una finestra e fornisce i metodi
/// per tagliare (slant) i pezzi geometrici che toccano il lato superiore.
/// </summary>
/// <param name="WidthMm">Larghezza totale della finestra (mm).</param>
/// <param name="HeightLeftMm">Altezza del telaio sul lato sinistro (mm).</param>
/// <param name="HeightRightMm">Altezza del telaio sul lato destro (mm).</param>
public sealed record SlantedTop(decimal WidthMm, decimal HeightLeftMm, decimal HeightRightMm)
{
    /// <summary>
    /// Altezza del rettangolo inglobante: il massimo tra le altezze sinistra e destra.
    /// </summary>
    public decimal BoxHeightMm => Math.Max(HeightLeftMm, HeightRightMm);

    /// <summary>
    /// Inverso del coseno dell'angolo di inclinazione: <c>sqrt(W² + (HR − HL)²) / W</c>.
    /// Serve per proiettare un offset perpendicolare sulla verticale.
    /// </summary>
    private decimal InverseCos
    {
        get
        {
            double w = (double)WidthMm;
            double dh = (double)(HeightRightMm - HeightLeftMm);
            double len = Math.Sqrt(w * w + dh * dh);
            return (decimal)(len / w);
        }
    }

    /// <summary>
    /// Calcola la coordinata Y del lato alto esterno alla posizione orizzontale <paramref name="x"/>.
    /// Interpolazione lineare tra l'altezza sinistra e destra.
    /// </summary>
    /// <param name="x">Posizione orizzontale in mm.</param>
    /// <returns>Coordinata Y del lato alto esterno.</returns>
    public decimal OuterTopY(decimal x)
    {
        return BoxHeightMm - (HeightLeftMm + (HeightRightMm - HeightLeftMm) * x / WidthMm);
    }

    /// <summary>
    /// Calcola la coordinata Y della linea parallela al lato alto, spostata perpendicolarmente
    /// di <paramref name="offsetMm"/> verso il basso.
    /// </summary>
    /// <param name="x">Posizione orizzontale in mm.</param>
    /// <param name="offsetMm">Distanza perpendicolare dal lato alto (mm).</param>
    /// <returns>Coordinata Y della linea parallela.</returns>
    public decimal TopY(decimal x, decimal offsetMm)
    {
        return OuterTopY(x) + offsetMm * InverseCos;
    }

    /// <summary>
    /// Applica il taglio inclinato a un rettangolo: imposta <see cref="GeoRect.TopLeftY"/>
    /// e <see cref="GeoRect.TopRightY"/> in base alla posizione del rettangolo.
    /// </summary>
    /// <param name="r">Rettangolo da tagliare.</param>
    /// <returns>Una nuova istanza di <see cref="GeoRect"/> con il lato alto inclinato.</returns>
    /// <exception cref="ArgumentException">
    /// Se l'inclinazione è troppo forte e un lato del risultato ha altezza non positiva.
    /// </exception>
    public GeoRect Slant(GeoRect r)
    {
        decimal tlY = TopY(r.X, r.Y);
        decimal trY = TopY(r.X + r.Width, r.Y);

        var result = r with { TopLeftY = tlY, TopRightY = trY };

        if (result.HeightLeft <= 0m || result.HeightRight <= 0m)
        {
            throw new ArgumentException("L'inclinazione è troppo forte per queste misure.");
        }

        return result;
    }

    /// <summary>
    /// Restituisce il valore massimo tra le coordinate Y del lato alto inclinato
    /// ai bordi sinistro e destro del rettangolo (il punto più basso del taglio).
    /// </summary>
    private decimal LowestTop(GeoRect r, decimal offsetMm)
    {
        return Math.Max(TopY(r.X, offsetMm), TopY(r.X + r.Width, offsetMm));
    }

    /// <summary>
    /// Applica il taglio inclinato a tutti i pezzi di una geometria di finestra
    /// che toccano il lato superiore (anta, vetrate fisse, divisori, zone).
    /// </summary>
    /// <param name="g">Geometria della finestra da modificare.</param>
    /// <param name="sashFaceMm">Spessore della faccia dell'anta (mm).</param>
    /// <returns>La geometria aggiornata con la proprietà <c>Top</c> impostata.</returns>
    /// <exception cref="ArgumentException">
    /// Se un traverso orizzontale dell'anta o del telaio è troppo in alto rispetto all'inclinazione.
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
