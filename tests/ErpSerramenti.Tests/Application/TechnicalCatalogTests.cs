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
        var svc = TestOpenings.Service(_db.CreateContext());
        var created = await svc.CreateWithSashesAsync("AR2", "Anta ribalta 2 ante", 2, 400, 2000, 400, 2400, ct);

        // Act: piantone con anta ribalta a sinistra e vetro fisso a destra
        await using var ctx = _db.CreateContext();
        var (main, _) = await TestOpenings.EnsureAsync(ctx, ct);
        var svcLayout = TestOpenings.Service(ctx);
        await svcLayout.SetLayoutAsync(created.Id,
            FrameZone.Split(ZoneKind.Mullions, FrameZone.Leaf(main.Id), FrameZone.Leaf()), ct);

        // Assert – reload with a fresh context
        var svc2 = TestOpenings.Service(_db.CreateContext());
        var reloaded = await svc2.GetAsync(created.Id, ct);
        Assert.NotNull(reloaded);
        Assert.Equal(ZoneKind.Mullions, reloaded!.Layout.Kind);
        Assert.Equal(1, reloaded.SashCount);
        Assert.Equal(1, reloaded.Layout.CountDividers());
        Assert.Equal(new[] { main.Id }, reloaded.Layout.AllOpeningIds());

        // Divisioni dentro l'anta: salvate e riprese
        var withGrid = reloaded.Layout.Clone();
        withGrid.Children[0].SashGrids.Add(new SashGrid { Transoms = 2, Mullions = 1 });
        await TestOpenings.Service(_db.CreateContext()).SetLayoutAsync(created.Id, withGrid, ct);
        var again = await TestOpenings.Service(_db.CreateContext()).GetAsync(created.Id, ct);
        var grid = Assert.Single(again!.Layout.Children[0].SashGrids);
        Assert.Equal(2, grid.Transoms);
        Assert.Equal(1, grid.Mullions);

        // Duplicate code → DomainException
        await Assert.ThrowsAsync<DomainException>(() =>
            svc2.CreateWithSashesAsync("AR2", "Duplicato",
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
            1m, null, AccessoryDimensionSource.WindowWidth, 0m, AccessoryDimensionSource.WindowHeight, 0m, null, ErpSerramenti.Domain.Catalog.CostUnit.PerPiece, 0m, ct);

        // Assert – reload
        var svc2 = new AccessoryService(new AccessoryRepository(_db.CreateContext()));
        var reloaded = await svc2.GetAsync(created.Id, ct);
        Assert.NotNull(reloaded);
        Assert.Equal(1.5m, reloaded!.QuantityFor(1000, 1500));
    }

    [Fact]
    public async Task Accessory_WithCorrections_SizeAndQuantityUseCorrectedSize()
    {
        // Arrange
        var svc = new AccessoryService(new AccessoryRepository(_db.CreateContext()));
        var created = await svc.CreateAsync("DAV", "Davanzale",
            AccessoryCategory.Sill, QuantityMode.WidthMeters,
            1m, null, AccessoryDimensionSource.WindowWidth, 10m, AccessoryDimensionSource.WindowHeight, 0m, 250m, ErpSerramenti.Domain.Catalog.CostUnit.PerPiece, 0m, ct);

        // Act – reload with a fresh service
        var svc2 = new AccessoryService(new AccessoryRepository(_db.CreateContext()));
        var reloaded = await svc2.GetAsync(created.Id, ct);

        // Assert
        Assert.NotNull(reloaded);
        var size = reloaded!.SizeFor(1000, 1400);
        Assert.Equal(1010, size.WidthMm);
        Assert.Equal(1400, size.HeightMm);
        Assert.Equal(250, size.DepthMm);
        Assert.Equal(1.01m, reloaded.QuantityFor(1000, 1400));
    }

    [Fact]
    public async Task Accessory_SillWidthFromWindow_FixedThickness()
    {
        // Arrange
        var svc = new AccessoryService(new AccessoryRepository(_db.CreateContext()));
        var created = await svc.CreateAsync("DAV50", "Davanzale 50",
            AccessoryCategory.Sill, QuantityMode.WidthMeters,
            1m, null, AccessoryDimensionSource.WindowWidth, 40m, AccessoryDimensionSource.Fixed, 50m, 250m, ErpSerramenti.Domain.Catalog.CostUnit.PerPiece, 0m, ct);

        // Act – reload with a fresh service
        var svc2 = new AccessoryService(new AccessoryRepository(_db.CreateContext()));
        var reloaded = await svc2.GetAsync(created.Id, ct);

        // Assert
        Assert.NotNull(reloaded);
        var size = reloaded!.SizeFor(1000, 1400);
        Assert.Equal(1040, size.WidthMm);
        Assert.Equal(50, size.HeightMm);
        Assert.Equal(250, size.DepthMm);
        Assert.Equal(1.04m, reloaded.QuantityFor(1000, 1400));
    }

    [Fact]
    public void Accessory_PerSash_MultipliesBySashCount()
    {
        // Arrange
        var a = new Accessory("MAN", "Maniglia extra", AccessoryCategory.Other);
        a.SetQuantity(QuantityMode.PerSash, 2m);

        // Act & Assert
        Assert.Equal(4m, a.QuantityFor(1200, 1500, 2));
        Assert.Equal(0m, a.QuantityFor(1200, 1500, 0));
    }

    [Fact]
    public void Accessory_NegativeSizeAfterCorrection_Throws()
    {
        // Arrange
        var a = new Accessory("X", "X", AccessoryCategory.Other);
        a.SetDimensions(AccessoryDimensionSource.WindowWidth, -500m, AccessoryDimensionSource.WindowHeight, 0m, null);

        // Act & Assert
        Assert.Throws<DomainException>(() => a.SizeFor(400, 1000));
    }

    [Fact]
    public void Accessory_InvalidDepth_Throws()
    {
        // Arrange
        var a = new Accessory("X", "X", AccessoryCategory.Other);

        // Act & Assert
        Assert.Throws<DomainException>(() => a.SetDimensions(AccessoryDimensionSource.WindowWidth, 0m, AccessoryDimensionSource.WindowHeight, 0m, 0m));
    }

    [Fact]
    public void Accessory_FixedValueOutOfRange_Throws()
    {
        // Arrange
        var a = new Accessory("X", "X", AccessoryCategory.Other);

        // Act & Assert
        Assert.Throws<DomainException>(() => a.SetDimensions(AccessoryDimensionSource.Fixed, 0m, AccessoryDimensionSource.WindowHeight, 0m, null));
    }

    [Fact]
    public void Trim_ThreeSides_QuantityAndCost()
    {
        var a = new Accessory("COPR", "Coprifilo 70", AccessoryCategory.TrimProfile);
        a.SetQuantity(QuantityMode.ThreeSidesMeters, 0m);
        a.SetDimensions(AccessoryDimensionSource.WindowWidth, 100m, AccessoryDimensionSource.WindowHeight, 50m, null);
        a.SetCost(CostUnit.PerMeter, 10m);

        Assert.Equal(4.0m, a.QuantityFor(1000, 1400));

        var (qty, total) = a.CostFor(1000, 1400, 1);
        Assert.Equal(4.0m, qty);
        Assert.Equal(40.00m, total);

        var pieces = a.TrimPieces(1000, 1400);
        Assert.Collection(pieces,
            p => { Assert.Equal(2, p.Pieces); Assert.Equal(1450m, p.LengthMm); },
            p => { Assert.Equal(1, p.Pieces); Assert.Equal(1100m, p.LengthMm); });
    }

    [Fact]
    public void Trim_FourSides_Quantity()
    {
        var a = new Accessory("COPR", "Coprifilo 70", AccessoryCategory.TrimProfile);
        a.SetQuantity(QuantityMode.FourSidesMeters, 0m);
        a.SetDimensions(AccessoryDimensionSource.WindowWidth, 100m, AccessoryDimensionSource.WindowHeight, 50m, null);
        a.SetCost(CostUnit.PerMeter, 10m);

        Assert.Equal(5.1m, a.QuantityFor(1000, 1400));

        var pieces = a.TrimPieces(1000, 1400);
        Assert.Collection(pieces,
            p => { Assert.Equal(2, p.Pieces); Assert.Equal(1450m, p.LengthMm); },
            p => { Assert.Equal(2, p.Pieces); Assert.Equal(1100m, p.LengthMm); });
    }
}
