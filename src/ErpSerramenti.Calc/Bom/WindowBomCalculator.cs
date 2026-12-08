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
    /// <returns>Risultato con tagli profilo, vetri e dimensioni ante.</returns>
    /// <exception cref="ArgumentException">Se le specifiche non sono valide.</exception>
    public BomResult Calculate(WindowSpec spec)
    {
        Validate(spec);

        var cuts = new List<ProfileCut>();
        var glass = new List<GlassPane>();
        var sashes = new List<SashSize>();

        var frame = spec.Frame;
        decimal lw = spec.WidthMm - 2 * frame.Dimensions.FaceWidth;
        decimal lh = spec.HeightMm - 2 * frame.Dimensions.FaceWidth;

        // Frame cuts: 2 horizontal (width) + 2 vertical (height)
        decimal frameCutLengthW = spec.WidthMm + 2 * frame.WeldAllowanceMm;
        cuts.Add(new ProfileCut(frame.ProfileId, frame.Code, ProfileRole.Frame, 2, spec.WidthMm, frameCutLengthW, 45m, 45m));
        decimal frameCutLengthH = spec.HeightMm + 2 * frame.WeldAllowanceMm;
        cuts.Add(new ProfileCut(frame.ProfileId, frame.Code, ProfileRole.Frame, 2, spec.HeightMm, frameCutLengthH, 45m, 45m));

        if (spec.SashCount == 0)
        {
            // Fixed window
            decimal gw = lw + 2 * frame.Dimensions.GlazingDepth - 2 * frame.Dimensions.Clearance;
            decimal gh = lh + 2 * frame.Dimensions.GlazingDepth - 2 * frame.Dimensions.Clearance;
            glass.Add(new GlassPane(1, gw, gh));

            if (spec.GlazingBead is { } bead)
            {
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, lw, lw, 45m, 45m));
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2, lh, lh, 45m, 45m));
            }
        }
        else
        {
            var sash = spec.Sash!;
            int n = spec.SashCount;

            decimal sh = lh + 2 * sash.Dimensions.Overlap;
            decimal sw;

            if (n == 1)
            {
                sw = lw + 2 * sash.Dimensions.Overlap;
            }
            else if (spec.Mullion is { } mullion)
            {
                decimal b = (lw - (n - 1) * mullion.Dimensions.FaceWidth) / n;
                sw = b + 2 * sash.Dimensions.Overlap;

                cuts.Add(new ProfileCut(mullion.ProfileId, mullion.Code, ProfileRole.Mullion, n - 1, lh, lh, 90m, 90m));
            }
            else
            {
                sw = (lw + 2 * sash.Dimensions.Overlap + (n - 1) * spec.SashMeetingOverlapMm) / n;
            }

            // Sash frame cuts
            decimal sashCutLength = sw + 2 * sash.WeldAllowanceMm;
            cuts.Add(new ProfileCut(sash.ProfileId, sash.Code, ProfileRole.Sash, 2 * n, sw, sashCutLength, 45m, 45m));

            decimal sashCutLengthH = sh + 2 * sash.WeldAllowanceMm;
            cuts.Add(new ProfileCut(sash.ProfileId, sash.Code, ProfileRole.Sash, 2 * n, sh, sashCutLengthH, 45m, 45m));

            for (int i = 1; i <= n; i++)
            {
                sashes.Add(new SashSize(i, sw, sh));
            }

            // Glass per sash
            decimal slw = sw - 2 * sash.Dimensions.FaceWidth;
            decimal slh = sh - 2 * sash.Dimensions.FaceWidth;
            decimal gsw = slw + 2 * sash.Dimensions.GlazingDepth - 2 * sash.Dimensions.Clearance;
            decimal gsh = slh + 2 * sash.Dimensions.GlazingDepth - 2 * sash.Dimensions.Clearance;
            glass.Add(new GlassPane(n, gsw, gsh));

            if (spec.GlazingBead is { } bead)
            {
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2 * n, slw, slw, 45m, 45m));
                cuts.Add(new ProfileCut(bead.ProfileId, bead.Code, ProfileRole.GlazingBead, 2 * n, slh, slh, 45m, 45m));
            }
        }

        var aggregatedCuts = AggregateCuts(cuts);
        var aggregatedGlass = AggregateGlass(glass);

        return new BomResult(aggregatedCuts, aggregatedGlass, sashes);
    }

    private static void Validate(WindowSpec spec)
    {
        if (spec.WidthMm <= 0)
            throw new ArgumentException("La larghezza della finestra deve essere maggiore di zero.");
        if (spec.HeightMm <= 0)
            throw new ArgumentException("L'altezza della finestra deve essere maggiore di zero.");
        if (spec.SashCount < 0 || spec.SashCount > 6)
            throw new ArgumentException("Il numero di ante deve essere compreso tra 0 e 6.");
        if (spec.SashCount > 0 && spec.Sash is null)
            throw new ArgumentException("Il profilo anta è obbligatorio quando il numero di ante è maggiore di zero.");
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
