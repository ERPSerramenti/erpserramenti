using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.Drawing;

/// <summary>
/// Calcola la geometria di una tipologia solo per disegnarla a video.
/// </summary>
public static class GeometryPreview
{
    /// <summary>
    /// Restituisce la geometria della tipologia, o null se le misure non bastano.
    /// </summary>
    public static WindowGeometry? Build(
        FrameZone? layout,
        IReadOnlyDictionary<int, Opening> openings,
        decimal widthMm,
        decimal heightMm,
        decimal frameFaceMm,
        decimal dividerFaceMm,
        decimal sashOverlapMm,
        decimal meetingOverlapMm,
        bool mirrored,
        decimal sashFaceMm = 0,
        decimal sashDividerFaceMm = 0,
        IReadOnlyDictionary<string, decimal>? axes = null)
    {
        return TryBuild(layout, openings, widthMm, heightMm, frameFaceMm, dividerFaceMm, sashOverlapMm,
            meetingOverlapMm, mirrored, sashFaceMm, sashDividerFaceMm, axes, out _);
    }

    /// <summary>
    /// Come <see cref="Build"/>, ma restituisce anche il messaggio se le misure non sono valide.
    /// </summary>
    public static WindowGeometry? TryBuild(
        FrameZone? layout,
        IReadOnlyDictionary<int, Opening> openings,
        decimal widthMm,
        decimal heightMm,
        decimal frameFaceMm,
        decimal dividerFaceMm,
        decimal sashOverlapMm,
        decimal meetingOverlapMm,
        bool mirrored,
        decimal sashFaceMm,
        decimal sashDividerFaceMm,
        IReadOnlyDictionary<string, decimal>? axes,
        out string? error,
        decimal? heightRightMm = null,
        decimal? archHeightMm = null)
    {
        error = null;
        if (layout is null || widthMm <= 0 || heightMm <= 0)
            return null;
        var infos = new Dictionary<int, SashOpeningInfo>();
        foreach (var id in layout.AllOpeningIds())
        {
            if (!openings.TryGetValue(id, out var o))
                return null;
            infos[id] = new SashOpeningInfo(o.Name, o.Movement, o.HasHandle, o.HandleSide, o.HingeSide);
        }
        try
        {
            // Finestra inclinata: si calcola il rettangolo che la contiene e poi si inclina il lato alto.
            // Finestra ad arco: altezza ai lati e altezza in chiave.
            TopShape? top = archHeightMm is decimal ah && ah > heightMm
                ? new ArchedTop(widthMm, heightMm, ah)
                : heightRightMm is decimal hr && hr > 0 && hr != heightMm
                    ? new SlantedTop(widthMm, heightMm, hr)
                    : null;
            var geometry = new WindowLayoutCalculator().Compute(
                layout, widthMm, top?.BoxHeightMm ?? heightMm,
                new GeometryDimensions(frameFaceMm, dividerFaceMm, sashOverlapMm, meetingOverlapMm, sashFaceMm, sashDividerFaceMm),
                infos, mirrored, axes);
            return top is null ? geometry : top.Apply(geometry, sashFaceMm);
        }
        catch (ArgumentException ex)
        {
            error = ex.Message;
            return null;
        }
    }
}
