using ErpSerramenti.Domain.Profiles;
namespace ErpSerramenti.Calc.Bom;

using ErpSerramenti.Domain.Technical;

public sealed record SashOpeningInfo(string Name, OpeningMovement Movement, bool HasHandle, SashSide? HandleSide, SashSide HingeSide);
/// <summary>
/// Rettangolo geometrico con eventuale lato alto inclinato o ad arco.
/// </summary>
/// <param name="X">Coordinata X del bordo sinistro (mm).</param>
/// <param name="Y">Coordinata Y del bordo superiore (mm).</param>
/// <param name="Width">Larghezza del rettangolo (mm).</param>
/// <param name="Height">Altezza del rettangolo (mm).</param>
public sealed record GeoRect(decimal X, decimal Y, decimal Width, decimal Height)
{
    /// <summary>
    /// Coordinata Y del lato alto sul bordo sinistro; <c>null</c> se il rettangolo non è inclinato.
    /// </summary>
    public decimal? TopLeftY { get; init; }

    /// <summary>
    /// Coordinata Y del lato alto sul bordo destro; <c>null</c> se il rettangolo non è inclinato.
    /// </summary>
    public decimal? TopRightY { get; init; }

    /// <summary>
    /// Raggio dell'arco esterno del lato alto; <c>null</c> se il lato alto non è ad arco.
    /// </summary>
    public decimal? ArcRadiusMm { get; init; }

    /// <summary>
    /// Coordinata X del centro dell'arco (mm).
    /// </summary>
    public decimal? ArcCenterX { get; init; }

    /// <summary>
    /// Coordinata Y del centro dell'arco (mm).
    /// </summary>
    public decimal? ArcCenterY { get; init; }

    /// <summary>
    /// Indica se il rettangolo ha il lato alto inclinato (entrambi i valori Y sono presenti).
    /// </summary>
    public bool IsSlanted => TopLeftY.HasValue && TopRightY.HasValue;

    /// <summary>
    /// Indica se il lato alto è ad arco.
    /// </summary>
    public bool IsArched => ArcRadiusMm.HasValue;

    /// <summary>
    /// Coordinata Y del bordo inferiore (Y + Height).
    /// </summary>
    public decimal Bottom => Y + Height;

    /// <summary>
    /// Altezza del lato sinistro: distanza dal lato alto (o da Y) al bordo inferiore.
    /// </summary>
    public decimal HeightLeft => IsSlanted ? Bottom - TopLeftY!.Value : Height;

    /// <summary>
    /// Altezza del lato destro: distanza dal lato alto (o da Y) al bordo inferiore.
    /// </summary>
    public decimal HeightRight => IsSlanted ? Bottom - TopRightY!.Value : Height;

    /// <summary>
    /// Lunghezza del lato alto: arco se <see cref="IsArched"/>, altrimenti
    /// <c>sqrt(Width² + (HeightLeft − HeightRight)²)</c>, arrotondata a 1 decimale.
    /// </summary>
    public decimal TopLength
    {
        get
        {
            if (IsArched)
            {
                double R = (double)ArcRadiusMm!.Value;
                double cx = (double)ArcCenterX!.Value;
                double phi1 = Math.Asin(Clamp(((double)X - cx) / R));
                double phi2 = Math.Asin(Clamp(((double)X + (double)Width - cx) / R));
                double len = R * Math.Abs(phi2 - phi1);
                return Math.Round((decimal)len, 1, MidpointRounding.AwayFromZero);
            }

            return SlantLength;
        }
    }

