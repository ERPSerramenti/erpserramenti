using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Technical;
using Xunit;

namespace ErpSerramenti.Tests.Calc;

public sealed class WindowBomCalculatorTests
{
    private static readonly ProfileSpec Frame = new(1, "T60", new ProfileDimensions(60, 70, 0, 0, 20, 2), 1.5m, 3m);
    private static readonly ProfileSpec Sash = new(2, "A80", new ProfileDimensions(80, 70, 8, 0, 20, 2), 1.2m, 3m);
    private static readonly ProfileSpec Bead = new(3, "FV", new ProfileDimensions(15, 20, 0, 0, 0, 0), 0.2m, 0m);
    private static readonly ProfileSpec Mullion = new(4, "M80", new ProfileDimensions(80, 70, 0, 0, 0, 0), 1.6m, 0m);

    private static readonly WindowBomCalculator Calculator = new();

    private const int MainId = 1;
    private const int SecondaryId = 2;

    private static readonly IReadOnlyDictionary<int, SashOpeningInfo> Openings = new Dictionary<int, SashOpeningInfo>
    {
        [MainId] = new("DK destra", OpeningMovement.TiltTurn, true, SashSide.Left, SashSide.Right),
        [SecondaryId] = new("Battente secondaria", OpeningMovement.Casement, false, null, SashSide.Left),
    };

    /// <summary>
    /// Tipologia di prova: con il montante ogni anta ha la sua zona tra i piantoni,
    /// senza montante le ante stanno nella stessa zona (sormonto centrale).
    /// </summary>
    private static WindowSpec Spec(int w, int h, int sashes, ProfileSpec frame, ProfileSpec? sash,
        ProfileSpec? bead, ProfileSpec? mullion, decimal meeting, bool mirrored = false)
    {
        var ids = Enumerable.Repeat(SecondaryId, Math.Max(sashes - 1, 0)).Concat(sashes > 0 ? [MainId] : []).ToArray();
        var layout = mullion is not null && sashes >= 2
            ? FrameZone.Split(ZoneKind.Mullions, ids.Select(id => FrameZone.Leaf(id)).ToArray())
            : FrameZone.Leaf(ids);
        return new WindowSpec(w, h, layout, Openings, mirrored, frame,
            sash is null ? null : sash with { MeetingOverlapMm = meeting }, bead, mullion);
    }

    private static ProfileCut Cut(BomResult r, ProfileRole role, decimal net) =>
        r.Cuts.Single(c => c.Role == role && c.NetLengthMm == net);

