using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using Xunit;

namespace ErpSerramenti.Tests.Domain;

public class GlassTests
{
    [Fact]
    public void Constructor_ZeroThickness_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Glass("V1", "Vetro", 0m));
    }

    [Fact]
    public void SetPerformance_GGreaterThanOne_ThrowsDomainException()
    {
        var glass = new Glass("V1", "Vetro", 24m);

        Assert.Throws<DomainException>(() =>
            glass.SetPerformance(1.1m, 1.5m, 30));
    }

    [Fact]
    public void Constructor_CodeIsNormalized()
    {
        var glass = new Glass("  vc-24  ", "Vetrocamera", 24m);

        Assert.Equal("VC-24", glass.Code);
    }
}
