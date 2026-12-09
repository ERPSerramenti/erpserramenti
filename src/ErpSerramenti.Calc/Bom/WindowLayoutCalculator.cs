using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Calcola la geometria della finestra a partire dall'albero delle zone,
/// le misure complessive e le informazioni sulle aperture.
/// </summary>
public sealed class WindowLayoutCalculator
{
    /// <summary>
    /// Calcola la geometria completa della finestra.
    /// </summary>
    /// <param name="root">Radice dell'albero delle zone del telaio.</param>
    /// <param name="widthMm">Larghezza totale del telaio in mm.</param>
    /// <param name="heightMm">Altezza totale del telaio in mm.</param>
    /// <param name="dims">Dimensioni dei profili (telaio, divisioni, sormonti).</param>
    /// <param name="openings">Dizionario delle informazioni sulle aperture per Id.</param>
    /// <param name="mirrored">Se true, specchia la geometria orizzontalmente.</param>
    /// <returns>La geometria calcolata della finestra.</returns>
    public WindowGeometry Compute(
        FrameZone root,
        decimal widthMm,
        decimal heightMm,
        GeometryDimensions dims,
        IReadOnlyDictionary<int, SashOpeningInfo> openings,
        bool mirrored)
    {
        decimal frameFace = dims.FrameFaceMm;
        decimal lightX = frameFace;
        decimal lightY = frameFace;
        decimal lightW = widthMm - 2m * frameFace;
        decimal lightH = heightMm - 2m * frameFace;

        if (lightW <= 0m || lightH <= 0m)
            throw new ArgumentException("Le misure sono troppo piccole per il telaio.");

        var zones = new List<ZonePart>();
        var sashes = new List<SashPart>();
        var fixedGlasses = new List<FixedGlassPart>();
        var dividers = new List<DividerPart>();
        int sashIndex = 0;

        Visit(root, new GeoRect(lightX, lightY, lightW, lightH), "",
            zones, sashes, fixedGlasses, dividers, dims, openings, ref sashIndex);

        if (mirrored)
        {
            sashes = MirrorSashes(sashes, widthMm);
            fixedGlasses = fixedGlasses
                .Select(fg => fg with { Rect = MirrorRect(fg.Rect, widthMm) })
                .ToList();
            dividers = dividers
                .Select(d => d with { Rect = MirrorRect(d.Rect, widthMm) })
                .ToList();
            zones = zones
                .Select(z => z with { LightRect = MirrorRect(z.LightRect, widthMm) })
                .ToList();
        }

        sashes = sashes
            .OrderBy(s => s.Rect.X)
            .ThenBy(s => s.Rect.Y)
            .ToList();

        var renumbered = new List<SashPart>(sashes.Count);
        for (int i = 0; i < sashes.Count; i++)
        {
            var s = sashes[i];
            renumbered.Add(s with
            {
                Index = i + 1,
                Rect = RoundRect(s.Rect)
            });
        }

        var roundedFixed = fixedGlasses
            .Select(fg => fg with { Rect = RoundRect(fg.Rect) })
            .ToList();

        var roundedDividers = dividers
            .Select(d => d with { Rect = RoundRect(d.Rect) })
            .ToList();

        var roundedZones = zones
            .Select(z => z with { LightRect = RoundRect(z.LightRect) })
            .ToList();

        return new WindowGeometry(
            Round2(widthMm),
            Round2(heightMm),
            Round2(frameFace),
            renumbered,
            roundedFixed,
            roundedDividers,
            roundedZones);
    }

    private static void Visit(
        FrameZone zone,
        GeoRect rect,
        string path,
        List<ZonePart> zones,
        List<SashPart> sashes,
        List<FixedGlassPart> fixedGlasses,
        List<DividerPart> dividers,
        GeometryDimensions dims,
        IReadOnlyDictionary<int, SashOpeningInfo> openings,
        ref int sashIndex)
    {
        zones.Add(new ZonePart(path, zone.Kind, rect));

        switch (zone.Kind)
        {
            case ZoneKind.Mullions:
                VisitMullions(zone, rect, path, zones, sashes, fixedGlasses,
                    dividers, dims, openings, ref sashIndex);
                break;

            case ZoneKind.Transoms:
                VisitTransoms(zone, rect, path, zones, sashes, fixedGlasses,
                    dividers, dims, openings, ref sashIndex);
                break;

            case ZoneKind.Leaf:
                VisitLeaf(zone, rect, path, sashes, fixedGlasses,
                    dims, openings, ref sashIndex);
                break;
        }
    }

