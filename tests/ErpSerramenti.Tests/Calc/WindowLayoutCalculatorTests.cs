using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Technical;
using Xunit;

namespace ErpSerramenti.Tests.Calc;

public sealed class WindowLayoutCalculatorTests
{
    private static readonly GeometryDimensions Dims = new(60, 80, 8, 10);

    private static readonly IReadOnlyDictionary<int, SashOpeningInfo> Openings =
        new Dictionary<int, SashOpeningInfo>
        {
            [1] = new("DK destra", OpeningMovement.TiltTurn, true, SashSide.Left, SashSide.Right),
            [2] = new("Battente", OpeningMovement.Casement, false, null, SashSide.Left),
        };

    private static readonly WindowLayoutCalculator Calculator = new();

    [Fact]
    public void TwoSashesSameZone_UseMeetingOverlap()
    {
        var root = FrameZone.Leaf(2, 1);
        var result = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false);

        Assert.Equal(1200m, result.WidthMm);
        Assert.Equal(1400m, result.HeightMm);
        Assert.Equal(60m, result.FrameFaceMm);

        // 2 sashes
        Assert.Equal(2, result.Sashes.Count);

        // No dividers, no fixed glasses
        Assert.Empty(result.Dividers);
        Assert.Empty(result.FixedGlasses);

        // Sash 0 (OpeningId 2, no handle)
        var s0 = result.Sashes[0];
        Assert.Equal(1, s0.Index);
        Assert.Equal(2, s0.OpeningId);
        Assert.Equal(OpeningMovement.Casement, s0.Movement);
        Assert.False(s0.HasHandle);
        Assert.Null(s0.HandleSide);
        Assert.Equal(SashSide.Left, s0.HingeSide);
        Assert.False(s0.IsOverlapping);
        Assert.Equal(52m, s0.Rect.X);
        Assert.Equal(52m, s0.Rect.Y);
        Assert.Equal(553m, s0.Rect.Width);
        Assert.Equal(1296m, s0.Rect.Height);

