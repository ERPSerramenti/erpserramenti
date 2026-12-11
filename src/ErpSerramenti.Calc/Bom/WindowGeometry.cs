using ErpSerramenti.Domain.Profiles;
namespace ErpSerramenti.Calc.Bom;

using ErpSerramenti.Domain.Technical;

public sealed record SashOpeningInfo(string Name, OpeningMovement Movement, bool HasHandle, SashSide? HandleSide, SashSide HingeSide);

public sealed record GeoRect(decimal X, decimal Y, decimal Width, decimal Height);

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
}

/// <param name="FrameFaceMm">Faccia del telaio.</param>
/// <param name="DividerFaceMm">Faccia di piantoni e traversi del telaio.</param>
/// <param name="SashOverlapMm">Sormonto laterale dell'anta sul telaio.</param>
/// <param name="MeetingOverlapMm">Sormonto centrale tra due ante.</param>
/// <param name="SashFaceMm">Faccia del profilo anta (0 se non nota: niente luci dei vetri).</param>
/// <param name="SashDividerFaceMm">Faccia di piantoni e traversi dell'anta.</param>
public sealed record GeometryDimensions(decimal FrameFaceMm, decimal DividerFaceMm, decimal SashOverlapMm, decimal MeetingOverlapMm, decimal SashFaceMm = 0, decimal SashDividerFaceMm = 0);
