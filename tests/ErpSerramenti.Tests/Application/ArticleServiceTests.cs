using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public class ArticleServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db;

    public ArticleServiceTests()
    {
        _db = new SqliteTestDatabase();
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateAsync_DuplicateCode_ThrowsDomainException()
    {
        using var ctx = _db.CreateContext();
        var service = new ArticleService(new ArticleRepository(ctx));

        await service.CreateAsync(
            new ArticleInput("CER-01", "Cerniera anta-ribalta", ArticleCategory.Hardware, CostUnit.PerPiece, null, null),
            CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateAsync(
                new ArticleInput("cer-01", "Cerniera duplicata", ArticleCategory.Hardware, CostUnit.PerPiece, null, null),
                CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_FilterByCategory_ReturnsCorrectResults()
    {
        using var ctx = _db.CreateContext();
        var service = new ArticleService(new ArticleRepository(ctx));

        await service.CreateAsync(
            new ArticleInput("CER-01", "Cerniera anta-ribalta", ArticleCategory.Hardware, CostUnit.PerPiece, null, null),
            CancellationToken.None);

        var gaskets = await service.ListAsync(ArticleCategory.Gasket, false, CancellationToken.None);
        Assert.Empty(gaskets);

        var all = await service.ListAsync(null, false, CancellationToken.None);
        Assert.Single(all);
    }
}
