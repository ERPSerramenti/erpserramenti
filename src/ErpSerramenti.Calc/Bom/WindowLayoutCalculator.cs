using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Calcola la geometria della finestra a partire dall'albero delle zone,
/// le misure complessive e le informazioni sulle aperture.
/// </summary>
public sealed class WindowLayoutCalculator
{
    /// <summary>Larghezza minima di una parte tra due divisioni, in mm.</summary>
    private const decimal MinPartMm = 20m;

    /// <summary>
    /// Calcola la geometria completa della finestra.
    /// </summary>
    /// <param name="root">Radice dell'albero delle zone del telaio.</param>
    /// <param name="widthMm">Larghezza totale del telaio in mm.</param>
    /// <param name="heightMm">Altezza totale del telaio in mm.</param>
    /// <param name="dims">Dimensioni dei profili (telaio, divisioni, sormonti, anta).</param>
    /// <param name="openings">Dizionario delle informazioni sulle aperture per Id.</param>
    /// <param name="mirrored">Se true, specchia la geometria orizzontalmente.</param>
    /// <param name="axes">
    /// Quote in asse inserite dall'utente, per chiave di <see cref="DividerAxis"/>.
    /// Un gruppo usa le quote solo se ci sono tutte; altrimenti si ripartisce in parti uguali.
    /// </param>
    /// <returns>La geometria calcolata della finestra.</returns>
    public WindowGeometry Compute(
        FrameZone root,
        decimal widthMm,
        decimal heightMm,
        GeometryDimensions dims,
        IReadOnlyDictionary<int, SashOpeningInfo> openings,
        bool mirrored,
        IReadOnlyDictionary<string, decimal>? axes = null)
    {
        decimal frameFace = dims.FrameFaceMm;
        decimal lightW = widthMm - 2m * frameFace;
        decimal lightH = heightMm - 2m * frameFace;
        if (lightW <= 0m || lightH <= 0m)
            throw new ArgumentException("Le misure sono troppo piccole per il telaio.");

        var ctx = new Ctx(widthMm, heightMm, dims, openings, mirrored, axes ?? new Dictionary<string, decimal>());
        Visit(ctx, root, new GeoRect(frameFace, frameFace, lightW, lightH), "");

        var sashes = ctx.Sashes;
        var fixedGlasses = ctx.FixedGlasses;
        var dividers = ctx.Dividers;
        var zones = ctx.Zones;
        var frameAxes = ctx.FrameAxes;
        var sashInner = ctx.SashInner;

        if (mirrored)
        {
            sashes = MirrorSashes(sashes, widthMm);
            fixedGlasses = fixedGlasses.Select(fg => fg with { Rect = MirrorRect(fg.Rect, widthMm) }).ToList();
            dividers = dividers.Select(d => d with { Rect = MirrorRect(d.Rect, widthMm) }).ToList();
            zones = zones.Select(z => z with { LightRect = MirrorRect(z.LightRect, widthMm) }).ToList();
            frameAxes = frameAxes.Select(a => a with { Rect = MirrorRect(a.Rect, widthMm) }).ToList();
            sashInner = sashInner.Select(s => s with
            {
                Lights = s.Lights.Select(r => MirrorRect(r, widthMm)).ToList(),
                Dividers = s.Dividers.Select(d => d with { Rect = MirrorRect(d.Rect, widthMm) }).ToList(),
                InnerAxes = s.InnerAxes.Select(a => a with { Rect = MirrorRect(a.Rect, widthMm) }).ToList(),
            }).ToList();
        }

        // Ante numerate da sinistra a destra, come si vedono
        var order = sashes
            .Select((s, i) => (Sash: s, Inner: sashInner[i]))
            .OrderBy(x => x.Sash.Rect.X)
            .ThenBy(x => x.Sash.Rect.Y)
            .ToList();

        var renumbered = new List<SashPart>(order.Count);
        var axisList = new List<DividerAxis>();
        axisList.AddRange(BuildFrameAxes(frameAxes, heightMm));

        for (int i = 0; i < order.Count; i++)
        {
            var (s, inner) = order[i];
            var part = s with
            {
                Index = i + 1,
                Rect = RoundRect(s.Rect),
            };
            part = part with
            {
                Lights = inner.Lights.Select(RoundRect).ToList(),
                Dividers = inner.Dividers.Select(d => d with { Rect = RoundRect(d.Rect) }).ToList(),
            };
            renumbered.Add(part);
            axisList.AddRange(BuildSashAxes(inner.InnerAxes, s.Rect, i + 1));
        }

        return new WindowGeometry(
            Round2(widthMm),
            Round2(heightMm),
            Round2(frameFace),
            renumbered,
            fixedGlasses.Select(fg => fg with { Rect = RoundRect(fg.Rect) }).ToList(),
            dividers.Select(d => d with { Rect = RoundRect(d.Rect) }).ToList(),
            zones.Select(z => z with { LightRect = RoundRect(z.LightRect) }).ToList())
        {
            Axes = axisList,
        };
    }

