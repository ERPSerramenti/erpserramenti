using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Sales;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test unitari per <see cref="TradeProductService"/>.
/// </summary>
public sealed class TradeProductServiceTests : IDisposable
{
    private readonly SqliteTestDatabase database;
    private readonly ErpDbContext context;
    private readonly TradeProductService service;

    /// <summary>
    /// Inizializza il database SQLite e il servizio.
    /// </summary>
    public TradeProductServiceTests()
    {
        database = new SqliteTestDatabase();
        context = database.CreateContext();

        var productRepo = new TradeProductRepository(context);
        var priceListRepo = new PriceListRepository(context);

        service = new TradeProductService(productRepo, priceListRepo);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        context.Dispose();
        database.Dispose();
    }

    [Fact]
    public async Task CreateAndList_ReturnsProduct()
    {
        var input = new TradeProductInput("PRO-001", "Prodotto Test", CostUnit.PerPiece, 10m, 25m, null);

        var created = await service.CreateAsync(input, CancellationToken.None);
        var list = await service.ListAsync(false, CancellationToken.None);

        Assert.Single(list);
        Assert.Equal("PRO-001", list[0].Code);
        Assert.Equal("Prodotto Test", list[0].Name);
    }

    [Fact]
    public async Task Create_DuplicateCode_ThrowsDomainException()
    {
        var input = new TradeProductInput("DUP", "First", CostUnit.PerPiece, 5m, 10m, null);
        await service.CreateAsync(input, CancellationToken.None);

        var duplicate = new TradeProductInput("dup", "Second", CostUnit.PerPiece, 5m, 10m, null);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateAsync(duplicate, CancellationToken.None));
    }

    [Fact]
    public async Task Update_ChangesNameAndPrices()
    {
        var input = new TradeProductInput("UPD", "Old Name", CostUnit.PerPiece, 10m, 20m, null);
        var created = await service.CreateAsync(input, CancellationToken.None);

        var updateInput = new TradeProductInput("UPD", "New Name", CostUnit.PerPiece, 15m, 30m, "Updated");
        var updated = await service.UpdateAsync(created.Id, updateInput, CancellationToken.None);

        Assert.Equal("New Name", updated.Name);
        Assert.Equal(15m, updated.PurchaseCost);
        Assert.Equal(30m, updated.SalePrice);
        Assert.Equal("Updated", updated.Notes);
    }

    [Fact]
    public async Task Deactivate_ListWithoutInactive_IsEmpty()
    {
        var input = new TradeProductInput("ACT", "Active Product", CostUnit.PerPiece, 5m, 10m, null);
        var created = await service.CreateAsync(input, CancellationToken.None);

        await service.SetActiveAsync(created.Id, false, CancellationToken.None);

        var list = await service.ListAsync(false, CancellationToken.None);
        Assert.Empty(list);
    }

    [Fact]
    public async Task PriceForAsync_WithoutPriceList_ReturnsSalePrice()
    {
        var input = new TradeProductInput("PRC", "Price Product", CostUnit.PerPiece, 10m, 50m, null);
        var created = await service.CreateAsync(input, CancellationToken.None);

        var price = await service.PriceForAsync(created.Id, null, CancellationToken.None);

        Assert.Equal(50m, price);
    }

    [Fact]
    public async Task PriceForAsync_WithPriceList_NoPrice_ReturnsSalePrice()
    {
        var input = new TradeProductInput("PLN", "List Product", CostUnit.PerPiece, 10m, 50m, null);
        var created = await service.CreateAsync(input, CancellationToken.None);

        var priceList = new PriceList("STD", "Listino Standard", DateOnly.FromDateTime(DateTime.Today));
        var priceListRepo = new PriceListRepository(context);
        await priceListRepo.AddAsync(priceList, CancellationToken.None);
        await priceListRepo.SaveChangesAsync(CancellationToken.None);

        var price = await service.PriceForAsync(created.Id, priceList.Id, CancellationToken.None);

        Assert.Equal(50m, price);
    }

    [Fact]
    public async Task SetListPriceAsync_ThenPriceFor_ReturnsListPrice()
    {
        var input = new TradeProductInput("SLP", "Set List Product", CostUnit.PerPiece, 10m, 50m, null);
        var created = await service.CreateAsync(input, CancellationToken.None);

        var priceList = new PriceList("STD2", "Listino 2", DateOnly.FromDateTime(DateTime.Today));
        var priceListRepo = new PriceListRepository(context);
        await priceListRepo.AddAsync(priceList, CancellationToken.None);
        await priceListRepo.SaveChangesAsync(CancellationToken.None);

        await service.SetListPriceAsync(priceList.Id, created.Id, 95m, CancellationToken.None);

        var price = await service.PriceForAsync(created.Id, priceList.Id, CancellationToken.None);

        Assert.Equal(95m, price);
    }

    [Fact]
    public async Task SetListPriceAsync_NullPrice_RevertsToSalePrice()
    {
        var input = new TradeProductInput("RVS", "Revert Product", CostUnit.PerPiece, 10m, 50m, null);
        var created = await service.CreateAsync(input, CancellationToken.None);

        var priceList = new PriceList("STD3", "Listino 3", DateOnly.FromDateTime(DateTime.Today));
        var priceListRepo = new PriceListRepository(context);
        await priceListRepo.AddAsync(priceList, CancellationToken.None);
        await priceListRepo.SaveChangesAsync(CancellationToken.None);

        await service.SetListPriceAsync(priceList.Id, created.Id, 95m, CancellationToken.None);
        await service.SetListPriceAsync(priceList.Id, created.Id, null, CancellationToken.None);

        var price = await service.PriceForAsync(created.Id, priceList.Id, CancellationToken.None);

        Assert.Equal(50m, price);
    }

    [Fact]
    public async Task Create_NegativePrice_ThrowsDomainException()
    {
        var input = new TradeProductInput("NEG", "Negative Product", CostUnit.PerPiece, -1m, -5m, null);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateAsync(input, CancellationToken.None));
    }
}
