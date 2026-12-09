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
        bool mirrored)
    {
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
            return new WindowLayoutCalculator().Compute(
                layout, widthMm, heightMm,
                new GeometryDimensions(frameFaceMm, dividerFaceMm, sashOverlapMm, meetingOverlapMm),
                infos, mirrored);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
