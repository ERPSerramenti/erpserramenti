using System.Globalization;
using ErpSerramenti.Application.Sales;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test per la classe statica <see cref="PriceGridText"/>: parsing di millimetri e tabelle Excel.
/// </summary>
public class PriceGridTextExcelFormatsTests
{
    [Theory]
    [InlineData("1.000", 1000)]
    [InlineData("1 000", 1000)]
    [InlineData("1000,00", 1000)]
    [InlineData("1.000,00", 1000)]
    [InlineData("1000.00", 1000)]
    [InlineData("1200 mm", 1200)]
    [InlineData("800", 800)]
    public void TryParseMillimeters_ValidFormats_ReturnsExpectedValue(string text, int expectedMm)
    {
        var result = PriceGridText.TryParseMillimeters(text, out int mm);

        Assert.True(result);
        Assert.Equal(expectedMm, mm);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("12,5")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("-100")]
    public void TryParseMillimeters_InvalidFormats_ReturnsFalse(string text)
    {
        var result = PriceGridText.TryParseMillimeters(text, out _);

        Assert.False(result);
    }

    [Fact]
    public void ParseFullTable_ItalianCulture_ParsesWidthsHeightsAndPrices()
    {
        var text = "\t1.000\t1.200\t1.400\r\n1.000\t300,00\t330,00\t360,00\r\n1.200\t320,00\t350,00\t380,00\r\n";
        var culture = CultureInfo.GetCultureInfo("it-IT");

        var data = PriceGridText.ParseFullTable(text, culture);

        Assert.Equal(new[] { 1000, 1200, 1400 }, data.Widths);
        Assert.Equal(new[] { 1000, 1200 }, data.Heights);
        Assert.Equal(380m, data.Prices[1, 2]);
    }
}
