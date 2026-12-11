using ErpSerramenti.Calc.Bom;
using Xunit;

namespace ErpSerramenti.Tests.Calc;

public class ArcBendingTests
{
    [Fact]
    public void Describe_HalfCircle()
    {
        var piece = ArcBending.Describe(500m, 1570.8m, 60m);

        Assert.Equal(180.0m, piece.AngleDeg);
        Assert.Equal(1000.0m, piece.ChordMm);
        Assert.Equal(500.0m, piece.RiseMm);
        Assert.Equal(440m, piece.InnerRadiusMm);
        Assert.Equal(1382.3m, piece.InnerLengthMm);
    }

    [Fact]
    public void Describe_RadiusNotAboveFace_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            ArcBending.Describe(50m, 100m, 60m));
    }

    [Fact]
    public void Segments_HalfCircle_SixPieces()
    {
        var piece = ArcBending.Describe(500m, 1570.8m, 60m);
        var seg = ArcBending.Segments(piece);

        Assert.Equal(6, seg.Count);
        Assert.Equal(30.0m, seg.SegmentAngleDeg);
        Assert.Equal(15.0m, seg.EndCutAngleDeg);
        Assert.Equal(258.8m, seg.BlankLengthMm);
        Assert.Equal(75.0m, seg.BlankWidthMm);
    }

    [Fact]
    public void ArcPoints_EndsAndTop()
    {
        var points = ArcBending.ArcPoints(100m, 90m, 2);

        Assert.Equal(3, points.Count);

        // Punto centrale (top): X=0, Y=100
        Assert.Equal(0m, points[1].X);
        Assert.Equal(100m, points[1].Y);

        // Primo punto: angolo -45° → X = 100*sin(-45°) ≈ -70.71, Y = 100*cos(-45°) ≈ 70.71
        Assert.Equal(-70.71m, points[0].X);
        Assert.Equal(70.71m, points[0].Y);
    }
}