    private static void VisitMullions(
        FrameZone zone,
        GeoRect rect,
        string path,
        List<ZonePart> zones,
        List<SashPart> sashes,
        List<FixedGlassPart> fixedGlasses,
        List<DividerPart> dividers,
        GeometryDimensions dims,
        IReadOnlyDictionary<int, SashOpeningInfo> openings,
        ref int sashIndex)
    {
        int n = zone.Children.Count;
        if (n == 0) return;

        decimal totalWeight = zone.Children.Sum(c => c.Weight);
        decimal usable = rect.Width - (n - 1) * dims.DividerFaceMm;
        decimal x = rect.X;

        for (int i = 0; i < n; i++)
        {
            var child = zone.Children[i];
            decimal childW = usable * child.Weight / totalWeight;
            string childPath = path == "" ? i.ToString() : path + "." + i;

            Visit(child, new GeoRect(x, rect.Y, childW, rect.Height),
                childPath, zones, sashes, fixedGlasses, dividers,
                dims, openings, ref sashIndex);

            x += childW;

            if (i < n - 1)
            {
                dividers.Add(new DividerPart(true,
                    new GeoRect(x, rect.Y, dims.DividerFaceMm, rect.Height)));
                x += dims.DividerFaceMm;
            }
        }
    }

    private static void VisitTransoms(
        FrameZone zone,
        GeoRect rect,
        string path,
        List<ZonePart> zones,
        List<SashPart> sashes,
        List<FixedGlassPart> fixedGlasses,
        List<DividerPart> dividers,
        GeometryDimensions dims,
        IReadOnlyDictionary<int, SashOpeningInfo> openings,
        ref int sashIndex)
    {
        int n = zone.Children.Count;
        if (n == 0) return;

        decimal totalWeight = zone.Children.Sum(c => c.Weight);
        decimal usable = rect.Height - (n - 1) * dims.DividerFaceMm;
        decimal y = rect.Y;

        for (int i = 0; i < n; i++)
        {
            var child = zone.Children[i];
            decimal childH = usable * child.Weight / totalWeight;
            string childPath = path == "" ? i.ToString() : path + "." + i;

            Visit(child, new GeoRect(rect.X, y, rect.Width, childH),
                childPath, zones, sashes, fixedGlasses, dividers,
                dims, openings, ref sashIndex);

            y += childH;

            if (i < n - 1)
            {
                dividers.Add(new DividerPart(false,
                    new GeoRect(rect.X, y, rect.Width, dims.DividerFaceMm)));
                y += dims.DividerFaceMm;
            }
        }
    }

    private static void VisitLeaf(
        FrameZone zone,
        GeoRect rect,
        string path,
        List<SashPart> sashes,
        List<FixedGlassPart> fixedGlasses,
        GeometryDimensions dims,
        IReadOnlyDictionary<int, SashOpeningInfo> openings,
        ref int sashIndex)
    {
        if (zone.OpeningIds.Count == 0)
        {
            fixedGlasses.Add(new FixedGlassPart(rect, path));
            return;
        }

        int k = zone.OpeningIds.Count;
        decimal sh = rect.Height + 2m * dims.SashOverlapMm;
        decimal y = rect.Y - dims.SashOverlapMm;
        decimal sw = (rect.Width + 2m * dims.SashOverlapMm
                      + (k - 1) * dims.MeetingOverlapMm) / k;

        int overlappingIdx = DetermineOverlappingIndex(zone, k, openings);

        for (int i = 0; i < k; i++)
        {
            int openingId = zone.OpeningIds[i];
            if (!openings.TryGetValue(openingId, out var info))
                throw new ArgumentException($"Apertura {openingId} non trovata.");

            decimal x = rect.X - dims.SashOverlapMm
                        + i * (sw - dims.MeetingOverlapMm);

            bool isOverlapping = (k >= 2) && (i == overlappingIdx);

            sashIndex++;
            sashes.Add(new SashPart(
                sashIndex,
                openingId,
                new GeoRect(x, y, sw, sh),
                info.Movement,
                info.HasHandle,
                info.HandleSide,
                info.HingeSide,
                isOverlapping,
                path));
        }
    }

    private static int DetermineOverlappingIndex(FrameZone zone, int k, IReadOnlyDictionary<int, SashOpeningInfo> openings)
    {
        if (k < 2) return -1;
        if (zone.OverlappingIndex.HasValue)
            return zone.OverlappingIndex.Value;
        // Di solito sormonta l'anta con la maniglia.
        for (int i = 0; i < zone.OpeningIds.Count; i++)
        {
            if (openings.TryGetValue(zone.OpeningIds[i], out var info) && info.HasHandle)
                return i;
        }
        return 0;
    }

    private static List<SashPart> MirrorSashes(List<SashPart> sashes, decimal widthMm)
    {
        return sashes.Select(s => s with
        {
            Rect = MirrorRect(s.Rect, widthMm),
            HandleSide = s.HandleSide.HasValue ? Mirror(s.HandleSide.Value) : (SashSide?)null,
            HingeSide = Mirror(s.HingeSide)
        }).ToList();
    }

    private static GeoRect MirrorRect(GeoRect r, decimal widthMm)
    {
        return new GeoRect(widthMm - r.X - r.Width, r.Y, r.Width, r.Height);
    }

    private static SashSide Mirror(SashSide s) => s switch
    {
        SashSide.Left => SashSide.Right,
        SashSide.Right => SashSide.Left,
        _ => s
    };

    private static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static GeoRect RoundRect(GeoRect r) =>
        new GeoRect(Round2(r.X), Round2(r.Y), Round2(r.Width), Round2(r.Height));
}
