using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using Xunit;

namespace ErpSerramenti.Tests.Domain;

public sealed class PriceListReassignTests
{
    private static void SetId(PriceTable t, int id) =>
        typeof(ErpSerramenti.Domain.Common.Entity).GetProperty("Id")!.SetValue(t, id);

    [Fact]
    public void Reassign_KeepsCells()
    {
        var list = new PriceList("PL-001", "Listino prova", new DateOnly(2025, 1, 1));
        var table = list.AddTable(1, null, PriceTableMode.Grid);
        table.SetCell(1000, 1200, 300m);
        SetId(table, 10);

        list.ReassignTable(10, 2, 5);

        var reassigned = list.Tables.Single(t => t.Id == 10);
        Assert.Equal(2, reassigned.OpeningTypeId);
        Assert.Equal(5, reassigned.SystemId);
        Assert.Single(reassigned.Cells);
    }

    [Fact]
    public void Reassign_ToExistingCombination_Throws()
    {
        var list = new PriceList("PL-002", "Listino prova", new DateOnly(2025, 1, 1));
        var t1 = list.AddTable(1, null, PriceTableMode.Grid);
        SetId(t1, 10);
        var t2 = list.AddTable(2, null, PriceTableMode.Grid);
        SetId(t2, 11);

        Assert.Throws<DomainException>(() => list.ReassignTable(10, 2, null));
    }

    [Fact]
    public void Reassign_UnknownTable_Throws()
    {
        var list = new PriceList("PL-003", "Listino prova", new DateOnly(2025, 1, 1));

        Assert.Throws<DomainException>(() => list.ReassignTable(99, 1, null));
    }
}
