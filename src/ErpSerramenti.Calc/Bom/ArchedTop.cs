namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Rappresenta il lato alto ad arco (a tutto sesto o ribassato) di una finestra
/// e fornisce i metodi per tagliare i pezzi geometrici che toccano il lato superiore.
/// </summary>
/// <param name="WidthMm">Larghezza totale della finestra (mm).</param>
/// <param name="SideHeightMm">Altezza ai lati dell'arco, imposta (mm).</param>
/// <param name="TotalHeightMm">Altezza totale in chiave dell'arco (mm).</param>
public sealed record ArchedTop(decimal WidthMm, decimal SideHeightMm, decimal TotalHeightMm) : TopShape
{
    /// <inheritdoc />
    public override decimal WidthMm { get; } = WidthMm;

    /// <inheritdoc/>
    public override decimal HeightLeftMm => SideHeightMm;

    /// <inheritdoc/>
    public override decimal HeightRightMm => SideHeightMm;

    /// <inheritdoc/>
    public override decimal BoxHeightMm => TotalHeightMm;

    /// <summary>
    /// Freccia dell'arco: differenza tra l'altezza in chiave e l'altezza ai lati (mm).
    /// </summary>
    public decimal RiseMm => TotalHeightMm - SideHeightMm;

    /// <summary>
    /// Raggio dell'arco esterno: <c>(W²/4 + f²) / (2f)</c> (mm).
    /// </summary>
    public decimal RadiusMm
    {
        get
        {
            double w = (double)WidthMm;
            double f = (double)RiseMm;
            return (decimal)((w * w / 4.0 + f * f) / (2.0 * f));
        }
    }

    /// <summary>
    /// Coordinata X del centro dell'arco: metà della larghezza (mm).
    /// </summary>
    public decimal CenterX => WidthMm / 2m;

    /// <summary>
    /// Coordinata Y del centro dell'arco: pari al raggio (mm).
    /// Il punto più alto dell'arco esterno è y = 0.
    /// </summary>
    public decimal CenterY => RadiusMm;

    /// <summary>
    /// Valida i parametri dell'arco.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Se la freccia è non positiva o supera metà della larghezza.
    /// </exception>
    private void Validate()
    {
        if (RiseMm <= 0m)
        {
            throw new ArgumentException("L'altezza in chiave deve essere maggiore dell'altezza ai lati.");
        }

        if (RiseMm > WidthMm / 2m)
        {
            throw new ArgumentException("La freccia dell'arco non può superare metà della larghezza (arco a tutto sesto).");
        }
    }

    /// <inheritdoc/>
    public override decimal TopY(decimal x, decimal offsetMm)
    {
        Validate();

        double R = (double)RadiusMm - (double)offsetMm;
        double cx = (double)CenterX;
        double cy = (double)CenterY;
        double dx = (double)x - cx;
        double inner = R * R - dx * dx;
        double sqrtVal = inner > 0.0 ? Math.Sqrt(inner) : 0.0;

        return (decimal)(cy - sqrtVal);
    }

    /// <inheritdoc/>
    public override GeoRect Slant(GeoRect r)
    {
        Validate();

        decimal d = r.Y;
        decimal newRadius = RadiusMm - d;

        if (newRadius <= 0m)
        {
            throw new ArgumentException("L'arco è troppo stretto per queste misure.");
        }

        decimal tlY = TopY(r.X, d);
        decimal trY = TopY(r.X + r.Width, d);

        var result = r with
        {
            TopLeftY = tlY,
            TopRightY = trY,
            ArcRadiusMm = newRadius,
            ArcCenterX = CenterX,
            ArcCenterY = CenterY
        };

        if (result.HeightLeft <= 0m || result.HeightRight <= 0m)
        {
            throw new ArgumentException("L'arco è troppo stretto per queste misure.");
        }

        return result;
    }
}
