namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Rappresenta il lato alto inclinato di una finestra e fornisce i metodi
/// per tagliare (slant) i pezzi geometrici che toccano il lato superiore.
/// </summary>
/// <param name="WidthMm">Larghezza totale della finestra (mm).</param>
/// <param name="HeightLeftMm">Altezza del telaio sul lato sinistro (mm).</param>
/// <param name="HeightRightMm">Altezza del telaio sul lato destro (mm).</param>
public sealed record SlantedTop(decimal WidthMm, decimal HeightLeftMm, decimal HeightRightMm) : TopShape
{
    /// <inheritdoc />
    public override decimal WidthMm { get; } = WidthMm;

    /// <inheritdoc />
    public override decimal HeightLeftMm { get; } = HeightLeftMm;

    /// <inheritdoc />
    public override decimal HeightRightMm { get; } = HeightRightMm;

    /// <inheritdoc/>
    public override decimal BoxHeightMm => Math.Max(HeightLeftMm, HeightRightMm);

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

    /// <inheritdoc/>
    public override decimal TopY(decimal x, decimal offsetMm)
    {
        return OuterTopY(x) + offsetMm * InverseCos;
    }

    /// <inheritdoc/>
    public override GeoRect Slant(GeoRect r)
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
}
