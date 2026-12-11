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

        TopShape? top = null;
        decimal calcHeight = spec.HeightMm;

        if (spec.ArchHeightMm.HasValue)
        {
            top = new ArchedTop(spec.WidthMm, spec.HeightMm, spec.ArchHeightMm.Value);
            calcHeight = top.BoxHeightMm;
        }
        else if (spec.HeightRightMm.HasValue && spec.HeightRightMm.Value != spec.HeightMm)
        {
            top = new SlantedTop(spec.WidthMm, spec.HeightMm, spec.HeightRightMm!.Value);
            calcHeight = top.BoxHeightMm;
        }

        var geometry = new WindowLayoutCalculator().Compute(
            spec.Layout,
            spec.WidthMm,
            calcHeight,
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

        geometry = geometry with { FrameCornerJoint = frame.CornerJoint, SashCornerJoint = sash?.CornerJoint ?? CornerJoint.Miter45 };

        if (top is not null)
            geometry = top.Apply(geometry, sash?.Dimensions.FaceWidth ?? 0m);

        // Frame cuts
        if (top is not null)
            AddShapeCuts(cuts, frame, ProfileRole.Frame, top.Slant(new GeoRect(0, 0, spec.WidthMm, top.BoxHeightMm)));
        else
            AddRectangleCuts(cuts, frame, ProfileRole.Frame, spec.WidthMm, spec.HeightMm);

        // Mullion / transom cuts from dividers
        foreach (var divider in geometry.Dividers)
        {
            if (mullion is null)
                continue;

            if (divider.IsVertical)
            {
                var r = divider.Rect;
                if (r.IsSlanted)
                {
                    var len = Math.Round(Math.Max(r.HeightLeft, r.HeightRight), 1, MidpointRounding.AwayFromZero);
                    var topAngle = 90m - r.TopTangentAngleAt(r.X + r.Width / 2);
                    cuts.Add(new ProfileCut(mullion.ProfileId, mullion.Code, ProfileRole.Mullion, 1, len, len, 90m, topAngle));
                }
                else
                {
                    cuts.Add(new ProfileCut(mullion.ProfileId, mullion.Code, ProfileRole.Mullion, 1, r.Height, r.Height, 90m, 90m));
                }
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
            decimal sashH = sashPart.Rect.IsSlanted
                ? Math.Round(Math.Max(sashPart.Rect.HeightLeft, sashPart.Rect.HeightRight), 1, MidpointRounding.AwayFromZero)
                : h;

            AddShapeCuts(cuts, sash, ProfileRole.Sash, sashPart.Rect);

            sashes.Add(new SashSize(sashPart.Index, w, sashH));

            // Piantoni e traversi dentro l'anta
            if (spec.SashMullion is { } sashMullion)
            {
                foreach (var d in sashPart.Dividers)
                {
                    if (d.IsVertical)
                    {
                        var r = d.Rect;
                        if (r.IsSlanted)
                        {
                            var len = Math.Round(Math.Max(r.HeightLeft, r.HeightRight), 1, MidpointRounding.AwayFromZero);
                            var topAngle = 90m - r.TopTangentAngleAt(r.X + r.Width / 2);
                            cuts.Add(new ProfileCut(sashMullion.ProfileId, sashMullion.Code, ProfileRole.Mullion, 1, len, len, 90m, topAngle));
                        }
                        else
                        {
                            cuts.Add(new ProfileCut(sashMullion.ProfileId, sashMullion.Code, ProfileRole.Mullion, 1, r.Height, r.Height, 90m, 90m));
                        }
                    }
                    else
                    {
                        cuts.Add(new ProfileCut(sashMullion.ProfileId, sashMullion.Code, ProfileRole.Transom, 1, d.Rect.Width, d.Rect.Width, 90m, 90m));
                    }
                }
            }

            // Un vetro e un giro di fermavetri per ogni luce dell'anta
            var lights = sashPart.Lights.Count > 0
                ? sashPart.Lights
                : [CreateDefaultLight(sashPart.Rect, sash.Dimensions.FaceWidth, geometry.Top)];

            foreach (var light in lights)
                AddLight(glass, cuts, light, sash, bead);
        }

        // Fixed glass parts
        foreach (var fixedPart in geometry.FixedGlasses)
            AddLight(glass, cuts, fixedPart.Rect, frame, bead);

        var aggregatedCuts = AggregateCuts(cuts);
        var aggregatedGlass = AggregateGlass(glass);

        return new BomResult(aggregatedCuts, aggregatedGlass, sashes, geometry);
    }

    /// <summary>Crea la luce di default per un'anta senza divisioni interne.</summary>
    private static decimal R1(decimal v) => Math.Round(v, 1, MidpointRounding.AwayFromZero);

    private static GeoRect CreateDefaultLight(GeoRect sashRect, decimal faceWidth, TopShape? top)
    {
        var rect = new GeoRect(
            sashRect.X + faceWidth,
            sashRect.Y + faceWidth,
            sashRect.Width - 2 * faceWidth,
            sashRect.Height - 2 * faceWidth);

        if (top is not null)
            rect = top.Slant(rect);

        return rect;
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

    /// <summary>Aggiunge i tagli per un profilo con lato superiore inclinato o rettangolare.</summary>
    private static void AddShapeCuts(List<ProfileCut> cuts, ProfileSpec profile, ProfileRole role, GeoRect rect)
    {
        if (!rect.IsSlanted)
        {
            AddRectangleCuts(cuts, profile, role, rect.Width, rect.Height);
            return;
        }

        decimal hl = rect.HeightLeft;
        decimal hr = rect.HeightRight;
        decimal w = rect.Width;
        decimal topLen = rect.TopLength;
        decimal angTL = Math.Round(rect.TopInteriorAngleLeft / 2m, 1, MidpointRounding.AwayFromZero);
        decimal angTR = Math.Round(rect.TopInteriorAngleRight / 2m, 1, MidpointRounding.AwayFromZero);
        decimal face = profile.Dimensions.FaceWidth;
        decimal weld = profile.WeldAllowanceMm;
        decimal? bendRadius = rect.IsArched ? Math.Round(rect.ArcRadiusMm!.Value, 0, MidpointRounding.AwayFromZero) : null;

        // Top side (always miter)
        var topNet = Math.Round(topLen, 1, MidpointRounding.AwayFromZero);
        var topCut = Math.Round(topLen + 2 * weld, 1, MidpointRounding.AwayFromZero);
        if (topNet <= 0)
            throw new ArgumentException("Il profilo è troppo largo per queste misure.");
        cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, topNet, topCut, angTL, angTR, bendRadius));

        switch (profile.CornerJoint)
        {
            case CornerJoint.Miter45:
            {
                var botNet = Math.Round(w, 1, MidpointRounding.AwayFromZero);
                var botCut = Math.Round(w + 2 * weld, 1, MidpointRounding.AwayFromZero);
                if (botNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, botNet, botCut, 45m, 45m));

                var leftNet = Math.Round(hl, 1, MidpointRounding.AwayFromZero);
                var leftCut = Math.Round(hl + 2 * weld, 1, MidpointRounding.AwayFromZero);
                if (leftNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, leftNet, leftCut, 45m, angTL));

                var rightNet = Math.Round(hr, 1, MidpointRounding.AwayFromZero);
                var rightCut = Math.Round(hr + 2 * weld, 1, MidpointRounding.AwayFromZero);
                if (rightNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, rightNet, rightCut, 45m, angTR));
                break;
            }

            case CornerJoint.Butt90VerticalThrough:
            {
                var botNet = Math.Round(w - 2 * face, 1, MidpointRounding.AwayFromZero);
                if (botNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, botNet, botNet, 90m, 90m));

                var leftNet = Math.Round(hl, 1, MidpointRounding.AwayFromZero);
                var leftCut = Math.Round(hl + weld, 1, MidpointRounding.AwayFromZero);
                if (leftNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, leftNet, leftCut, 90m, angTL));

                var rightNet = Math.Round(hr, 1, MidpointRounding.AwayFromZero);
                var rightCut = Math.Round(hr + weld, 1, MidpointRounding.AwayFromZero);
                if (rightNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, rightNet, rightCut, 90m, angTR));
                break;
            }

            case CornerJoint.Butt90HorizontalThrough:
            {
                var botNet = Math.Round(w, 1, MidpointRounding.AwayFromZero);
                if (botNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, botNet, botNet, 90m, 90m));

                var leftNet = Math.Round(hl - face, 1, MidpointRounding.AwayFromZero);
                var leftCut = Math.Round(hl - face + weld, 1, MidpointRounding.AwayFromZero);
                if (leftNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, leftNet, leftCut, 90m, angTL));

                var rightNet = Math.Round(hr - face, 1, MidpointRounding.AwayFromZero);
                var rightCut = Math.Round(hr - face + weld, 1, MidpointRounding.AwayFromZero);
                if (rightNet <= 0)
                    throw new ArgumentException("Il profilo è troppo largo per queste misure.");
                cuts.Add(new ProfileCut(profile.ProfileId, profile.Code, role, 1, rightNet, rightCut, 90m, angTR));
                break;
            }

            default:
                throw new ArgumentException("Giunzione degli angoli non riconosciuta.");
        }
    }

    /// <summary>Aggiunge il vetro e il fermavetri per una luce (rettangolare, inclinata o ad arco).</summary>
    private static void AddLight(List<GlassPane> glass, List<ProfileCut> cuts, GeoRect light, ProfileSpec glazingOwner, ProfileSpec? bead)
    {
        decimal gsw = light.Width + 2 * glazingOwner.Dimensions.GlazingDepth - 2 * glazingOwner.Dimensions.Clearance;

        if (!light.IsSlanted)
        {
            decimal gsh = light.Height + 2 * glazingOwner.Dimensions.GlazingDepth - 2 * glazingOwner.Dimensions.Clearance;
            glass.Add(new GlassPane(1, gsw, gsh));

            if (bead is not null)
            {
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, light.Width, light.Width, 45m, 45m));
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, light.Height, light.Height, 45m, 45m));
            }
        }
        else
        {
            decimal gshL = light.HeightLeft + 2 * glazingOwner.Dimensions.GlazingDepth - 2 * glazingOwner.Dimensions.Clearance;
            decimal gshR = light.HeightRight + 2 * glazingOwner.Dimensions.GlazingDepth - 2 * glazingOwner.Dimensions.Clearance;
            decimal? glassRadius = light.IsArched ? R1(light.ArcRadiusMm!.Value + glazingOwner.Dimensions.GlazingDepth - glazingOwner.Dimensions.Clearance) : null;
            decimal? glassMaxH = light.IsArched ? R1(light.MaxHeight + 2 * glazingOwner.Dimensions.GlazingDepth - 2 * glazingOwner.Dimensions.Clearance) : null;
            glass.Add(new GlassPane(1, R1(gsw), R1(gshL), R1(gshR), glassRadius, glassMaxH));

            if (bead is not null)
            {
                decimal angTL = Math.Round(light.TopInteriorAngleLeft / 2m, 1, MidpointRounding.AwayFromZero);
                decimal angTR = Math.Round(light.TopInteriorAngleRight / 2m, 1, MidpointRounding.AwayFromZero);
                decimal? bendRadius = light.IsArched ? Math.Round(light.ArcRadiusMm!.Value, 0, MidpointRounding.AwayFromZero) : null;

                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 1, light.Width, light.Width, 45m, 45m));
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 1, R1(light.HeightLeft), R1(light.HeightLeft), 45m, angTL));
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 1, R1(light.HeightRight), R1(light.HeightRight), 45m, angTR));
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 1, R1(light.TopLength), R1(light.TopLength), angTL, angTR, bendRadius));
            }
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
        if (spec.HeightRightMm.HasValue && spec.HeightRightMm.Value <= 0)
            throw new ArgumentException("L'altezza a destra deve essere maggiore di zero.");
        if (spec.ArchHeightMm.HasValue && spec.ArchHeightMm.Value <= spec.HeightMm)
            throw new ArgumentException("L'altezza in chiave deve essere maggiore dell'altezza ai lati.");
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
            .GroupBy(c => (c.ProfileId, c.Role, c.NetLengthMm, c.AngleStart, c.AngleEnd, c.BendRadiusMm))
            .Select(g => new ProfileCut(
                g.Key.ProfileId,
                g.First().Code,
                g.Key.Role,
                g.Sum(c => c.Quantity),
                g.Key.NetLengthMm,
                g.First().CutLengthMm,
                g.Key.AngleStart,
                g.Key.AngleEnd,
                g.Key.BendRadiusMm))
            .OrderBy(c => c.Role)
            .ThenByDescending(c => c.NetLengthMm)
            .ToList();

        return grouped;
    }

    private static IReadOnlyList<GlassPane> AggregateGlass(List<GlassPane> glass)
    {
        var grouped = glass
            .GroupBy(g => (g.WidthMm, g.HeightMm, g.HeightRightMm, g.RadiusMm, g.MaxHeightMm))
            .Select(g => new GlassPane(g.Sum(x => x.Quantity), g.Key.WidthMm, g.Key.HeightMm, g.Key.HeightRightMm, g.Key.RadiusMm, g.Key.MaxHeightMm))
            .ToList();

        return grouped;
    }
}
