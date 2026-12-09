using System.Globalization;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public class PriceGridTextTests
{
    private static readonly CultureInfo it = CultureInfo.GetCultureInfo("it-IT");

    [Fact]
    public void FormatThenParseFullTable_RoundTrips()
    {
        var data = new PriceGridData(
            new[] { 1000, 1200 },
            new[] { 1200, 1400 },
            new decimal?[,] { { 300m, null }, { 350.50m, 370m } });

        var text = PriceGridText.Format(data, it);
        var parsed = PriceGridText.ParseFullTable(text, it);

        Assert.Equal(data.Widths, parsed.Widths);
        Assert.Equal(data.Heights, parsed.Heights);
        Assert.Equal(data.Prices[0, 0], parsed.Prices[0, 0]);
        Assert.Equal(data.Prices[0, 1], parsed.Prices[0, 1]);
        Assert.Equal(data.Prices[1, 0], parsed.Prices[1, 0]);
        Assert.Equal(data.Prices[1, 1], parsed.Prices[1, 1]);
    }

    [Fact]
    public void Format_ProducesExpectedString()
    {
        var data = new PriceGridData(
            new[] { 1000, 1200 },
            new[] { 1200, 1400 },
            new decimal?[,] { { 300m, null }, { 350.50m, 370m } });

        var result = PriceGridText.Format(data, it);

        Assert.Equal("H \\ L\t1000\t1200\r\n1200\t300,00\t\r\n1400\t350,50\t370,00", result);
    }

    [Fact]
    public void ParseFullTable_AcceptsItalianExcelPaste()
    {
        var text = "\t1000\t1200\r\n1200\t300\t330,5\r\n1400\t€ 1.350,00\t370\r\n";

        var result = PriceGridText.ParseFullTable(text, it);

        Assert.Equal(1350m, result.Prices[1, 0]);
        Assert.Equal(330.5m, result.Prices[0, 1]);
    }

    [Fact]
    public void TryParsePrice_VariousInputs()
    {
        Assert.True(PriceGridText.TryParsePrice("1234.50", it, out var v1));
        Assert.Equal(1234.50m, v1);

        Assert.True(PriceGridText.TryParsePrice("1.234", it, out var v2));
        Assert.Equal(1234m, v2);

        Assert.False(PriceGridText.TryParsePrice("abc", it, out _));
        Assert.False(PriceGridText.TryParsePrice("-5", it, out _));

        Assert.True(PriceGridText.TryParsePrice("", it, out var v3));
        Assert.Null(v3);
    }

    [Fact]
    public void TryParseMillimeters_VariousInputs()
    {
        Assert.True(PriceGridText.TryParseMillimeters("1200 mm", out var v1));
        Assert.Equal(1200, v1);

        Assert.False(PriceGridText.TryParseMillimeters("0", out _));
        Assert.False(PriceGridText.TryParseMillimeters("12,5", out _));
    }

    [Fact]
    public void LooksLikeFullTable_DetectsHeader()
    {
        Assert.True(PriceGridText.LooksLikeFullTable("H \\ L\t1000\r\n1200\t300"));
        Assert.False(PriceGridText.LooksLikeFullTable("300\t310\r\n320\t330"));
    }

    [Fact]
    public void ParseFullTable_DuplicateWidth_Throws()
    {
        var ex = Assert.Throws<FormatException>(
            () => PriceGridText.ParseFullTable("\t1000\t1000\r\n1200\t1\t2", it));

        Assert.Contains("1000", ex.Message);
    }

    [Fact]
    public void ParseFullTable_InvalidPrice_Throws()
    {
        var ex = Assert.Throws<FormatException>(
            () => PriceGridText.ParseFullTable("\t1000\t1200\r\n1200\t1\txx", it));

        Assert.Contains("riga 2, colonna 3", ex.Message);
    }

    [Fact]
    public void ReplaceCells_ReplacesExistingCells()
    {
        var list = new PriceList("L1", "Listino", new DateOnly(2026, 1, 1));
        var table = list.AddTable(1, null, PriceTableMode.Grid);
        table.SetCell(1000, 1200, 300m);
        table.SetCell(2000, 2000, 999m);

        table.ReplaceCells(new List<(int, int, decimal)>
        {
            (1000, 1200, 320m),
            (1200, 1400, 400m),
        });

        Assert.Equal(2, table.Cells.Count);
        Assert.Contains(table.Cells, c => c.WidthMm == 1000 && c.HeightMm == 1200 && c.Price == 320m);
        Assert.DoesNotContain(table.Cells, c => c.WidthMm == 2000 && c.HeightMm == 2000);
    }

    [Fact]
    public void ReplaceCells_DuplicateCell_ThrowsAndKeepsOriginal()
    {
        var list = new PriceList("L1", "Listino", new DateOnly(2026, 1, 1));
        var table = list.AddTable(1, null, PriceTableMode.Grid);
        table.SetCell(1000, 1200, 300m);

        Assert.Throws<DomainException>(() =>
            table.ReplaceCells(new List<(int, int, decimal)>
            {
                (1000, 1200, 400m),
                (1000, 1200, 500m),
            }));

        Assert.Single(table.Cells);
        Assert.Equal(300m, table.Cells[0].Price);
    }
}
