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
