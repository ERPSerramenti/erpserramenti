using ErpSerramenti.Application.Sales;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Sales;
using ErpSerramenti.Infrastructure.Technical;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Verifica che ReplaceCells persista correttamente le celle sul database.
/// </summary>
public sealed class PriceTableReplaceCellsPersistenceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    /// <inheritdoc/>
    public void Dispose() => _db.Dispose();

    /// <summary>
    /// ReplaceCells sostituisce le celle esistenti e le nuove vengono salvate.
    /// </summary>
    [Fact]
    public async Task ReplaceCells_Persists_Replacement_Cells()
    {
        var ct = CancellationToken.None;

        // --- Setup: crea OpeningType e PriceList con celle iniziali ---
        var otSvc = new OpeningTypeService(new OpeningTypeRepository(_db.CreateContext()));
        var ot = await otSvc.CreateAsync("F1", "Finestra 1 anta", OpeningKind.TiltTurn, 1, 400, 2000, 400, 2400, ct);

        var plSvc = new PriceListService(new PriceListRepository(_db.CreateContext()));
        var pl = await plSvc.CreateAsync("L1", "Listino 2026", new DateOnly(2026, 1, 1), null, ct);

        await plSvc.EditAsync(pl.Id, p =>
        {
            var t = p.AddTable(ot.Id, null, PriceTableMode.Grid);
            t.SetCell(1000, 1200, 300m);
            t.SetCell(2000, 2000, 999m);
        }, ct);

        // --- ReplaceCells su un secondo contesto ---
        var plSvc2 = new PriceListService(new PriceListRepository(_db.CreateContext()));
        var pl2 = (await plSvc2.GetAsync(pl.Id, ct))!;
        var tableId = pl2.Tables[0].Id;

        await plSvc2.EditAsync(pl.Id, p =>
        {
            p.Tables.First(x => x.Id == tableId).ReplaceCells(
                new List<(int, int, decimal)>
                {
                    (1000, 1200, 320m),
                    (1200, 1400, 400m)
                });
        }, ct);

        // --- Verifica finale su un terzo contesto ---
        var plSvc3 = new PriceListService(new PriceListRepository(_db.CreateContext()));
        var pl3 = (await plSvc3.GetAsync(pl.Id, ct))!;
        var table = pl3.Tables.First(x => x.Id == tableId);

        Assert.Equal(2, table.Cells.Count);

        var cell1 = table.Cells.Single(c => c.WidthMm == 1000 && c.HeightMm == 1200);
        Assert.Equal(320m, cell1.Price);

        var cell2 = table.Cells.Single(c => c.WidthMm == 1200 && c.HeightMm == 1400);
        Assert.Equal(400m, cell2.Price);

        Assert.DoesNotContain(table.Cells, c => c.WidthMm == 2000 && c.HeightMm == 2000);
    }
}