    /// <summary>
    /// Lunghezza del lato alto inclinato (rettangolo o lato inclinato), arrotondata a 1 decimale.
    /// </summary>
    public decimal SlantLength
    {
        get
        {
            double w = (double)Width;
            double dh = (double)(HeightLeft - HeightRight);
            double len = Math.Sqrt(w * w + dh * dh);
            return Math.Round((decimal)len, 1, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// Angolo interno (gradi, 1 decimale) tra il lato verticale sinistro e il lato alto.
    /// Rettangolo: 90°. Inclinato: 90 + alpha. Arco: 90 + gradi(asin((cx − X) / R)).
    /// </summary>
    public decimal TopInteriorAngleLeft
    {
        get
        {
            if (IsArched)
            {
                double R = (double)ArcRadiusMm!.Value;
                double cx = (double)ArcCenterX!.Value;
                double angle = Math.Asin(Clamp((cx - (double)X) / R));
                return Math.Round(90m + (decimal)(angle * 180.0 / Math.PI), 1, MidpointRounding.AwayFromZero);
            }

            if (IsSlanted)
            {
                double w = (double)Width;
                double dh = (double)(HeightRight - HeightLeft);
                double alpha = Math.Atan(dh / w);
                return Math.Round(90m + (decimal)(alpha * 180.0 / Math.PI), 1, MidpointRounding.AwayFromZero);
            }

            return 90m;
        }
    }

    /// <summary>
    /// Angolo interno (gradi, 1 decimale) tra il lato verticale destro e il lato alto.
    /// Rettangolo: 90°. Inclinato: 90 − alpha. Arco: 90 + gradi(asin((X + Width − cx) / R)).
    /// </summary>
    public decimal TopInteriorAngleRight
    {
        get
        {
            if (IsArched)
            {
                double R = (double)ArcRadiusMm!.Value;
                double cx = (double)ArcCenterX!.Value;
                double angle = Math.Asin(Clamp(((double)X + (double)Width - cx) / R));
                return Math.Round(90m + (decimal)(angle * 180.0 / Math.PI), 1, MidpointRounding.AwayFromZero);
            }

            if (IsSlanted)
            {
                double w = (double)Width;
                double dh = (double)(HeightRight - HeightLeft);
                double alpha = Math.Atan(dh / w);
                return Math.Round(90m - (decimal)(alpha * 180.0 / Math.PI), 1, MidpointRounding.AwayFromZero);
            }

            return 90m;
        }
    }

    /// <summary>
    /// Inclinazione del lato alto rispetto all'orizzontale nel punto <paramref name="x"/>
    /// (gradi, 1 decimale, sempre ≥ 0). Rettangolo: 0. Inclinato: |alpha|.
    /// Arco: gradi(asin(|x − cx| / R)).
    /// </summary>
    /// <param name="x">Posizione orizzontale in mm.</param>
    /// <returns>Angolo in gradi.</returns>
    public decimal TopTangentAngleAt(decimal x)
    {
        if (IsArched)
        {
            double R = (double)ArcRadiusMm!.Value;
            double cx = (double)ArcCenterX!.Value;
            double ratio = Math.Abs((double)x - cx) / R;
            double angle = Math.Asin(Clamp(ratio));
            return Math.Round((decimal)(angle * 180.0 / Math.PI), 1, MidpointRounding.AwayFromZero);
        }

        if (IsSlanted)
        {
            double w = (double)Width;
            double dh = (double)(HeightRight - HeightLeft);
            double alpha = Math.Atan(dh / w);
            return Math.Round(Math.Abs((decimal)(alpha * 180.0 / Math.PI)), 1, MidpointRounding.AwayFromZero);
        }

        return 0m;
    }

    /// <summary>
    /// Coordinata Y più in alto del lato alto (il punto più piccolo di Y).
    /// Rettangolo: Y. Inclinato: Min(TopLeftY, TopRightY).
    /// Arco: se cx è tra X e X+Width → cy − R, altrimenti Min(TopLeftY, TopRightY).
    /// </summary>
    public decimal MinTopY
    {
        get
        {
            if (IsArched)
            {
                double cx = (double)ArcCenterX!.Value;
                double cy = (double)ArcCenterY!.Value;
                double R = (double)ArcRadiusMm!.Value;

                if (cx >= (double)X && cx <= (double)X + (double)Width)
                {
                    return (decimal)(cy - R);
                }

                return Math.Min(TopLeftY!.Value, TopRightY!.Value);
            }

            if (IsSlanted)
            {
                return Math.Min(TopLeftY!.Value, TopRightY!.Value);
            }

            return Y;
        }
    }

    /// <summary>
    /// Altezza totale della finestra: distanza dal punto più alto del lato alto al bordo inferiore.
    /// </summary>
    public decimal MaxHeight => Bottom - MinTopY;

    /// <summary>Punti del lato alto da destra a sinistra (più punti se ad arco), per il disegno.</summary>
    /// <summary>
    /// Restituisce i punti del lato alto del rettangolo, da destra a sinistra.
    /// Se <see cref="GeoRect.IsArched"/> è true, genera segments+1 punti lungo l'arco;
    /// altrimenti restituisce i due punti d'angolo (top-right, top-left).
    /// </summary>
    public IReadOnlyList<(decimal X, decimal Y)> TopEdgePoints(int segments = 40)
    {
        if (!IsArched)
            return [(X + Width, TopRightY ?? Y), (X, TopLeftY ?? Y)];

        var cx = (double)ArcCenterX!.Value;
        var cy = (double)ArcCenterY!.Value;
        var R  = (double)ArcRadiusMm!.Value;
        var xStart = (double)(X + Width);
        var xEnd   = (double)X;
        var dx     = (xEnd - xStart) / segments;
        var pts    = new (decimal X, decimal Y)[segments + 1];

        for (int i = 0; i <= segments; i++)
        {
            var x = xStart + i * dx;
            var y = cy - Math.Sqrt(Math.Max(0.0, R * R - (x - cx) * (x - cx)));
            pts[i] = ((decimal)x, (decimal)y);
        }

        return pts;
    }

    // Evita NaN quando, per arrotondamento, il rapporto supera di poco 1
    private static double Clamp(double v) => Math.Max(-1.0, Math.Min(1.0, v));
}

public sealed record SashPart(int Index, int OpeningId, GeoRect Rect, OpeningMovement Movement, bool HasHandle, SashSide? HandleSide, SashSide HingeSide, bool IsOverlapping, string ZonePath)
{
    /// <summary>Luci dei vetri dell'anta (una sola se l'anta non è divisa). Vuoto se la faccia dell'anta non è nota.</summary>
    public IReadOnlyList<GeoRect> Lights { get; init; } = [];

    /// <summary>Piantoni e traversi dentro l'anta.</summary>
    public IReadOnlyList<DividerPart> Dividers { get; init; } = [];
}

public sealed record FixedGlassPart(GeoRect Rect, string ZonePath);

public sealed record DividerPart(bool IsVertical, GeoRect Rect);

public sealed record ZonePart(string Path, ZoneKind Kind, GeoRect LightRect);

/// <summary>
/// Un piantone o traverso con la sua quota in asse, come si vede dall'interno:
/// i piantoni dal bordo esterno sinistro, i traversi dal bordo esterno in basso
/// (del telaio per le divisioni del telaio, dell'anta per quelle dell'anta).
/// </summary>
/// <param name="Key">Chiave stabile da usare per indicare una misura.</param>
/// <param name="Group">Gruppo di divisioni che si misurano insieme (stessa zona o stessa anta e direzione).</param>
/// <param name="Label">Etichetta per l'utente, per esempio "Piantone 1 telaio" o "Traverso 1 anta 2".</param>
/// <param name="IsVertical">True per i piantoni, false per i traversi.</param>
/// <param name="IsSash">True se la divisione è dentro un'anta.</param>
/// <param name="AxisMm">Quota in asse in mm.</param>
/// <param name="IsCustom">True se la quota viene da una misura inserita, false se dalla ripartizione in parti uguali.</param>
public sealed record DividerAxis(string Key, string Group, string Label, bool IsVertical, bool IsSash, decimal AxisMm, bool IsCustom);

public sealed record WindowGeometry(decimal WidthMm, decimal HeightMm, decimal FrameFaceMm, IReadOnlyList<SashPart> Sashes, IReadOnlyList<FixedGlassPart> FixedGlasses, IReadOnlyList<DividerPart> Dividers, IReadOnlyList<ZonePart> Zones)
{
    /// <summary>Quote di tutti i piantoni e traversi (telaio e ante).</summary>
    public IReadOnlyList<DividerAxis> Axes { get; init; } = [];

    /// <summary>Giunzione degli angoli del telaio, per il disegno.</summary>
    public CornerJoint FrameCornerJoint { get; init; } = CornerJoint.Miter45;

    /// <summary>Giunzione degli angoli delle ante, per il disegno.</summary>
    public CornerJoint SashCornerJoint { get; init; } = CornerJoint.Miter45;

    /// <summary>Lato alto inclinato o ad arco della finestra; null se il telaio è rettangolare.</summary>
    public TopShape? Top { get; init; }
}

/// <param name="FrameFaceMm">Faccia del telaio.</param>
/// <param name="DividerFaceMm">Faccia di piantoni e traversi del telaio.</param>
/// <param name="SashOverlapMm">Sormonto laterale dell'anta sul telaio.</param>
/// <param name="MeetingOverlapMm">Sormonto centrale tra due ante.</param>
/// <param name="SashFaceMm">Faccia del profilo anta (0 se non nota: niente luci dei vetri).</param>
/// <param name="SashDividerFaceMm">Faccia di piantoni e traversi dell'anta.</param>
public sealed record GeometryDimensions(decimal FrameFaceMm, decimal DividerFaceMm, decimal SashOverlapMm, decimal MeetingOverlapMm, decimal SashFaceMm = 0, decimal SashDividerFaceMm = 0);
