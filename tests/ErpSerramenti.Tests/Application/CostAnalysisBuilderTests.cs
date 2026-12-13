using ErpSerramenti.Application.Sales;
using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Domain.Catalog;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public class CostAnalysisBuilderTests
{
    [Fact]
    public void Build_GroupsInCorrectOrder_WithCorrectTotals()
    {
        var lines = new List<CostLine>
        {
            new("Profilo", 1, "Profilo A", 5.0m, CostUnit.PerMeter, 10.00m, 50.00m),
            new("Profilo", 2, "Profilo B", 3.0m, CostUnit.PerMeter, 12.00m, 36.00m),
            new("Vetro", 3, "Vetro triplo", 2.0m, CostUnit.PerSquareMeter, 80.00m, 160.00m),
            new("Finitura", 4, "Maniglia", 1.0m, CostUnit.PerPiece, 25.00m, 25.00m),
            new("Altro", 5, "Extra", 1.0m, CostUnit.PerPiece, 10.00m, 10.00m),
        };

        var result = CostAnalysisBuilder.Build(lines, [], null);

        Assert.Equal(4, result.Groups.Count);
        Assert.Equal("Profili", result.Groups[0].Name);
        Assert.Equal("Vetri", result.Groups[1].Name);
        Assert.Equal("Finiture", result.Groups[2].Name);
        Assert.Equal("Altro", result.Groups[3].Name);

        Assert.Equal(86.00m, result.Groups[0].Total);
        Assert.Equal(160.00m, result.Groups[1].Total);
        Assert.Equal(25.00m, result.Groups[2].Total);
        Assert.Equal(10.00m, result.Groups[3].Total);

        Assert.Equal(281.00m, result.TotalCost);
    }

    [Fact]
    public void Build_MapsUnitsCorrectly()
    {
        var lines = new List<CostLine>
        {
            new("Profilo", 1, "P", 1.0m, CostUnit.PerPiece, 1.00m, 1.00m),
            new("Vetro", 2, "V", 1.0m, CostUnit.PerMeter, 1.00m, 1.00m),
            new("Ferramenta", 3, "F", 1.0m, CostUnit.PerKilogram, 1.00m, 1.00m),
            new("Accessorio", 4, "A", 1.0m, CostUnit.PerSquareMeter, 1.00m, 1.00m),
        };

        var result = CostAnalysisBuilder.Build(lines, [], null);

        Assert.Equal("pz", result.Groups[0].Items[0].Unit);
        Assert.Equal("m", result.Groups[1].Items[0].Unit);
        Assert.Equal("kg", result.Groups[2].Items[0].Unit);
        Assert.Equal("m²", result.Groups[3].Items[0].Unit);
    }

    [Fact]
    public void Build_WithPrice_CalculatesMarginAndPercent()
    {
        var lines = new List<CostLine>
        {
            new("Profilo", 1, "P", 1.0m, CostUnit.PerPiece, 640.50m, 640.50m),
        };

        var result = CostAnalysisBuilder.Build(lines, [], 1000.00m);

        Assert.Equal(640.50m, result.TotalCost);
        Assert.Equal(1000.00m, result.NetUnitPrice);
        Assert.Equal(359.50m, result.Margin);
        Assert.Equal(36.0m, result.MarginPercent);
    }

    [Fact]
    public void Build_WithNullPrice_MarginIsNull()
    {
        var lines = new List<CostLine>
        {
            new("Profilo", 1, "P", 1.0m, CostUnit.PerPiece, 100.00m, 100.00m),
        };

        var result = CostAnalysisBuilder.Build(lines, [], null);

        Assert.Null(result.Margin);
        Assert.Null(result.MarginPercent);
    }

    [Fact]
    public void Build_WithZeroPrice_MarginPercentIsNull()
    {
        var lines = new List<CostLine>
        {
            new("Profilo", 1, "P", 1.0m, CostUnit.PerPiece, 100.00m, 100.00m),
        };

        var result = CostAnalysisBuilder.Build(lines, [], 0m);

        Assert.NotNull(result.Margin);
        Assert.Null(result.MarginPercent);
    }

    [Fact]
    public void Build_ExtractsOnlyMissingCostWarnings_WithoutDuplicates()
    {
        var warnings = new List<string>
        {
            "Costo mancante per il profilo X",
            "Attenzione generica",
            "Costo mancante per il vetro Y",
            "Costo mancante per il profilo X",
        };

        var lines = new List<CostLine>
        {
            new("Profilo", 1, "P", 1.0m, CostUnit.PerPiece, 10.00m, 10.00m),
        };

        var result = CostAnalysisBuilder.Build(lines, warnings, null);

        Assert.Equal(2, result.MissingCosts.Count);
        Assert.Equal("Costo mancante per il profilo X", result.MissingCosts[0]);
        Assert.Equal("Costo mancante per il vetro Y", result.MissingCosts[1]);
    }
}
