using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using Xunit;

namespace ErpSerramenti.Tests.Domain;

public class FinishTests
{
    private static Finish CreateFinish(
        string code = "RAL9010",
        string name = "Bianco",
        FinishType type = FinishType.Painted,
        FinishSide side = FinishSide.Both,
        string? colorReference = "RAL 9010",
        CostUnit costUnit = CostUnit.PerMeter,
        decimal costAmount = 1.5m,
        decimal salesSurchargePercent = 10m)
        => new(code, name, type, side, colorReference, costUnit, costAmount, salesSurchargePercent);

    [Fact]
    public void Constructor_NormalizesCode()
    {
        var finish = CreateFinish(code: "  ral9010 ");
        Assert.Equal("RAL9010", finish.Code);
    }

    [Fact]
    public void Constructor_EmptyCode_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateFinish(code: ""));
    }

    [Fact]
    public void Constructor_CodeTooLong_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateFinish(code: new string('A', 21)));
    }

    [Fact]
    public void Constructor_EmptyName_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateFinish(name: ""));
    }

    [Fact]
    public void Constructor_InvalidCostUnit_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateFinish(costUnit: CostUnit.PerPiece));
    }

    [Fact]
    public void Constructor_NegativeCost_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateFinish(costAmount: -1m));
    }

    [Fact]
    public void Constructor_SalesSurchargeOver1000_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateFinish(salesSurchargePercent: 1001m));
    }

    [Fact]
    public void CalculateCost_PerMeter_ReturnsCorrectValue()
    {
        var finish = CreateFinish(costUnit: CostUnit.PerMeter, costAmount: 1.20m);
        var result = finish.CalculateCost(2.5m, 0m);
        Assert.Equal(3.0000m, result);
    }

    [Fact]
    public void CalculateCost_PerKilogram_ReturnsCorrectValue()
    {
        var finish = CreateFinish(costUnit: CostUnit.PerKilogram, costAmount: 2.00m);
        var result = finish.CalculateCost(2.5m, 1.8m);
        Assert.Equal(9.0000m, result);
    }

    [Fact]
    public void CalculateCost_NegativeLength_ThrowsArgumentOutOfRange()
    {
        var finish = CreateFinish();
        Assert.Throws<ArgumentOutOfRangeException>(() => finish.CalculateCost(-1m, 0m));
    }

    [Fact]
    public void Constructor_WhitespaceColorReference_BecomesNull()
    {
        var finish = CreateFinish(colorReference: "  ");
        Assert.Null(finish.ColorReference);
    }
}
