using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Motore di calcolo della distinta base (BOM) per finestre.
/// </summary>
public sealed class WindowBomCalculator
{
    /// <summary>
    /// Calcola la distinta base completa per una finestra.
    /// </summary>
    /// <param name="spec">Specifiche della finestra.</param>
    /// <returns>Risultato con tagli profilo, vetri, dimensioni ante e geometria.</returns>
    /// <exception cref="ArgumentException">Se le specifiche non sono valide.</exception>
    public BomResult Calculate(WindowSpec spec)
    {
        Validate(spec);

        var cuts = new List<ProfileCut>();
        var glass = new List<GlassPane>();
        var sashes = new List<SashSize>();

        var frame = spec.Frame;
        var mullion = spec.Mullion;
        var sash = spec.Sash;
        var bead = spec.GlazingBead;

        var geometry = new WindowLayoutCalculator().Compute(
            spec.Layout,
            spec.WidthMm,
            spec.HeightMm,
            new GeometryDimensions(
                frame.Dimensions.FaceWidth,
                mullion?.Dimensions.FaceWidth ?? 0m,
                sash?.Dimensions.Overlap ?? 0m,
                sash?.MeetingOverlapMm ?? 0m,
                sash?.Dimensions.FaceWidth ?? 0m,
                spec.SashMullion?.Dimensions.FaceWidth ?? 0m),
            spec.Openings,
            spec.Mirrored,
            spec.DividerAxes);

        // Frame cuts: 2 horizontal (width) + 2 vertical (height)
        geometry = geometry with { FrameCornerJoint = frame.CornerJoint, SashCornerJoint = sash?.CornerJoint ?? CornerJoint.Miter45 };

        AddRectangleCuts(cuts, frame, ProfileRole.Frame, spec.WidthMm, spec.HeightMm);

        // Mullion / transom cuts from dividers
        foreach (var divider in geometry.Dividers)
        {
            if (mullion is null)
                continue;

            if (divider.IsVertical)
            {
                cuts.Add(new ProfileCut(mullion.ProfileId, mullion.Code, ProfileRole.Mullion, 1, divider.Rect.Height, divider.Rect.Height, 90m, 90m));
            }
            else
            {
                cuts.Add(new ProfileCut(mullion.ProfileId, mullion.Code, ProfileRole.Transom, 1, divider.Rect.Width, divider.Rect.Width, 90m, 90m));
            }
        }

        // Sash cuts, glass and glazing bead
        foreach (var sashPart in geometry.Sashes)
        {
            if (sash is null)
                continue;

            decimal w = sashPart.Rect.Width;
            decimal h = sashPart.Rect.Height;

            // Sash frame cuts: 2 vertical + 2 horizontal
            AddRectangleCuts(cuts, sash, ProfileRole.Sash, w, h);

            sashes.Add(new SashSize(sashPart.Index, w, h));

            // Piantoni e traversi dentro l'anta: tagli a 90°
            if (spec.SashMullion is { } sashMullion)
            {
                foreach (var d in sashPart.Dividers)
                {
                    cuts.Add(d.IsVertical
                        ? new ProfileCut(sashMullion.ProfileId, sashMullion.Code, ProfileRole.Mullion, 1, d.Rect.Height, d.Rect.Height, 90m, 90m)
                        : new ProfileCut(sashMullion.ProfileId, sashMullion.Code, ProfileRole.Transom, 1, d.Rect.Width, d.Rect.Width, 90m, 90m));
                }
            }

            // Un vetro e un giro di fermavetri per ogni luce dell'anta
            var lights = sashPart.Lights.Count > 0
                ? sashPart.Lights
                : [new GeoRect(0, 0, w - 2 * sash.Dimensions.FaceWidth, h - 2 * sash.Dimensions.FaceWidth)];
            foreach (var light in lights)
            {
                decimal slw = light.Width;
                decimal slh = light.Height;
                decimal gsw = slw + 2 * sash.Dimensions.GlazingDepth - 2 * sash.Dimensions.Clearance;
                decimal gsh = slh + 2 * sash.Dimensions.GlazingDepth - 2 * sash.Dimensions.Clearance;
                glass.Add(new GlassPane(1, gsw, gsh));

                if (bead is { })
                {
                    cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, slw, slw, 45m, 45m));
                    cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, slh, slh, 45m, 45m));
                }
            }
        }

        // Fixed glass parts
        foreach (var fixedPart in geometry.FixedGlasses)
        {
            decimal fw = fixedPart.Rect.Width;
            decimal fh = fixedPart.Rect.Height;

            decimal gfw = fw + 2 * frame.Dimensions.GlazingDepth - 2 * frame.Dimensions.Clearance;
            decimal gfh = fh + 2 * frame.Dimensions.GlazingDepth - 2 * frame.Dimensions.Clearance;
            glass.Add(new GlassPane(1, gfw, gfh));

            if (bead is { })
            {
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, fw, fw, 45m, 45m));
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, fh, fh, 45m, 45m));
            }
        }

        var aggregatedCuts = AggregateCuts(cuts);
        var aggregatedGlass = AggregateGlass(glass);

        return new BomResult(aggregatedCuts, aggregatedGlass, sashes, geometry);
    }

    /// <summary>Aggiunge i quattro lati di un telaio o di un'anta rettangolare, tagliati secondo la giunzione del profilo.</summary>
    private static void AddRectangleCuts(List<ProfileCut> cuts, ProfileSpec profile, ProfileRole role, decimal widthMm, decimal heightMm)
    {
        var faceWidth = profile.Dimensions.FaceWidth;
        var weld = profile.WeldAllowanceMm;

        switch (profile.CornerJoint)
        {
            case CornerJoint.Miter45:
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 2, widthMm, widthMm + 2 * weld, 45m, 45m));
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 2, heightMm, heightMm + 2 * weld, 45m, 45m));
                break;

            case CornerJoint.Butt90VerticalThrough:
                var shortV = widthMm - 2 * faceWidth;
                if (shortV <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 2, shortV, shortV, 90m, 90m));
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 2, heightMm, heightMm, 90m, 90m));
                break;

            case CornerJoint.Butt90HorizontalThrough:
                var shortH = heightMm - 2 * faceWidth;
                if (shortH <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 2, widthMm, widthMm, 90m, 90m));
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 2, shortH, shortH, 90m, 90m));
                break;

            default:
                throw new ArgumentException("Giunzione degli angoli non riconosciuta.");
        }
    }

    private static bool HasSashGrids(ErpSerramenti.Domain.Technical.FrameZone zone) =>
        zone.SashGrids.Any(g => g.HasDividers) || zone.Children.Any(HasSashGrids);

    private static void Validate(WindowSpec spec)
    {
        if (spec.WidthMm <= 0)
            throw new ArgumentException("La larghezza della finestra deve essere maggiore di zero.");
        if (spec.HeightMm <= 0)
            throw new ArgumentException("L'altezza della finestra deve essere maggiore di zero.");
        if (spec.Layout.CountSashes() > 12)
            throw new ArgumentException("Il numero di ante deve essere compreso tra 0 e 12.");
        if (spec.Layout.CountSashes() > 0 && spec.Sash is null)
            throw new ArgumentException("Il profilo anta è obbligatorio quando il numero di ante è maggiore di zero.");
        if (HasSashGrids(spec.Layout) && spec.SashMullion is null)
            throw new ArgumentException("Il profilo di piantoni e traversi dell'anta è obbligatorio quando le ante sono divise.");
        if (spec.Layout.CountDividers() > 0 && spec.Mullion is null)
            throw new ArgumentException("Il profilo del montante (piantone o traverso) è obbligatorio quando la tipologia ha divisioni.");
    }


    private static IReadOnlyList<ProfileCut> AggregateCuts(List<ProfileCut> cuts)
    {
        var grouped = cuts
            .GroupBy(c => (c.ProfileId, c.Role, c.NetLengthMm, c.AngleStart, c.AngleEnd))
            .Select(g => new ProfileCut(
                g.Key.ProfileId,
                g.First().Code,
                g.Key.Role,
                g.Sum(c => c.Quantity),
                g.Key.NetLengthMm,
                g.First().CutLengthMm,
                g.Key.AngleStart,
                g.Key.AngleEnd))
            .OrderBy(c => c.Role)
            .ThenByDescending(c => c.NetLengthMm)
            .ToList();

        return grouped;
    }

    private static IReadOnlyList<GlassPane> AggregateGlass(List<GlassPane> glass)
    {
        var grouped = glass
            .GroupBy(g => (g.WidthMm, g.HeightMm))
            .Select(g => new GlassPane(g.Sum(x => x.Quantity), g.Key.WidthMm, g.Key.HeightMm))
            .ToList();

        return grouped;
    }
}
