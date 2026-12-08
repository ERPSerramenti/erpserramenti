using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public class FinishServiceTests : IDisposable
{
    private readonly SqliteTestDatabase db;
    private readonly FinishService service;

    public FinishServiceTests()
    {
        db = new SqliteTestDatabase();
        var repo = new FinishRepository(db.CreateContext());
        service = new FinishService(repo);
    }

    public void Dispose() => db.Dispose();

    private static FinishInput Input(
        string code = "RAL9010",
        string name = "Bianco")
        => new(code, name, FinishType.Painted, FinishSide.Both, "RAL 9010", CostUnit.PerMeter, 1.5m, 10m);

    [Fact]
    public async Task CreateAsync_ThenListAsync_ReturnsFinish()
    {
        var ct = CancellationToken.None;
        await service.CreateAsync(Input(), ct);

        var list = await service.ListAsync(false, ct);

        Assert.Single(list);
        Assert.Equal("RAL9010", list[0].Code);
        Assert.Equal("Bianco", list[0].Name);
        Assert.Equal(1.5m, list[0].CostAmount);
    }

    [Fact]
    public async Task CreateAsync_DuplicateCode_ThrowsDomainException()
    {
        var ct = CancellationToken.None;
        await service.CreateAsync(Input(), ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateAsync(Input(code: "ral9010"), ct));
    }

    [Fact]
    public async Task UpdateAsync_ChangesNameAndCost()
    {
        var ct = CancellationToken.None;
        var created = await service.CreateAsync(Input(), ct);

        var updated = await service.UpdateAsync(created.Id, Input(name: "Grigio", code: "RAL9010"), ct);

        Assert.Equal("Grigio", updated.Name);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateCode_ThrowsDomainException()
    {
        var ct = CancellationToken.None;
        await service.CreateAsync(Input(code: "RAL9010"), ct);
        var second = await service.CreateAsync(Input(code: "RAL7016", name: "Antracite"), ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.UpdateAsync(second.Id, Input(code: "RAL9010"), ct));
    }

    [Fact]
    public async Task SetActiveAsync_Deactivate_HiddenFromInactiveList()
    {
        var ct = CancellationToken.None;
        var created = await service.CreateAsync(Input(), ct);

        await service.SetActiveAsync(created.Id, false, ct);

        var withoutInactive = await service.ListAsync(false, ct);
        var withInactive = await service.ListAsync(true, ct);

        Assert.Empty(withoutInactive);
        Assert.Single(withInactive);
    }

    [Fact]
    public async Task DeleteAsync_RemovesFinish()
    {
        var ct = CancellationToken.None;
        var created = await service.CreateAsync(Input(), ct);

        await service.DeleteAsync(created.Id, ct);

        var list = await service.ListAsync(true, ct);
        Assert.Empty(list);
    }

    [Fact]
    public async Task UpdateAsync_NonExistentId_ThrowsDomainException()
    {
        var ct = CancellationToken.None;
        await Assert.ThrowsAsync<DomainException>(() =>
            service.UpdateAsync(9999, Input(), ct));
    }
}