    /// <summary>Stato di un calcolo.</summary>
    private sealed class Ctx(
        decimal widthMm,
        decimal heightMm,
        GeometryDimensions dims,
        IReadOnlyDictionary<int, SashOpeningInfo> openings,
        bool mirrored,
        IReadOnlyDictionary<string, decimal> axes)
    {
        public decimal WidthMm { get; } = widthMm;
        public decimal HeightMm { get; } = heightMm;
        public GeometryDimensions Dims { get; } = dims;
        public IReadOnlyDictionary<int, SashOpeningInfo> Openings { get; } = openings;
        public bool Mirrored { get; } = mirrored;
        public IReadOnlyDictionary<string, decimal> Axes { get; } = axes;
        public List<ZonePart> Zones { get; set; } = [];
        public List<SashPart> Sashes { get; set; } = [];
        public List<FixedGlassPart> FixedGlasses { get; set; } = [];
        public List<DividerPart> Dividers { get; set; } = [];
        public List<RawAxis> FrameAxes { get; set; } = [];

        /// <summary>Luci, divisioni e quote interne di ogni anta, nello stesso ordine di <see cref="Sashes"/>.</summary>
        public List<SashInner> SashInner { get; set; } = [];
    }

    /// <summary>Divisione con il gruppo a cui appartiene e se la quota è inserita.</summary>
    private sealed record RawAxis(string Group, bool IsVertical, GeoRect Rect, bool IsCustom);

    private sealed record SashInner(IReadOnlyList<GeoRect> Lights, IReadOnlyList<DividerPart> Dividers, IReadOnlyList<RawAxis> InnerAxes);

    private static void Visit(Ctx ctx, FrameZone zone, GeoRect rect, string path)
    {
        ctx.Zones.Add(new ZonePart(path, zone.Kind, rect));
        switch (zone.Kind)
        {
            case ZoneKind.Mullions:
            case ZoneKind.Transoms:
                VisitSplit(ctx, zone, rect, path, zone.Kind == ZoneKind.Mullions);
                break;
            case ZoneKind.Leaf:
                VisitLeaf(ctx, zone, rect, path);
                break;
        }
    }

    private static void VisitSplit(Ctx ctx, FrameZone zone, GeoRect rect, string path, bool vertical)
    {
        int n = zone.Children.Count;
        if (n == 0) return;
        decimal face = ctx.Dims.DividerFaceMm;
        decimal start = vertical ? rect.X : rect.Y;
        decimal length = vertical ? rect.Width : rect.Height;
        string group = $"F|{path}";

        // Centri delle divisioni lungo l'asse (coordinate assolute, non specchiate, y dall'alto)
        var centers = CustomFrameCenters(ctx, group, n - 1, vertical, start, length, face);
        bool custom = centers is not null;
        if (centers is null)
        {
            decimal totalWeight = zone.Children.Sum(c => c.Weight);
            decimal usable = length - (n - 1) * face;
            centers = [];
            decimal pos = start;
            for (int i = 0; i < n - 1; i++)
            {
                pos += usable * zone.Children[i].Weight / totalWeight;
                centers.Add(pos + face / 2m);
                pos += face;
            }
        }

        decimal from = start;
        for (int i = 0; i < n; i++)
        {
            decimal to = i < n - 1 ? centers[i] - face / 2m : start + length;
            string childPath = path == "" ? i.ToString() : path + "." + i;
            var childRect = vertical
                ? new GeoRect(from, rect.Y, to - from, rect.Height)
                : new GeoRect(rect.X, from, rect.Width, to - from);
            Visit(ctx, zone.Children[i], childRect, childPath);
            if (i < n - 1)
            {
                var dRect = vertical
                    ? new GeoRect(to, rect.Y, face, rect.Height)
                    : new GeoRect(rect.X, to, rect.Width, face);
                ctx.Dividers.Add(new DividerPart(vertical, dRect));
                ctx.FrameAxes.Add(new RawAxis(group, vertical, dRect, custom));
                from = to + face;
            }
        }
    }

    /// <summary>
    /// Quote inserite per un gruppo del telaio, convertite in centri non specchiati (y dall'alto), in ordine.
    /// Null se il gruppo non ha tutte le quote.
    /// </summary>
    private static List<decimal>? CustomFrameCenters(Ctx ctx, string group, int count, bool vertical,
        decimal start, decimal length, decimal face)
    {
        var seen = ReadGroup(ctx.Axes, group, count);
        if (seen is null) return null;

        // Quote come si vedono → coordinate del calcolo
        IEnumerable<decimal> converted = vertical
            ? (ctx.Mirrored ? seen.Select(a => ctx.WidthMm - a) : seen)
            : seen.Select(b => ctx.HeightMm - b);
        var centers = converted.OrderBy(c => c).ToList();
        CheckCenters(centers, start, length, face, vertical ? "piantoni del telaio" : "traversi del telaio");
        return centers;
    }

