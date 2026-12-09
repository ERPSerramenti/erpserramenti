using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Calc.Hardware;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Profiles;
using Xunit;

namespace ErpSerramenti.Tests.Calc;

public class MaterialCostCalculatorTests
{
    private static BomResult BuildBom() => new(
        Cuts: new List<ProfileCut>
        {
            new(1, "T60", ProfileRole.Frame, 2, 1200, 1206, 45, 45),
            new(1, "T60", ProfileRole.Frame, 2, 1400, 1406, 45, 45)
        },
        Glass: new List<GlassPane> { new(2, 400, 500) },
        Sashes: new List<SashSize>(),
        Geometry: new WindowGeometry(1200, 1400, 70, [], [], [], []));

    private static readonly IReadOnlyList<HardwareLine> Hardware =
        new List<HardwareLine> { new(100, 3) };

    private static readonly IReadOnlyDictionary<int, decimal> Weights =
        new Dictionary<int, decimal> { [1] = 1.5m };

    private static readonly Func<string, int, UnitCost?> DefaultCostLookup = (kind, id) =>
    {
        if (kind == "Profilo" && id == 1) return new UnitCost(CostUnit.PerKilogram, 4m, 0);
        if (kind == "Vetro" && id == 9) return new UnitCost(CostUnit.PerSquareMeter, 40m, 0.5m);
        if (kind == "Ferramenta" && id == 100) return new UnitCost(CostUnit.PerPiece, 2.5m, 0);
        return null;
    };

    [Fact]
    public void Calculate_ReturnsExpectedLines()
    {
        var calculator = new MaterialCostCalculator();
        var bom = BuildBom();

        var lines = calculator.Calculate(bom, Hardware, 9, Weights, DefaultCostLookup);

        var profile = lines.Single(l => l.Kind == "Profilo");
        Assert.Equal(7.836m, profile.Quantity);
        Assert.Equal(31.34m, profile.Total);

        var glass = lines.Single(l => l.Kind == "Vetro");
        Assert.Equal(1.0m, glass.Quantity);
        Assert.Equal(40.00m, glass.Total);

        var hardware = lines.Single(l => l.Kind == "Ferramenta");
        Assert.Equal(3m, hardware.Quantity);
        Assert.Equal(7.50m, hardware.Total);
    }

    [Fact]
    public void Sum_ReturnsExpectedTotal()
    {
        var calculator = new MaterialCostCalculator();
        var bom = BuildBom();

        var lines = calculator.Calculate(bom, Hardware, 9, Weights, DefaultCostLookup);

        Assert.Equal(78.84m, MaterialCostCalculator.Sum(lines));
    }

    [Fact]
    public void Calculate_MissingCost_ThrowsInvalidOperationException()
    {
        var calculator = new MaterialCostCalculator();
        var bom = BuildBom();

        Func<string, int, UnitCost?> emptyLookup = (_, _) => null;

        Assert.Throws<InvalidOperationException>(
            () => calculator.Calculate(bom, Hardware, 9, Weights, emptyLookup));
    }

    [Fact]
    public void Calculate_ProfilePerMeter_ReturnsExpectedQuantityAndTotal()
    {
        var calculator = new MaterialCostCalculator();
        var bom = BuildBom();

        Func<string, int, UnitCost?> perMeterLookup = (kind, id) =>
        {
            if (kind == "Profilo" && id == 1) return new UnitCost(CostUnit.PerMeter, 10m, 0);
            if (kind == "Vetro" && id == 9) return new UnitCost(CostUnit.PerSquareMeter, 40m, 0.5m);
            if (kind == "Ferramenta" && id == 100) return new UnitCost(CostUnit.PerPiece, 2.5m, 0);
            return null;
        };

        var lines = calculator.Calculate(bom, Hardware, 9, Weights, perMeterLookup);

        var profile = lines.Single(l => l.Kind == "Profilo");
        Assert.Equal(5.224m, profile.Quantity);
        Assert.Equal(52.24m, profile.Total);
    }
}