        // Sash 1 (OpeningId 1, has handle → sormonta)
        var s1 = result.Sashes[1];
        Assert.Equal(2, s1.Index);
        Assert.Equal(1, s1.OpeningId);
        Assert.Equal(OpeningMovement.TiltTurn, s1.Movement);
        Assert.True(s1.HasHandle);
        Assert.Equal(SashSide.Left, s1.HandleSide);
        Assert.Equal(SashSide.Right, s1.HingeSide);
        Assert.True(s1.IsOverlapping);
        Assert.Equal(595m, s1.Rect.X);
        Assert.Equal(52m, s1.Rect.Y);
        Assert.Equal(553m, s1.Rect.Width);
        Assert.Equal(1296m, s1.Rect.Height);
    }

    [Fact]
    public void ExplicitOverlappingIndex_Wins()
    {
        var root = FrameZone.Leaf(2, 1);
        root.OverlappingIndex = 0;
        var result = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false);

        Assert.Equal(2, result.Sashes.Count);

        // Sash 0 (OpeningId 2) is explicitly set as overlapping
        Assert.True(result.Sashes[0].IsOverlapping);
        Assert.Equal(2, result.Sashes[0].OpeningId);

        // Sash 1 (OpeningId 1) is NOT overlapping
        Assert.False(result.Sashes[1].IsOverlapping);
        Assert.Equal(1, result.Sashes[1].OpeningId);
    }

    [Fact]
    public void MullionWithSashAndFixedGlass()
    {
        // Split(Mullions, Leaf(1), Leaf())
        // Light: 1080 x 1280, X=60, Y=60
        // Each part: (1080 - 80) / 2 = 500
        // Divider: X=60+500=560, W=80, Y=60, H=1280
        // Leaf(1) light: X=60, W=500 → sash X=52, W=516
        // Leaf() light: X=640, W=500 → fixed glass X=640, W=500
        var root = FrameZone.Split(ZoneKind.Mullions, FrameZone.Leaf(1), FrameZone.Leaf());
        var result = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false);

        // One vertical divider
        Assert.Single(result.Dividers);
        var div = result.Dividers[0];
        Assert.True(div.IsVertical);
        Assert.Equal(560m, div.Rect.X);
        Assert.Equal(60m, div.Rect.Y);
        Assert.Equal(80m, div.Rect.Width);
        Assert.Equal(1280m, div.Rect.Height);

        // One fixed glass
        Assert.Single(result.FixedGlasses);
        var fg = result.FixedGlasses[0];
        Assert.Equal(640m, fg.Rect.X);
        Assert.Equal(60m, fg.Rect.Y);
        Assert.Equal(500m, fg.Rect.Width);
        Assert.Equal(1280m, fg.Rect.Height);
        Assert.Equal("1", fg.ZonePath);

        // One sash
        Assert.Single(result.Sashes);
        var sash = result.Sashes[0];
        Assert.Equal(52m, sash.Rect.X);
        Assert.Equal(52m, sash.Rect.Y);
        Assert.Equal(516m, sash.Rect.Width);
        Assert.Equal(1296m, sash.Rect.Height);
        Assert.Equal("0", sash.ZonePath);
        Assert.False(sash.IsOverlapping);
    }

    [Fact]
    public void TransomWithWeights()
    {
        // Split(Transoms, Leaf() Weight=1, Leaf(1) Weight=3)
        // Light: 880 x 1380, X=60, Y=60
        // Usable: 1380 - 80 = 1300
        // Top (weight 1): 1300/4 = 325
        // Bottom (weight 3): 1300*3/4 = 975
        // Divider: Y = 60 + 325 = 385, H=80, W=880
        // Top fixed glass: X=60, Y=60, W=880, H=325
        // Bottom light: X=60, Y=465, W=880, H=975
        // Sash: Y=465-8=457, H=975+16=991, X=52, W=896
        var topLeaf = FrameZone.Leaf();
        topLeaf.Weight = 1m;
        var bottomLeaf = FrameZone.Leaf(1);
        bottomLeaf.Weight = 3m;
        var root = FrameZone.Split(ZoneKind.Transoms, topLeaf, bottomLeaf);
        var result = Calculator.Compute(root, 1000m, 1500m, Dims, Openings, false);

        // One horizontal divider
        Assert.Single(result.Dividers);
        var div = result.Dividers[0];
        Assert.False(div.IsVertical);
        Assert.Equal(60m, div.Rect.X);
        Assert.Equal(385m, div.Rect.Y);
        Assert.Equal(880m, div.Rect.Width);
        Assert.Equal(80m, div.Rect.Height);

        // One fixed glass (top)
        Assert.Single(result.FixedGlasses);
        var fg = result.FixedGlasses[0];
        Assert.Equal(60m, fg.Rect.X);
        Assert.Equal(60m, fg.Rect.Y);
        Assert.Equal(880m, fg.Rect.Width);
        Assert.Equal(325m, fg.Rect.Height);

        // One sash (bottom)
        Assert.Single(result.Sashes);
        var sash = result.Sashes[0];
        Assert.Equal(52m, sash.Rect.X);
        Assert.Equal(457m, sash.Rect.Y);
        Assert.Equal(896m, sash.Rect.Width);
        Assert.Equal(991m, sash.Rect.Height);
    }

    [Fact]
    public void Mirrored_FlipsXAndSides()
    {
        var root = FrameZone.Leaf(2, 1);
        var result = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, true);

        Assert.Equal(2, result.Sashes.Count);

        // After mirroring, sashes are re-sorted by X and renumbered from 1
        // Original sash 1 (OpeningId 1): X=595 → mirrored X = 1200-595-553 = 52
        // Original sash 0 (OpeningId 2): X=52 → mirrored X = 1200-52-553 = 595
        // So OpeningId 1 is now first (Index 1), OpeningId 2 is second (Index 2)

        var s0 = result.Sashes[0];
        Assert.Equal(1, s0.Index);
        Assert.Equal(1, s0.OpeningId);
        Assert.Equal(52m, s0.Rect.X);
        // Original OpeningId 1: HingeSide=Right, HandleSide=Left
        // Mirrored: HingeSide=Left, HandleSide=Right
        Assert.Equal(SashSide.Left, s0.HingeSide);
        Assert.Equal(SashSide.Right, s0.HandleSide);

        var s1 = result.Sashes[1];
        Assert.Equal(2, s1.Index);
        Assert.Equal(2, s1.OpeningId);
        Assert.Equal(595m, s1.Rect.X);
        // Original OpeningId 2: HingeSide=Left, HandleSide=null
        // Mirrored: HingeSide=Right, HandleSide=null
        Assert.Equal(SashSide.Right, s1.HingeSide);
    }

    [Fact]
    public void ZonesHaveNestedPaths()
    {
        // Split(Mullions, Leaf(1), Split(Transoms, Leaf(), Leaf(2)))
        // Expected paths: "", "0", "1", "1.0", "1.1"
        var root = FrameZone.Split(
            ZoneKind.Mullions,
            FrameZone.Leaf(1),
            FrameZone.Split(ZoneKind.Transoms, FrameZone.Leaf(), FrameZone.Leaf(2)));

        var result = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false);

        var paths = result.Zones.Select(z => z.Path).OrderBy(p => p).ToList();
        Assert.Equal(new[] { "", "0", "1", "1.0", "1.1" }, paths);
    }

    [Fact]
    public void TooSmall_Throws()
    {
        var root = FrameZone.Leaf(1);
        Assert.Throws<ArgumentException>(() =>
            Calculator.Compute(root, 100m, 100m, Dims, Openings, false));
    }

    [Fact]
    public void UnknownOpening_Throws()
    {
        var root = FrameZone.Leaf(99);
        Assert.Throws<ArgumentException>(() =>
            Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false));
    }

    [Fact]
    public void FrameMullion_CustomAxis_MovesDivider()
    {
        var root = FrameZone.Split(ZoneKind.Mullions, FrameZone.Leaf(), FrameZone.Leaf());
        var plain = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false);
        var axis = Assert.Single(plain.Axes);
        Assert.Equal(600m, axis.AxisMm);
        Assert.False(axis.IsCustom);

        var moved = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false,
            new Dictionary<string, decimal> { [axis.Key] = 400m });

        Assert.Equal(360m, moved.Dividers[0].Rect.X);        // 400 - 80/2
        Assert.Equal(300m, moved.FixedGlasses[0].Rect.Width); // 360 - 60
        Assert.Equal(400m, moved.Axes[0].AxisMm);
        Assert.True(moved.Axes[0].IsCustom);
    }

    [Fact]
    public void FrameMullion_CustomAxis_MirroredIsMeasuredAsSeen()
    {
        var root = FrameZone.Split(ZoneKind.Mullions, FrameZone.Leaf(1), FrameZone.Leaf());
        var key = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, true).Axes[0].Key;

        var g = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, true,
            new Dictionary<string, decimal> { [key] = 400m });

        Assert.Equal(400m, g.Axes[0].AxisMm);
        Assert.Equal(360m, g.Dividers[0].Rect.X);
        // Specchiata: l'anta sta a destra del piantone
        Assert.True(g.Sashes[0].Rect.X > 400m);
    }

    [Fact]
    public void FrameTransom_AxisMeasuredFromBottom()
    {
        var root = FrameZone.Split(ZoneKind.Transoms, FrameZone.Leaf(), FrameZone.Leaf());
        var key = Calculator.Compute(root, 1000m, 2000m, Dims, Openings, false).Axes[0].Key;

        var g = Calculator.Compute(root, 1000m, 2000m, Dims, Openings, false,
            new Dictionary<string, decimal> { [key] = 1500m });

        // Asse a 1500 dal basso = 500 dall'alto
        Assert.Equal(460m, g.Dividers[0].Rect.Y);
        Assert.Equal(1500m, g.Axes[0].AxisMm);
    }

    [Fact]
    public void SashGrid_EqualGlasses()
    {
        var root = FrameZone.Leaf(2);
        root.SashGrids.Add(new SashGrid { Transoms = 2 });
        var dims = Dims with { SashFaceMm = 70m, SashDividerFaceMm = 60m };

        var g = Calculator.Compute(root, 1000m, 1400m, dims, Openings, false);

        var sash = Assert.Single(g.Sashes);
        Assert.Equal(3, sash.Lights.Count);
        Assert.Equal(2, sash.Dividers.Count);
        Assert.Single(sash.Lights.Select(l => l.Height).Distinct());
        Assert.Equal(2, g.Axes.Count(a => a.IsSash && !a.IsVertical));
    }

    [Fact]
    public void SashGrid_TransomAndMullion_MakeFourGlasses_WithCustomTransom()
    {
        var root = FrameZone.Leaf(2);
        root.SashGrids.Add(new SashGrid { Transoms = 1, Mullions = 1 });
        var dims = Dims with { SashFaceMm = 70m, SashDividerFaceMm = 60m };
        var first = Calculator.Compute(root, 1000m, 1400m, dims, Openings, false);
        var transom = first.Axes.Single(a => a.IsSash && !a.IsVertical);

        var g = Calculator.Compute(root, 1000m, 1400m, dims, Openings, false,
            new Dictionary<string, decimal> { [transom.Key] = 500m });

        var sash = g.Sashes[0];
        Assert.Equal(4, sash.Lights.Count);
        Assert.Equal(3, sash.Dividers.Count); // 1 traverso + 2 tratti di piantone
        var t = sash.Dividers.Single(d => !d.IsVertical);
        Assert.Equal(sash.Rect.Y + sash.Rect.Height - 500m - 30m, t.Rect.Y);
        Assert.Equal(2, g.Axes.Count(a => a.IsSash));
    }

    [Fact]
    public void InvalidAxis_Throws()
    {
        var root = FrameZone.Split(ZoneKind.Mullions, FrameZone.Leaf(), FrameZone.Leaf());
        var key = Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false).Axes[0].Key;

        Assert.Throws<ArgumentException>(() => Calculator.Compute(root, 1200m, 1400m, Dims, Openings, false,
            new Dictionary<string, decimal> { [key] = 50m }));
    }
}
