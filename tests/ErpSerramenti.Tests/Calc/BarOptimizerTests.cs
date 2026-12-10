using ErpSerramenti.Calc.Cutting;
using Xunit;

namespace ErpSerramenti.Tests.Calc;

public sealed class BarOptimizerTests
{
    private static readonly CuttingSettings Settings = new(3m, 10m, 500m);

    private static List<CutPiece> Pieces(params decimal[] lengths) =>
        lengths.Select((l, i) => new CutPiece($"P{i + 1}", l, 45m, 45m)).ToList();

    [Fact]
    public void PiecesFittingOneBar_UseOneBar_WithTrimKerfAndOffcut()
    {
        var plan = BarOptimizer.Optimize(Pieces(1206, 1206, 1006, 1006), 6000m, Settings);

        var bar = Assert.Single(plan.Bars);
        Assert.Equal(4424m, bar.UsedMm);
        // 6000 - 10 intestatura - (4424 + 4 × 3 lama)
        Assert.Equal(1554m, bar.OffcutMm);
        Assert.True(bar.OffcutReusable);
        Assert.Equal(10m, bar.Pieces[0].StartMm);
        Assert.Equal(10m + 1206m + 3m, bar.Pieces[1].StartMm);
    }

    [Fact]
    public void BestFit_FillsBarsTightly()
    {
        // 3000 + 2984 riempie una barra (10 + 3003 + 2987 = 6000), 2000 + 2000 un'altra
        var plan = BarOptimizer.Optimize(Pieces(2000, 3000, 2000, 2984), 6000m, Settings);

        Assert.Equal(2, plan.BarCount);
        Assert.Equal(0m, plan.Bars[0].OffcutMm);
        Assert.Equal(new[] { 3000m, 2984m }, plan.Bars[0].Pieces.Select(p => p.Piece.LengthMm));
    }

    [Fact]
    public void PieceLongerThanBar_IsUnplaceable()
    {
        var plan = BarOptimizer.Optimize(Pieces(5995, 1000), 6000m, Settings);

        Assert.Single(plan.Unplaceable);
        Assert.Equal(1, plan.BarCount);
    }

    [Fact]
    public void ShortOffcut_IsWaste()
    {
        var plan = BarOptimizer.Optimize(Pieces(5800), 6000m, Settings);

        Assert.False(plan.Bars[0].OffcutReusable);
        Assert.Equal(200m, plan.TotalWasteMm);
    }
}
