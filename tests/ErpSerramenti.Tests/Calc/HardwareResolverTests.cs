using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Hardware;
using ErpSerramenti.Domain.Technical;
using Xunit;

namespace ErpSerramenti.Tests.Calc;

public class HardwareResolverTests
{
    private static HardwareRuleSet BuildRuleSet()
    {
        var set = new HardwareRuleSet("AR2", "Anta ribalta 2 ante", openingTypeId: 1, systemId: null);
        set.AddRule(articleId: 100, kitId: null, quantity: 1m, sashIndex: null, side: HandSide.None, range: SizeRange.Any, optionValueId: null);
        set.AddRule(articleId: 101, kitId: null, quantity: 1m, sashIndex: 1, side: HandSide.Left, range: SizeRange.Any, optionValueId: null);
        set.AddRule(articleId: 102, kitId: null, quantity: 2m, sashIndex: null, side: HandSide.None, range: new SizeRange(null, null, 1200, null), optionValueId: null);
        set.AddRule(articleId: null, kitId: 7, quantity: 1m, sashIndex: 1, side: HandSide.None, range: SizeRange.Any, optionValueId: 55);
        return set;
    }

    private static Kit BuildKit()
    {
        var kit = new Kit("K1", "Kit maniglia");
        kit.AddItem(200, 1m, SizeRange.Any);
        kit.AddItem(201, 2m, new SizeRange(600, null, null, null));
        return kit;
    }

    private static readonly IReadOnlyList<SashSize> DefaultSashes =
        new List<SashSize> { new(1, 553, 1296), new(2, 553, 1296) };

    [Fact]
    public void Resolve_NoOption_ReturnsExpectedArticles()
    {
        var resolver = new HardwareResolver();
        var ruleSet = BuildRuleSet();
        var kits = new Dictionary<int, Kit> { [7] = BuildKit() };

        var result = resolver.Resolve(ruleSet, DefaultSashes, HandSide.Left, Array.Empty<int>(), kits);

        Assert.Contains(result, l => l.ArticleId == 100 && l.Quantity == 2m);
        Assert.Contains(result, l => l.ArticleId == 101 && l.Quantity == 1m);
        Assert.Contains(result, l => l.ArticleId == 102 && l.Quantity == 4m);
        Assert.DoesNotContain(result, l => l.ArticleId == 200);
        Assert.DoesNotContain(result, l => l.ArticleId == 201);
    }

    [Fact]
    public void Resolve_WithOption55_AddsKitItems()
    {
        var resolver = new HardwareResolver();
        var ruleSet = BuildRuleSet();
        var kits = new Dictionary<int, Kit> { [7] = BuildKit() };

        var result = resolver.Resolve(ruleSet, DefaultSashes, HandSide.Left, new[] { 55 }, kits);

        Assert.Contains(result, l => l.ArticleId == 200 && l.Quantity == 1m);
        Assert.DoesNotContain(result, l => l.ArticleId == 201);
    }

    [Fact]
    public void Resolve_MainSashRight_OmitsLeftOnlyRule()
    {
        var resolver = new HardwareResolver();
        var ruleSet = BuildRuleSet();
        var kits = new Dictionary<int, Kit> { [7] = BuildKit() };

        var result = resolver.Resolve(ruleSet, DefaultSashes, HandSide.Right, Array.Empty<int>(), kits);

        Assert.DoesNotContain(result, l => l.ArticleId == 101);
    }

    [Fact]
    public void Resolve_EmptySashes_ReturnsEmptyList()
    {
        var resolver = new HardwareResolver();
        var ruleSet = BuildRuleSet();
        var kits = new Dictionary<int, Kit> { [7] = BuildKit() };

        var result = resolver.Resolve(ruleSet, Array.Empty<SashSize>(), HandSide.Left, Array.Empty<int>(), kits);

        Assert.Empty(result);
    }

    [Fact]
    public void Resolve_MissingKit_ThrowsInvalidOperationException()
    {
        var resolver = new HardwareResolver();
        var ruleSet = BuildRuleSet();
        var emptyKits = new Dictionary<int, Kit>();

        Assert.Throws<InvalidOperationException>(
            () => resolver.Resolve(ruleSet, DefaultSashes, HandSide.Left, new[] { 55 }, emptyKits));
    }
}
