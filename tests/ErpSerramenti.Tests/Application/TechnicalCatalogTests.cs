using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Hardware;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Infrastructure.Technical;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public sealed class TechnicalCatalogTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly CancellationToken ct = CancellationToken.None;

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task OpeningType_CreateAndEdit_ThenReload()
    {
        // Arrange
        var svc = new OpeningTypeService(new OpeningTypeRepository(_db.CreateContext()));
        var created = await svc.CreateAsync("AR2", "Anta ribalta 2 ante",
            OpeningKind.TiltTurn, 2, 400, 2000, 400, 2400, ct);

        // Act
        await svc.EditAsync(created.Id, t => t.AddLayout("DX", "Principale destra",
            HandSide.Right, true), ct);

        // Assert – reload with a fresh context
        var svc2 = new OpeningTypeService(new OpeningTypeRepository(_db.CreateContext()));
        var reloaded = await svc2.GetAsync(created.Id, ct);
        Assert.NotNull(reloaded);
        Assert.Single(reloaded!.Layouts);
        Assert.Equal(HandSide.Right, reloaded.Layouts[0].MainSashSide);

        // Duplicate code → DomainException
        await Assert.ThrowsAsync<DomainException>(() =>
            svc2.CreateAsync("AR2", "Duplicato", OpeningKind.TiltTurn,
                1, 400, 2000, 400, 2400, ct));
    }

    [Fact]
    public async Task OptionGroup_CreateAndEdit_ThenReload()
    {
        // Arrange
        var svc = new OptionGroupService(new OptionGroupRepository(_db.CreateContext()));
        var created = await svc.CreateAsync("MAN", "Maniglia", true, ct);

        // Act
        await svc.EditAsync(created.Id, g =>
        {
            g.AddValue("STD", "Standard");
            g.AddValue("SEC", "Di sicurezza");
        }, ct);

        // Assert – reload
        var svc2 = new OptionGroupService(new OptionGroupRepository(_db.CreateContext()));
        var reloaded = await svc2.GetAsync(created.Id, ct);
        Assert.NotNull(reloaded);
        Assert.Equal(2, reloaded!.Values.Count);
        Assert.Equal(0, reloaded.Values.Single(v => v.Code == "STD").SortOrder);
        Assert.Equal(1, reloaded.Values.Single(v => v.Code == "SEC").SortOrder);
    }

    [Fact]
    public async Task HardwareRuleSet_WithArticles_KitAndResolver()
    {
        // ── Articles ──────────────────────────────────────────────────
        var articleSvc = new ArticleService(new ArticleRepository(_db.CreateContext()));
        var cerniera = await articleSvc.CreateAsync(
            new ArticleInput("CER", "Cerniera", ArticleCategory.Hardware,
                CostUnit.PerPiece, null, null), ct);
        var maniglia = await articleSvc.CreateAsync(
            new ArticleInput("MAN", "Maniglia", ArticleCategory.Hardware,
                CostUnit.PerPiece, null, null), ct);

        // ── Kit ───────────────────────────────────────────────────────
        var kitSvc = new KitService(new KitRepository(_db.CreateContext()));
        var kit = await kitSvc.CreateAsync("K1", "Kit maniglia", ct);
        await kitSvc.EditAsync(kit.Id, k => k.AddItem(
            maniglia.Id, 1m, new SizeRange(600, null, null, null)), ct);

        // ── OpeningType AR1 (1 anta) ──────────────────────────────────
        var otSvc = new OpeningTypeService(new OpeningTypeRepository(_db.CreateContext()));
        var ar1 = await otSvc.CreateAsync("AR1", "Anta ribalta 1 anta",
            OpeningKind.TiltTurn, 1, 400, 2000, 400, 2400, ct);

        // ── HardwareRuleSet ───────────────────────────────────────────
        var hrSvc = new HardwareRuleSetService(
            new HardwareRuleSetRepository(_db.CreateContext()));
        var scheda = await hrSvc.CreateAsync("S1", "Scheda AR1", ar1.Id, null, ct);
        await hrSvc.EditAsync(scheda.Id, s =>
        {
            s.AddRule(cerniera.Id, null, 2m, null, HandSide.None,
                new SizeRange(null, null, 1000, null), null);
            s.AddRule(null, kit.Id, 1m, 1, HandSide.None,
                SizeRange.Any, null);
        }, ct);

        // ── Reload & verify FindForAsync (fallback senza sistema) ─────
        var hrSvc2 = new HardwareRuleSetService(
            new HardwareRuleSetRepository(_db.CreateContext()));
        var found = await hrSvc2.FindForAsync(ar1.Id, 999, ct);
        Assert.NotNull(found);
        Assert.Equal(2, found!.Rules.Count);
        Assert.Equal(1000, found.Rules.OrderBy(r => r.Sequence).First().Range.MinHeightMm);

        // ── Resolver: SashSize(1, 700, 1200) → cerniera 2, maniglia 1 ─
        var kitSvc2 = new KitService(new KitRepository(_db.CreateContext()));
        var kits = await kitSvc2.GetByIdsAsync(new[] { kit.Id }, ct);
        var resolver = new HardwareResolver();

        var lines1 = resolver.Resolve(found,
            [new SashSize(1, 700, 1200)], HandSide.Right,
            Array.Empty<int>(), kits);

        var cernieraLine = lines1.First(l => l.ArticleId == cerniera.Id);
        Assert.Equal(2m, cernieraLine.Quantity);
        var manigliaLine = lines1.First(l => l.ArticleId == maniglia.Id);
        Assert.Equal(1m, manigliaLine.Quantity);

        // ── Resolver: SashSize(1, 500, 900) → nessuna riga ────────────
        var lines2 = resolver.Resolve(found,
            [new SashSize(1, 500, 900)], HandSide.Right,
            Array.Empty<int>(), kits);

        Assert.DoesNotContain(lines2, l => l.ArticleId == cerniera.Id);
        Assert.DoesNotContain(lines2, l => l.ArticleId == maniglia.Id);
    }

    [Fact]
    public async Task Accessory_Create_ThenReload_QuantityForArea()
    {
        // Arrange
        var svc = new AccessoryService(new AccessoryRepository(_db.CreateContext()));
        var created = await svc.CreateAsync("ZAN", "Zanzariera",
            AccessoryCategory.InsectScreen, QuantityMode.AreaSquareMeters,
            1m, null, ct);

        // Assert – reload
        var svc2 = new AccessoryService(new AccessoryRepository(_db.CreateContext()));
        var reloaded = await svc2.GetAsync(created.Id, ct);
        Assert.NotNull(reloaded);
        Assert.Equal(1.5m, reloaded!.QuantityFor(1000, 1500));
    }
}
