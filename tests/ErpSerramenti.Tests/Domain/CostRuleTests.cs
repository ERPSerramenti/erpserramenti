using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using Xunit;

namespace ErpSerramenti.Tests.Domain;

public class CostRuleTests
{
    [Fact]
    public void ForGlass_CostFor_BelowMinimum_UsesMinimum()
    {
        var rule = CostRule.ForGlass(1, 45m, 0.5m, new DateOnly(2026, 1, 1));

        var result = rule.CostFor(0.3m);

        Assert.Equal(22.5000m, result);
    }

    [Fact]
    public void ForGlass_CostFor_AboveMinimum_UsesQuantity()
    {
        var rule = CostRule.ForGlass(1, 45m, 0.5m, new DateOnly(2026, 1, 1));

        var result = rule.CostFor(2m);

        Assert.Equal(90.0000m, result);
    }

    [Fact]
    public void ForProfile_WithPerSquareMeter_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            CostRule.ForProfile(1, CostUnit.PerSquareMeter, 10m, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void SetValidity_ValidToBeforeValidFrom_ThrowsDomainException()
    {
        var rule = CostRule.ForProfile(1, CostUnit.PerMeter, 10m, new DateOnly(2026, 6, 1));

        Assert.Throws<DomainException>(() =>
            rule.SetValidity(new DateOnly(2026, 6, 1), new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void IsValidOn_WithinRange_ReturnsTrue()
    {
        var rule = CostRule.ForProfile(1, CostUnit.PerMeter, 10m, new DateOnly(2026, 1, 1));
        rule.SetValidity(new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30));

        Assert.True(rule.IsValidOn(new DateOnly(2026, 3, 1)));
    }

    [Fact]
    public void IsValidOn_AfterValidTo_ReturnsFalse()
    {
        var rule = CostRule.ForProfile(1, CostUnit.PerMeter, 10m, new DateOnly(2026, 1, 1));
        rule.SetValidity(new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30));

        Assert.False(rule.IsValidOn(new DateOnly(2026, 7, 1)));
    }

    [Fact]
    public void IsValidOn_BeforeValidFrom_ReturnsFalse()
    {
        var rule = CostRule.ForProfile(1, CostUnit.PerMeter, 10m, new DateOnly(2026, 1, 1));
        rule.SetValidity(new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30));

        Assert.False(rule.IsValidOn(new DateOnly(2025, 12, 31)));
    }

    [Fact]
    public void CostFor_NegativeQuantity_ThrowsArgumentOutOfRange()
    {
        var rule = CostRule.ForGlass(1, 45m, 0.5m, new DateOnly(2026, 1, 1));

        Assert.Throws<ArgumentOutOfRangeException>(() => rule.CostFor(-1m));
    }
}