    [Fact]
    public void TwoSashMeeting_TwoSashes_CorrectFrameCuts()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, Bead, null, 10m);
        var result = Calculator.Calculate(spec);

        var frameH = Cut(result, ProfileRole.Frame, 1200m);
        Assert.Equal(2, frameH.Quantity);
        Assert.Equal(1206m, frameH.CutLengthMm);
        Assert.Equal(45m, frameH.AngleStart);
        Assert.Equal(45m, frameH.AngleEnd);

        var frameV = Cut(result, ProfileRole.Frame, 1400m);
        Assert.Equal(2, frameV.Quantity);
        Assert.Equal(1406m, frameV.CutLengthMm);
        Assert.Equal(45m, frameV.AngleStart);
        Assert.Equal(45m, frameV.AngleEnd);
    }

    [Fact]
    public void TwoSashMeeting_TwoSashes_CorrectSashCuts()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, Bead, null, 10m);
        var result = Calculator.Calculate(spec);

        var sashV = Cut(result, ProfileRole.Sash, 553m);
        Assert.Equal(4, sashV.Quantity);
        Assert.Equal(559m, sashV.CutLengthMm);

        var sashH = Cut(result, ProfileRole.Sash, 1296m);
        Assert.Equal(4, sashH.Quantity);
        Assert.Equal(1302m, sashH.CutLengthMm);
    }

    [Fact]
    public void TwoSashMeeting_TwoSashes_CorrectSashSizes()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, Bead, null, 10m);
        var result = Calculator.Calculate(spec);

        Assert.Equal(2, result.Sashes.Count);
        Assert.All(result.Sashes, s =>
        {
            Assert.Equal(553m, s.WidthMm);
            Assert.Equal(1296m, s.HeightMm);
        });
    }

    [Fact]
    public void TwoSashMeeting_TwoSashes_CorrectGlass()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, Bead, null, 10m);
        var result = Calculator.Calculate(spec);

        Assert.Single(result.Glass);
        Assert.Equal(2, result.Glass[0].Quantity);
        Assert.Equal(429m, result.Glass[0].WidthMm);
        Assert.Equal(1172m, result.Glass[0].HeightMm);
    }

    [Fact]
    public void TwoSashMeeting_TwoSashes_CorrectGlazingBeadCuts()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, Bead, null, 10m);
        var result = Calculator.Calculate(spec);

        var beadV = Cut(result, ProfileRole.GlazingBead, 393m);
        Assert.Equal(4, beadV.Quantity);
        Assert.Equal(393m, beadV.CutLengthMm);

        var beadH = Cut(result, ProfileRole.GlazingBead, 1136m);
        Assert.Equal(4, beadH.Quantity);
    }

    [Fact]
    public void TwoSashMeeting_TwoSashes_CorrectTotalWeight()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, Bead, null, 10m);
        var result = Calculator.Calculate(spec);

        var weights = new Dictionary<int, decimal> { [1] = 1.5m, [2] = 1.2m, [3] = 0.2m };
        Assert.Equal(17.992m, result.TotalWeightKg(weights));
    }

    [Fact]
    public void FixedWindow_CorrectGlass()
    {
        var spec = Spec(1000, 1000, 0, Frame, null, Bead, null, 0m);
        var result = Calculator.Calculate(spec);

        Assert.Single(result.Glass);
        Assert.Equal(1, result.Glass[0].Quantity);
        Assert.Equal(916m, result.Glass[0].WidthMm);
        Assert.Equal(916m, result.Glass[0].HeightMm);
    }

    [Fact]
    public void FixedWindow_CorrectGlazingBeadCuts()
    {
        var spec = Spec(1000, 1000, 0, Frame, null, Bead, null, 0m);
        var result = Calculator.Calculate(spec);

        var bead = Cut(result, ProfileRole.GlazingBead, 880m);
        Assert.Equal(4, bead.Quantity);
    }

    [Fact]
    public void FixedWindow_NoSashSizes()
    {
        var spec = Spec(1000, 1000, 0, Frame, null, Bead, null, 0m);
        var result = Calculator.Calculate(spec);

        Assert.Empty(result.Sashes);
    }

    [Fact]
    public void TwoSashWithMullion_CorrectSashSizes()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, null, Mullion, 0m);
        var result = Calculator.Calculate(spec);

        Assert.Equal(2, result.Sashes.Count);
        Assert.All(result.Sashes, s =>
        {
            Assert.Equal(516m, s.WidthMm);
            Assert.Equal(1296m, s.HeightMm);
        });
    }

    [Fact]
    public void TwoSashWithMullion_CorrectMullionCut()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, null, Mullion, 0m);
        var result = Calculator.Calculate(spec);

        var mullion = Cut(result, ProfileRole.Mullion, 1280m);
        Assert.Equal(1, mullion.Quantity);
        Assert.Equal(90m, mullion.AngleStart);
        Assert.Equal(90m, mullion.AngleEnd);
        Assert.Equal(1280m, mullion.CutLengthMm);
    }

    [Fact]
    public void TwoSashWithMullion_NoGlazingBeadCuts()
    {
        var spec = Spec(1200, 1400, 2, Frame, Sash, null, Mullion, 0m);
        var result = Calculator.Calculate(spec);

        Assert.DoesNotContain(result.Cuts, c => c.Role == ProfileRole.GlazingBead);
    }

    [Fact]
    public void SingleSash_CorrectSashSize()
    {
        var spec = Spec(800, 1200, 1, Frame, Sash, Bead, null, 0m);
        var result = Calculator.Calculate(spec);

        Assert.Single(result.Sashes);
        Assert.Equal(696m, result.Sashes[0].WidthMm);
        Assert.Equal(1096m, result.Sashes[0].HeightMm);
    }

    [Fact]
    public void TwoSashWithNullSash_ThrowsArgumentException()
    {
        var spec = Spec(1200, 1400, 2, Frame, null, Bead, null, 10m);
        Assert.Throws<ArgumentException>(() => Calculator.Calculate(spec));
    }

    [Fact]
    public void ZeroWidth_ThrowsArgumentException()
    {
        var spec = Spec(0, 1400, 2, Frame, Sash, Bead, null, 10m);
        Assert.Throws<ArgumentException>(() => Calculator.Calculate(spec));
    }

    [Fact]
    public void SashCountThirteen_ThrowsArgumentException()
    {
        var spec = Spec(1200, 1400, 13, Frame, Sash, Bead, null, 10m);
        Assert.Throws<ArgumentException>(() => Calculator.Calculate(spec));
    }

    [Fact]
    public void SashWithTransom_AddsCutGlassAndBeads()
    {
        var layout = FrameZone.Leaf(MainId);
        layout.SashGrids.Add(new SashGrid { Transoms = 1 });
        var sashMullion = new ProfileSpec(5, "TA60", new ProfileDimensions(60, 70, 0, 0, 0, 0), 1m, 0m);
        var spec = new WindowSpec(1000, 1400, layout, Openings, false, Frame, Sash, Bead, null, sashMullion);

        var r = Calculator.Calculate(spec);

        // Anta: 1000 - 2·60 + 2·8 = 896 larga; luce 896 - 2·80 = 736
        var transom = Assert.Single(r.Cuts, c => c.ProfileId == 5);
        Assert.Equal(ProfileRole.Transom, transom.Role);
        Assert.Equal(736m, transom.NetLengthMm);
        Assert.Equal(90m, transom.AngleStart);
        Assert.Equal(2, r.Glass.Sum(g => g.Quantity));
        // Due giri di fermavetri: 4 pezzi orizzontali da 736
        Assert.Equal(4, r.Cuts.Where(c => c.Role == ProfileRole.GlazingBead && c.NetLengthMm == 736m).Sum(c => c.Quantity));
    }

    [Fact]
    public void SashGrid_WithoutSashMullionProfile_Throws()
    {
        var layout = FrameZone.Leaf(MainId);
        layout.SashGrids.Add(new SashGrid { Mullions = 1 });
        var spec = new WindowSpec(1000, 1400, layout, Openings, false, Frame, Sash, Bead, null);

        Assert.Throws<ArgumentException>(() => Calculator.Calculate(spec));
    }

        [Fact]
        public void Frame90VerticalThrough_VerticalsFull_HorizontalsBetween()
        {
            var frame90 = Frame with { CornerJoint = CornerJoint.Butt90VerticalThrough };
            var spec = Spec(1200, 1400, 0, frame90, null, null, null, 0m);
            var result = Calculator.Calculate(spec);

            var verticals = Cut(result, ProfileRole.Frame, 1400m);
            Assert.Equal(2, verticals.Quantity);
            Assert.Equal(1400m, verticals.CutLengthMm);
            Assert.Equal(90m, verticals.AngleStart);
            Assert.Equal(90m, verticals.AngleEnd);

            var horizontals = Cut(result, ProfileRole.Frame, 1080m);
            Assert.Equal(2, horizontals.Quantity);
            Assert.Equal(1080m, horizontals.CutLengthMm);
            Assert.Equal(90m, horizontals.AngleStart);
            Assert.Equal(90m, horizontals.AngleEnd);
        }

        [Fact]
        public void Frame90HorizontalThrough_HorizontalsFull_VerticalsBetween()
        {
            var frame90 = Frame with { CornerJoint = CornerJoint.Butt90HorizontalThrough };
            var spec = Spec(1200, 1400, 0, frame90, null, null, null, 0m);
            var result = Calculator.Calculate(spec);

            var horizontals = Cut(result, ProfileRole.Frame, 1200m);
            Assert.Equal(2, horizontals.Quantity);
            Assert.Equal(1200m, horizontals.CutLengthMm);
            Assert.Equal(90m, horizontals.AngleStart);
            Assert.Equal(90m, horizontals.AngleEnd);

            var verticals = Cut(result, ProfileRole.Frame, 1280m);
            Assert.Equal(2, verticals.Quantity);
            Assert.Equal(1280m, verticals.CutLengthMm);
            Assert.Equal(90m, verticals.AngleStart);
            Assert.Equal(90m, verticals.AngleEnd);
        }

        [Fact]
        public void Frame90_TooNarrow_Throws()
        {
            var frame90 = Frame with { CornerJoint = CornerJoint.Butt90VerticalThrough };
            var spec = Spec(100, 1400, 0, frame90, null, null, null, 0m);
            Assert.Throws<ArgumentException>(() => Calculator.Calculate(spec));
        }

        [Fact]
        public void Slanted_FixedWindow_FrameCutsAndShapedGlass()
        {
            var spec = new WindowSpec(1000, 1000, FrameZone.Leaf(), Openings, false, Frame, null, Bead, null, HeightRightMm: 1500);
            var r = Calculator.Calculate(spec);

            var top = r.Cuts.Single(c => c.Role == ProfileRole.Frame && c.NetLengthMm == 1118.0m && c.AngleEnd == 31.7m);
            Assert.Equal(1124.0m, top.CutLengthMm);
            Assert.Equal(58.3m, top.AngleStart);

            var bottom = r.Cuts.Single(c => c.Role == ProfileRole.Frame && c.NetLengthMm == 1000 && c.AngleStart == 45 && c.AngleEnd == 45);
            Assert.Equal(1006, bottom.CutLengthMm);

            var left = r.Cuts.Single(c => c.Role == ProfileRole.Frame && c.NetLengthMm == 1000 && c.AngleStart == 45 && c.AngleEnd == 58.3m);
            Assert.Equal(1006, left.CutLengthMm);

            var right = r.Cuts.Single(c => c.Role == ProfileRole.Frame && c.NetLengthMm == 1500 && c.AngleStart == 45 && c.AngleEnd == 31.7m);
            Assert.Equal(1506, right.CutLengthMm);

            var g = Assert.Single(r.Glass);
            Assert.Equal(916m, g.WidthMm);
            Assert.Equal(938.9m, g.HeightMm);
            Assert.Equal(1378.9m, g.HeightRightMm);
            Assert.True(g.IsShaped);
        }

        [Fact]
        public void Slanted_TransomAboveLowestPoint_Throws()
        {
            var layout = FrameZone.Split(ZoneKind.Transoms, FrameZone.Leaf(), FrameZone.Leaf());
            var spec = new WindowSpec(1000, 600, layout, Openings, false, Frame, null, Bead, Mullion, HeightRightMm: 2000);
            Assert.Throws<ArgumentException>(() => Calculator.Calculate(spec));
        }

    [Fact]
    public void RoundArch_FixedWindow_CurvedTopAndArchedGlass()
    {
    var spec = new WindowSpec(1000, 1000, FrameZone.Leaf(), Openings, false, Frame, null, Bead, null, ArchHeightMm: 1500);
    var r = Calculator.Calculate(spec);

    // telaio ad arco (curvo in alto)
    var top = r.Cuts.Single(c => c.Role == ProfileRole.Frame && c.BendRadiusMm == 500m);
    Assert.Equal(1570.8m, top.NetLengthMm);
    Assert.Equal(1576.8m, top.CutLengthMm);
    Assert.Equal(90m, top.AngleStart);
    Assert.Equal(90m, top.AngleEnd);

    // montanti laterali
    var side = r.Cuts.Single(c => c.Role == ProfileRole.Frame && c.AngleEnd == 90m && c.BendRadiusMm == null);
    Assert.Equal(2, side.Quantity);
    Assert.Equal(1000m, side.NetLengthMm);
    Assert.Equal(45m, side.AngleStart);

    // traverso basso
    var bottom = r.Cuts.Single(c => c.Role == ProfileRole.Frame && c.AngleStart == 45m && c.AngleEnd == 45m);
    Assert.Equal(1000m, bottom.NetLengthMm);

    // vetro sagomato
    var g = Assert.Single(r.Glass);
    Assert.Equal(916m, g.WidthMm);
    Assert.Equal(976m, g.HeightMm);
    Assert.Equal(976m, g.HeightRightMm);
    Assert.Equal(458m, g.RadiusMm);
    Assert.Equal(1416m, g.MaxHeightMm);
    Assert.True(g.IsShaped);
    }

    [Fact]
    public void Arch_TotalNotAboveSides_Throws()
    {
    // arco pari ai montanti: la freccia sarebbe 0, non valido
    Assert.Throws<ArgumentException>(() =>
            Calculator.Calculate(new WindowSpec(1000, 1000, FrameZone.Leaf(), Openings, false, Frame, null, Bead, null, ArchHeightMm: 1000)));

    // freccia 600 > raggio 500: arco non geometricamente possibile
    Assert.Throws<ArgumentException>(() =>
            Calculator.Calculate(new WindowSpec(1000, 1000, FrameZone.Leaf(), Openings, false, Frame, null, Bead, null, ArchHeightMm: 1600)));
    }
}
