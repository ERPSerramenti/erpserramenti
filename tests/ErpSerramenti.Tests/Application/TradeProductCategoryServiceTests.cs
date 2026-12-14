using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Infrastructure.Sales;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test unitari per <see cref="TradeProductCategoryService"/>.
/// </summary>
public sealed class TradeProductCategoryServiceTests : IDisposable
{
    private readonly SqliteTestDatabase database;
    private readonly ErpDbContext context;
    private readonly TradeProductCategoryService categoryService;
    private readonly TradeProductService productService;

    /// <summary>
    /// Inizializza il database SQLite e i servizi.
    /// </summary>
    public TradeProductCategoryServiceTests()
    {
        database = new SqliteTestDatabase();
        context = database.CreateContext();

        categoryService = new TradeProductCategoryService(new TradeProductCategoryRepository(context));
        productService = new TradeProductService(new TradeProductRepository(context), new PriceListRepository(context));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        context.Dispose();
        database.Dispose();
    }

    [Fact]
    public async Task Create_AssignsIncreasingSortOrder()
    {
        var first = await categoryService.CreateAsync("Porte interne", true, CancellationToken.None);
        var second = await categoryService.CreateAsync("Zanzariere", false, CancellationToken.None);

        Assert.True(second.SortOrder > first.SortOrder);

        var list = await categoryService.ListAsync(CancellationToken.None);
        Assert.Equal(2, list.Count);
        Assert.True(list[0].ShowsDoorFields);
    }

    [Fact]
    public async Task Create_DuplicateNameIgnoringCase_Throws()
    {
        await categoryService.CreateAsync("Porte interne", true, CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(() =>
            categoryService.CreateAsync("porte INTERNE", true, CancellationToken.None));
    }

    [Fact]
    public async Task Delete_CategoryInUse_Throws()
    {
        var cat = await categoryService.CreateAsync("Porte interne", true, CancellationToken.None);

        var productInput = new TradeProductInput("P1", "Porta Alfa", CostUnit.PerPiece, 100m, 200m, null, cat.Id, "Alfa", "Bianco", DoorOpeningType.Hinged, "Fornitore X");
        await productService.CreateAsync(productInput, CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(() =>
            categoryService.DeleteAsync(cat.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ProductWithDoorDetails_IsSavedAndLoadedWithCategory()
    {
        var cat = await categoryService.CreateAsync("Porte interne", true, CancellationToken.None);

        var productInput = new TradeProductInput("P1", "Porta Alfa", CostUnit.PerPiece, 100m, 200m, null, cat.Id, "Alfa", "Bianco", DoorOpeningType.Hinged, "Fornitore X");
        var created = await productService.CreateAsync(productInput, CancellationToken.None);

        var loaded = await productService.GetAsync(created.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.NotNull(loaded.Category);
        Assert.Equal("Porte interne", loaded.Category!.Name);
        Assert.Equal("Alfa", loaded.Model);
        Assert.Equal(DoorOpeningType.Hinged, loaded.OpeningType);
        Assert.Equal("Fornitore X", loaded.Supplier);
    }
}
