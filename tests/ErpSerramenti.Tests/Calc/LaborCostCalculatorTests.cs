using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using Xunit;

namespace ErpSerramenti.Tests.Calc;

public class LaborCostCalculatorTests
{
    [Fact]
    public void Calculate_AllZeroSettings_ReturnsEmptyList()
    {
        var settings = new CostSettings();

        var result = LaborCostCalculator.Calculate(settings, 1000, 1500, 2, 400m);

        Assert.Empty(result);
    }

    [Fact]
    public void Calculate_WithLaborSettings_ReturnsCorrectLaborLine()
    {
        var settings = new CostSettings();
        settings.Update(30m, 60m, 15m, 10m, 0m, 0m);

        // 1000×1500 con 2 ante: 60 + 15*2 + 10*(1000*1500/1_000_000) = 60 + 30 + 15 = 105 minuti
        // ore = 105 / 60 = 1,75; totale = 1,75 * 30 = 52,50
        var result = LaborCostCalculator.Calculate(settings, 1000, 1500, 2, 0m);

        Assert.Single(result);
        Assert.Equal("Manodopera", result[0].Kind);
        Assert.Equal(1.75m, result[0].Quantity);
        Assert.Equal(30m, result[0].UnitAmount);
        Assert.Equal(52.50m, result[0].Total);
    }

    [Fact]
    public void Calculate_WithOverhead_ReturnsCorrectOverheadLine()
    {
        var settings = new CostSettings();
        settings.Update(30m, 60m, 15m, 10m, 10m, 0m);

        // Manodopera: 105 min → 1,75 h → 52,50 €
        // Base = 400 (materiali) + 52,50 (manodopera) = 452,50
        // Spese generali 10% = 45,25
        var result = LaborCostCalculator.Calculate(settings, 1000, 1500, 2, 400m);

        Assert.Equal(2, result.Count);

        var laborLine = result[0];
        Assert.Equal("Manodopera", laborLine.Kind);
        Assert.Equal(52.50m, laborLine.Total);

        var overheadLine = result[1];
        Assert.Equal("Spese generali", overheadLine.Kind);
        Assert.Equal(45.25m, overheadLine.Total);
    }

    [Fact]
    public void MarkupPriceFor_WithMarkup_ReturnsCorrectPrice()
    {
        var settings = new CostSettings();
        settings.Update(0m, 0m, 0m, 0m, 0m, 40m);

        var result = settings.MarkupPriceFor(500m);

        Assert.NotNull(result);
        Assert.Equal(700m, result.Value);
    }

    [Fact]
    public void MarkupPriceFor_WithZeroMarkup_ReturnsNull()
    {
        var settings = new CostSettings();
        settings.Update(0m, 0m, 0m, 0m, 0m, 0m);

        var result = settings.MarkupPriceFor(500m);

        Assert.Null(result);
    }

    [Fact]
    public void Update_NegativeHourlyRate_ThrowsDomainException()
    {
        var settings = new CostSettings();

        var ex = Assert.Throws<DomainException>(() =>
            settings.Update(-1m, 0m, 0m, 0m, 0m, 0m));

        Assert.Contains("costo orario", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Update_OverheadPercentTooHigh_ThrowsDomainException()
    {
        var settings = new CostSettings();

        var ex = Assert.Throws<DomainException>(() =>
            settings.Update(0m, 0m, 0m, 0m, 301m, 0m));

        Assert.Contains("spese generali", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
