using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Infrastructure.Sales;
using ErpSerramenti.Infrastructure.Technical;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public sealed class PriceListTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly CancellationToken ct = CancellationToken.None;

    public void Dispose() => _db.Dispose();

    // ── Domain tests (no database) ──────────────────────────────────────

    [Fact]
    public void Grid_RoundsUpToNextStep()
    {
        var list = new PriceList("L1", "Listino", new DateOnly(2026, 1, 1));
        var t = list.AddTable(1, null, PriceTableMode.Grid);
        t.SetCell(1000, 1200, 300m);
        t.SetCell(1000, 1400, 330m);
        t.SetCell(1200, 1200, 340m);
        t.SetCell(1200, 1400, 370m);

        Assert.Equal(300m, t.BasePriceFor(1000, 1200));
        Assert.Equal(340m, t.BasePriceFor(1001, 1150));
        Assert.Equal(330m, t.BasePriceFor(900, 1300));
        Assert.Null(t.BasePriceFor(1300, 1200));
        Assert.Null(t.BasePriceFor(1100, 1500));
    }

    [Fact]
    public void PerSquareMeter_UsesMinimum()
    {
        var list = new PriceList("L1", "Listino", new DateOnly(2026, 1, 1));
        var t = list.AddTable(1, null, PriceTableMode.PerSquareMeter);
        t.SetSquareMeterPrice(250m, 1.5m);

        Assert.Equal(375.00m, t.BasePriceFor(1000, 1000));
        Assert.Equal(450.00m, t.BasePriceFor(1200, 1500));
    }

    [Fact]
    public void Surcharge_Modes()
    {
        var list = new PriceList("L1", "Listino", new DateOnly(2026, 1, 1));

        list.SetSurcharge(SurchargeKind.Finish, 5, SurchargeMode.PercentOfBase, 10m);
        list.SetSurcharge(SurchargeKind.Accessory, 7, SurchargeMode.FixedPerPiece, 25m);
        list.SetSurcharge(SurchargeKind.OptionValue, 9, SurchargeMode.PerSquareMeter, 12m);

        var finish = list.FindSurcharge(SurchargeKind.Finish, 5)!;
        Assert.Equal(40m, finish.AmountFor(400m, 1000, 1000));

        var accessory = list.FindSurcharge(SurchargeKind.Accessory, 7)!;
        Assert.Equal(25m, accessory.AmountFor(400m, 1000, 1000));

        var option = list.FindSurcharge(SurchargeKind.OptionValue, 9)!;
        Assert.Equal(21.60m, option.AmountFor(400m, 1200, 1500));

        // Update existing surcharge without duplicating
        list.SetSurcharge(SurchargeKind.Finish, 5, SurchargeMode.PercentOfBase, 20m);
        Assert.Equal(3, list.Surcharges.Count);
    }

    [Fact]
    public void AddTable_Duplicate_Throws()
    {
        var list = new PriceList("L1", "Listino", new DateOnly(2026, 1, 1));
        list.AddTable(1, null, PriceTableMode.Grid);

        Assert.Throws<DomainException>(() =>
            list.AddTable(1, null, PriceTableMode.Grid));
    }

    [Fact]
    public void FindTable_PrefersSystem()
    {
        var list = new PriceList("L1", "Listino", new DateOnly(2026, 1, 1));
        list.AddTable(1, null, PriceTableMode.Grid);
        list.AddTable(1, 7, PriceTableMode.Grid);

        Assert.Equal(7, list.FindTable(1, 7)!.SystemId);
        Assert.Null(list.FindTable(1, 8)!.SystemId);
    }

    // ── Integration tests (SQLite) ──────────────────────────────────────

    [Fact]
    public async Task PricingService_BasePlusSurcharges()
    {
        // Arrange – opening type
        var otSvc = TestOpenings.Service(_db.CreateContext());
        var ot = await otSvc.CreateWithSashesAsync("F1", "Finestra 1 anta", 1, 400, 2000, 400, 2400, ct);

        // Arrange – price list with grid table and surcharge
        var plSvc = new PriceListService(new PriceListRepository(_db.CreateContext()));
        var pl = await plSvc.CreateAsync("L1", "Listino 2026",
            new DateOnly(2026, 1, 1), null, ct);

        await plSvc.EditAsync(pl.Id, p =>
        {
            var t = p.AddTable(ot.Id, null, PriceTableMode.Grid);
            t.SetCell(1000, 1200, 300m);
            t.SetCell(1200, 1400, 370m);
            p.SetSurcharge(SurchargeKind.OptionValue, 9,
                SurchargeMode.PercentOfBase, 10m);
        }, ct);

        // Act – fresh context
        var ctx = _db.CreateContext();
        var pricing = new PositionPricingService(
            new PriceListRepository(ctx),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ErpSerramenti.Infrastructure.Catalog.GlassRepository(ctx));

        var result = await pricing.PriceAsync(
            pl.Id, ot.Id, 99, 1100, 1300, null, [], [9], ErpSerramenti.Domain.Technical.WindowShape.Rectangle, ct);

        // Assert
        Assert.Equal(370m, result.BasePrice);
        Assert.Single(result.Surcharges);
        Assert.Equal(37m, result.Surcharges[0].Amount);
        Assert.Equal(407m, result.Total);
    }

    [Fact]
    public async Task PricingService_OutOfTable_Throws()
    {
        // Arrange
        var otSvc = TestOpenings.Service(_db.CreateContext());
        var ot = await otSvc.CreateWithSashesAsync("F1", "Finestra 1 anta", 1, 400, 2000, 400, 2400, ct);

        var plSvc = new PriceListService(new PriceListRepository(_db.CreateContext()));
        var pl = await plSvc.CreateAsync("L1", "Listino 2026",
            new DateOnly(2026, 1, 1), null, ct);

        await plSvc.EditAsync(pl.Id, p =>
        {
            var t = p.AddTable(ot.Id, null, PriceTableMode.Grid);
            t.SetCell(1000, 1200, 300m);
            t.SetCell(1200, 1400, 370m);
        }, ct);

        // Act & Assert
        var ctx = _db.CreateContext();
        var pricing = new PositionPricingService(
            new PriceListRepository(ctx),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ErpSerramenti.Infrastructure.Catalog.GlassRepository(ctx));

        await Assert.ThrowsAsync<DomainException>(() =>
            pricing.PriceAsync(pl.Id, ot.Id, 99, 1500, 1300, null, [], [], ErpSerramenti.Domain.Technical.WindowShape.Rectangle, ct));
    }

    [Fact]
    public async Task Price_SlantedShape_AddsShapeSurcharge()
    {
        // Arrange – opening type
        var otSvc = TestOpenings.Service(_db.CreateContext());
        var ot = await otSvc.CreateWithSashesAsync("F1", "Finestra 1 anta", 1, 400, 2000, 400, 2400, ct);

        // Arrange – price list with grid table and shape surcharge
        var plSvc = new PriceListService(new PriceListRepository(_db.CreateContext()));
        var pl = await plSvc.CreateAsync("L1", "Listino 2026",
            new DateOnly(2026, 1, 1), null, ct);

        await plSvc.EditAsync(pl.Id, p =>
        {
            var t = p.AddTable(ot.Id, null, PriceTableMode.Grid);
            t.SetCell(1000, 1200, 300m);
            t.SetCell(1200, 1400, 370m);
            p.SetSurcharge(SurchargeKind.Shape, (int)ErpSerramenti.Domain.Technical.WindowShape.Slanted,
                SurchargeMode.PercentOfBase, 10m);
        }, ct);

        // Act – fresh context
        var ctx = _db.CreateContext();
        var pricing = new PositionPricingService(
            new PriceListRepository(ctx),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ErpSerramenti.Infrastructure.Catalog.GlassRepository(ctx));

        // Act – Slanted shape triggers the surcharge
        var result = await pricing.PriceAsync(
            pl.Id, ot.Id, 99, 1100, 1300, null, [], [],
            ErpSerramenti.Domain.Technical.WindowShape.Slanted, ct);

        // Assert – surcharge applied
        Assert.Equal(370m, result.BasePrice);
        Assert.Single(result.Surcharges);
        Assert.Equal(37m, result.Surcharges[0].Amount);
        Assert.Equal("Forma inclinata", result.Surcharges[0].Description);
        Assert.Equal(407m, result.Total);

        // Act – Rectangle shape does NOT trigger the surcharge
        var ctx2 = _db.CreateContext();
        var pricing2 = new PositionPricingService(
            new PriceListRepository(ctx2),
            new FinishRepository(ctx2),
            new AccessoryRepository(ctx2),
            new ErpSerramenti.Infrastructure.Catalog.GlassRepository(ctx2));

        var resultRect = await pricing2.PriceAsync(
            pl.Id, ot.Id, 99, 1100, 1300, null, [], [],
            ErpSerramenti.Domain.Technical.WindowShape.Rectangle, ct);

        // Assert – no surcharge for rectangle
        Assert.Empty(resultRect.Surcharges);
        Assert.Equal(370m, resultRect.Total);
    }

    [Fact]
    public async Task Price_GlassSurcharge_AddsSurchargeForChosenGlass()
    {
        var glassCtx = _db.CreateContext();
        var glass = new Glass("BE-44", "Vetrocamera basso emissivo", 28m);
        glassCtx.Add(glass);
        await glassCtx.SaveChangesAsync(ct);

        var otSvc = TestOpenings.Service(_db.CreateContext());
        var ot = await otSvc.CreateWithSashesAsync("F1", "Finestra 1 anta", 1, 400, 2000, 400, 2400, ct);

        var plSvc = new PriceListService(new PriceListRepository(_db.CreateContext()));
        var pl = await plSvc.CreateAsync("L1", "Listino 2026", new DateOnly(2026, 1, 1), null, ct);
        await plSvc.EditAsync(pl.Id, p =>
        {
            var t = p.AddTable(ot.Id, null, PriceTableMode.Grid);
            t.SetCell(1000, 1200, 300m);
            t.SetCell(1200, 1400, 370m);
            p.SetSurcharge(SurchargeKind.Glass, glass.Id, SurchargeMode.PerSquareMeter, 20m);
        }, ct);

        var ctx = _db.CreateContext();
        var pricing = new PositionPricingService(
            new PriceListRepository(ctx),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ErpSerramenti.Infrastructure.Catalog.GlassRepository(ctx));

        var result = await pricing.PriceAsync(pl.Id, ot.Id, 99, 1100, 1300, null, [], [], ErpSerramenti.Domain.Technical.WindowShape.Rectangle, ct, glassId: glass.Id);
        Assert.Equal(398.60m, result.Total);
        Assert.Contains(result.Surcharges, l => l.Description == "Vetro BE-44" && l.Amount == 28.60m);

        var result2 = await pricing.PriceAsync(pl.Id, ot.Id, 99, 1100, 1300, null, [], [], ErpSerramenti.Domain.Technical.WindowShape.Rectangle, ct, glassId: glass.Id + 1);
        Assert.Equal(370m, result2.Total);
    }
}
