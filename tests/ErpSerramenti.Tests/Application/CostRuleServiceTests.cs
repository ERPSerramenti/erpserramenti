using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public class CostRuleServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db;

    public CostRuleServiceTests()
    {
        _db = new SqliteTestDatabase();
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task AddGlassCost_SecondRule_ClosesFirstAndReturnsCorrectCurrent()
    {
        var glassId = 0;

        using (var ctx1 = _db.CreateContext())
        {
            var glassService = new GlassService(new GlassRepository(ctx1));
            var glass = await glassService.CreateAsync(
                new GlassInput("VC24", "Vetrocamera 4-16-4", 24m, "4-16-4 BE argon", true, 1.1m, 0.6m, 32, null),
                CancellationToken.None);
            glassId = glass.Id;

            var costService = new CostRuleService(new CostRuleRepository(ctx1));
            await costService.AddGlassCostAsync(glassId, 40m, 0.5m, new DateOnly(2026, 1, 1), null, CancellationToken.None);
            await costService.AddGlassCostAsync(glassId, 45m, 0.5m, new DateOnly(2026, 7, 1), null, CancellationToken.None);
        }

        using var ctx2 = _db.CreateContext();
        var service = new CostRuleService(new CostRuleRepository(ctx2));
        var rules = await service.ListForAsync(CostItemKind.Glass, glassId, CancellationToken.None);

        var first = rules.First(r => r.ValidFrom == new DateOnly(2026, 1, 1));
        Assert.Equal(new DateOnly(2026, 6, 30), first.ValidTo);

        var currentMarch = await service.GetCurrentAsync(CostItemKind.Glass, glassId, new DateOnly(2026, 3, 1), CancellationToken.None);
        Assert.NotNull(currentMarch);
        Assert.Equal(40m, currentMarch!.Amount);

        var currentAugust = await service.GetCurrentAsync(CostItemKind.Glass, glassId, new DateOnly(2026, 8, 1), CancellationToken.None);
        Assert.NotNull(currentAugust);
        Assert.Equal(45m, currentAugust!.Amount);
    }

    [Fact]
    public async Task AddGlassCost_SameValidFrom_ThrowsDomainException()
    {
        using var ctx = _db.CreateContext();
        var glassService = new GlassService(new GlassRepository(ctx));
        var glass = await glassService.CreateAsync(
            new GlassInput("VC24", "Vetrocamera 4-16-4", 24m, "4-16-4 BE argon", true, 1.1m, 0.6m, 32, null),
            CancellationToken.None);

        var costService = new CostRuleService(new CostRuleRepository(ctx));
        await costService.AddGlassCostAsync(glass.Id, 40m, 0.5m, new DateOnly(2026, 1, 1), null, CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(() =>
            costService.AddGlassCostAsync(glass.Id, 45m, 0.5m, new DateOnly(2026, 1, 1), null, CancellationToken.None));
    }
}