    private static List<decimal>? ReadGroup(IReadOnlyDictionary<string, decimal> axes, string group, int count)
    {
        var values = new List<decimal>(count);
        for (int i = 0; i < count; i++)
        {
            if (!axes.TryGetValue($"{group}|{i}", out var v))
                return null;
            values.Add(v);
        }
        return values;
    }

    private static void CheckCenters(List<decimal> centers, decimal start, decimal length, decimal face, string what)
    {
        decimal prevEnd = start;
        foreach (var c in centers)
        {
            if (c - face / 2m - prevEnd < MinPartMm)
                throw new ArgumentException($"Le misure dei {what} non sono valide: le parti devono essere larghe almeno {MinPartMm:0} mm e le quote in ordine.");
            prevEnd = c + face / 2m;
        }
        if (start + length - prevEnd < MinPartMm)
            throw new ArgumentException($"Le misure dei {what} non sono valide: l'ultima parte è troppo piccola.");
    }

    private static void VisitLeaf(Ctx ctx, FrameZone zone, GeoRect rect, string path)
    {
        if (zone.OpeningIds.Count == 0)
        {
            ctx.FixedGlasses.Add(new FixedGlassPart(rect, path));
            return;
        }

        var dims = ctx.Dims;
        int k = zone.OpeningIds.Count;
        decimal sh = rect.Height + 2m * dims.SashOverlapMm;
        decimal y = rect.Y - dims.SashOverlapMm;
        decimal sw = (rect.Width + 2m * dims.SashOverlapMm + (k - 1) * dims.MeetingOverlapMm) / k;
        int overlappingIdx = DetermineOverlappingIndex(zone, k, ctx.Openings);

        for (int i = 0; i < k; i++)
        {
            int openingId = zone.OpeningIds[i];
            if (!ctx.Openings.TryGetValue(openingId, out var info))
                throw new ArgumentException($"Apertura {openingId} non trovata.");
            decimal x = rect.X - dims.SashOverlapMm + i * (sw - dims.MeetingOverlapMm);
            bool isOverlapping = (k >= 2) && (i == overlappingIdx);
            var sashRect = new GeoRect(x, y, sw, sh);
            ctx.Sashes.Add(new SashPart(0, openingId, sashRect, info.Movement, info.HasHandle,
                info.HandleSide, info.HingeSide, isOverlapping, path));
            ctx.SashInner.Add(SplitSash(ctx, sashRect, zone.GridAt(i), $"S|{path}|{i}"));
        }
    }

    /// <summary>Luci dei vetri e divisioni interne di un'anta (coordinate non specchiate).</summary>
    private static SashInner SplitSash(Ctx ctx, GeoRect sash, SashGrid? grid, string keyPrefix)
    {
        decimal face = ctx.Dims.SashFaceMm;
        if (face <= 0m)
            return new SashInner([], [], []);

        var light = new GeoRect(sash.X + face, sash.Y + face, sash.Width - 2m * face, sash.Height - 2m * face);
        if (light.Width <= 0m || light.Height <= 0m)
            throw new ArgumentException("L'anta è troppo piccola per il profilo scelto.");
        if (grid is null)
            return new SashInner([light], [], []);

        decimal d = ctx.Dims.SashDividerFaceMm;
        var dividers = new List<DividerPart>();
        var raw = new List<RawAxis>();

        // Traversi: da parte a parte, quote dal bordo esterno in basso dell'anta
        string hGroup = keyPrefix + "|H";
        var hCenters = SashCenters(ctx, hGroup, grid.Transoms, vertical: false, sash, light.Y, light.Height, d, out bool hCustom);
        var rows = new List<(decimal From, decimal To)>();
        decimal rowFrom = light.Y;
        foreach (var c in hCenters)
        {
            rows.Add((rowFrom, c - d / 2m));
            var r = new GeoRect(light.X, c - d / 2m, light.Width, d);
            dividers.Add(new DividerPart(false, r));
            raw.Add(new RawAxis(hGroup, false, r, hCustom));
            rowFrom = c + d / 2m;
        }
        rows.Add((rowFrom, light.Y + light.Height));

        // Piantoni: tra un traverso e l'altro, alla stessa quota in ogni fila
        string vGroup = keyPrefix + "|V";
        var vCenters = SashCenters(ctx, vGroup, grid.Mullions, vertical: true, sash, light.X, light.Width, d, out bool vCustom);
        var lights = new List<GeoRect>();
        bool firstRow = true;
        foreach (var (from, to) in rows)
        {
            decimal colFrom = light.X;
            foreach (var c in vCenters)
            {
                lights.Add(new GeoRect(colFrom, from, c - d / 2m - colFrom, to - from));
                var r = new GeoRect(c - d / 2m, from, d, to - from);
                dividers.Add(new DividerPart(true, r));
                // Una sola quota per piantone (la prima fila)
                if (firstRow)
                    raw.Add(new RawAxis(vGroup, true, r, vCustom));
                colFrom = c + d / 2m;
            }
            lights.Add(new GeoRect(colFrom, from, light.X + light.Width - colFrom, to - from));
            firstRow = false;
        }

        return new SashInner(lights, dividers, raw);
    }

