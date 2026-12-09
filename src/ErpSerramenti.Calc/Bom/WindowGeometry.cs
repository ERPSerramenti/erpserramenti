namespace ErpSerramenti.Calc.Bom;

using ErpSerramenti.Domain.Technical;

/// <summary>
/// Informazioni su un'apertura (anta) di una finestra.
/// </summary>
public sealed record SashOpeningInfo(string Name, OpeningMovement Movement, bool HasHandle, SashSide? HandleSide, SashSide HingeSide);

/// <summary>
/// Rettangolo geometrico in millimetri con origine in alto a sinistra del telaio esterno.
/// </summary>
public sealed record GeoRect(decimal X, decimal Y, decimal Width, decimal Height);

/// <summary>
/// Parte anta (anta mobile) con posizione, movimento e informazioni di apertura.
/// </summary>
public sealed record SashPart(int Index, int OpeningId, GeoRect Rect, OpeningMovement Movement, bool HasHandle, SashSide? HandleSide, SashSide HingeSide, bool IsOverlapping, string ZonePath);

/// <summary>
/// Vetro fisso in una zona senza aperture.
/// </summary>
public sealed record FixedGlassPart(GeoRect Rect, string ZonePath);

/// <summary>
/// Divisione strutturale: piantone verticale o traverso orizzontale.
/// </summary>
public sealed record DividerPart(bool IsVertical, GeoRect Rect);

/// <summary>
/// Zona dell'albero delle zone di un telaio.
/// </summary>
public sealed record ZonePart(string Path, ZoneKind Kind, GeoRect LightRect);

/// <summary>
/// Geometria completa di una finestra calcolata.
/// </summary>
public sealed record WindowGeometry(decimal WidthMm, decimal HeightMm, decimal FrameFaceMm, IReadOnlyList<SashPart> Sashes, IReadOnlyList<FixedGlassPart> FixedGlasses, IReadOnlyList<DividerPart> Dividers, IReadOnlyList<ZonePart> Zones);

/// <summary>
/// Dimensioni geometriche del telaio e dei sormonti.
/// </summary>
public sealed record GeometryDimensions(decimal FrameFaceMm, decimal DividerFaceMm, decimal SashOverlapMm, decimal MeetingOverlapMm);