    /// <summary>
    /// Centri delle divisioni dell'anta lungo un asse: dalle quote inserite (dal bordo esterno dell'anta)
    /// oppure con i vetri tutti uguali.
    /// </summary>
    private static List<decimal> SashCenters(Ctx ctx, string group, int count, bool vertical, GeoRect sash,
        decimal start, decimal length, decimal face, out bool custom)
    {
        custom = false;
        if (count <= 0) return [];

        var seen = ReadGroup(ctx.Axes, group, count);
        if (seen is not null)
        {
            IEnumerable<decimal> converted = vertical
                ? seen.Select(a => ctx.Mirrored ? sash.X + sash.Width - a : sash.X + a)
                : seen.Select(b => sash.Y + sash.Height - b);
            var centers = converted.OrderBy(c => c).ToList();
            CheckCenters(centers, start, length, face, vertical ? "piantoni dell'anta" : "traversi dell'anta");
            custom = true;
            return centers;
        }

        // Vetri uguali
        decimal piece = (length - count * face) / (count + 1);
        if (piece < MinPartMm)
            throw new ArgumentException("L'anta è troppo piccola per tutte le divisioni scelte.");
        var result = new List<decimal>(count);
        for (int i = 0; i < count; i++)
            result.Add(start + (i + 1) * piece + i * face + face / 2m);
        return result;
    }

    /// <summary>Quote del telaio come si vedono, numerate da sinistra o dal basso.</summary>
    private static IEnumerable<DividerAxis> BuildFrameAxes(List<RawAxis> raw, decimal heightMm)
    {
        int mullionNo = 0, transomNo = 0;
        foreach (var group in raw.GroupBy(a => a.Group))
        {
            var items = group.ToList();
            bool vertical = items[0].IsVertical;
            var ordered = vertical
                ? items.OrderBy(a => a.Rect.X).ToList()
                : items.OrderByDescending(a => a.Rect.Y).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                var a = ordered[i];
                decimal axis = vertical
                    ? a.Rect.X + a.Rect.Width / 2m
                    : heightMm - (a.Rect.Y + a.Rect.Height / 2m);
                string label = vertical ? $"Piantone {++mullionNo} telaio" : $"Traverso {++transomNo} telaio";
                yield return new DividerAxis($"{group.Key}|{i}", group.Key, label, vertical, false, Round2(axis), a.IsCustom);
            }
        }
    }

    /// <summary>Quote dentro un'anta, dal suo bordo esterno sinistro o in basso.</summary>
    private static IEnumerable<DividerAxis> BuildSashAxes(IReadOnlyList<RawAxis> raw, GeoRect sash, int sashIndex)
    {
        foreach (var group in raw.GroupBy(a => a.Group))
        {
            var items = group.ToList();
            bool vertical = items[0].IsVertical;
            var ordered = vertical
                ? items.OrderBy(a => a.Rect.X).ToList()
                : items.OrderByDescending(a => a.Rect.Y).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                var a = ordered[i];
                decimal axis = vertical
                    ? a.Rect.X + a.Rect.Width / 2m - sash.X
                    : sash.Y + sash.Height - (a.Rect.Y + a.Rect.Height / 2m);
                string label = vertical ? $"Piantone {i + 1} anta {sashIndex}" : $"Traverso {i + 1} anta {sashIndex}";
                yield return new DividerAxis($"{group.Key}|{i}", group.Key, label, vertical, true, Round2(axis), a.IsCustom);
            }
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

    private static GeoRect MirrorRect(GeoRect r, decimal widthMm) =>
        new(widthMm - r.X - r.Width, r.Y, r.Width, r.Height);

    private static SashSide Mirror(SashSide s) => s switch
    {
        SashSide.Left => SashSide.Right,
        SashSide.Right => SashSide.Left,
        _ => s
    };

    private static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static GeoRect RoundRect(GeoRect r) =>
        new(Round2(r.X), Round2(r.Y), Round2(r.Width), Round2(r.Height));
}
