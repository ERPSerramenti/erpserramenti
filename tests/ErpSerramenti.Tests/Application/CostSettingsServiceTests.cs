using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test unitari per <see cref="CostSettingsService"/>.
/// </summary>
public sealed class CostSettingsServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db;

    public CostSettingsServiceTests()
    {
        _db = new SqliteTestDatabase();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    /// <summary>
    /// Verifica che GetAsync senza dati restituisca un'istanza vuota con tutti i valori a zero.
    /// </summary>
    [Fact]
    public async Task GetAsync_WithoutData_ReturnsAllZeros()
    {
        using var ctx = _db.CreateContext();
        var repo = new ErpSerramenti.Infrastructure.Catalog.CostSettingsRepository(ctx);
        var service = new CostSettingsService(repo);

        var result = await service.GetAsync(CancellationToken.None);

        Assert.Equal(0m, result.LaborHourlyRate);
        Assert.Equal(0m, result.LaborMinutesPerPiece);
        Assert.Equal(0m, result.LaborMinutesPerSash);
        Assert.Equal(0m, result.LaborMinutesPerSquareMeter);
        Assert.Equal(0m, result.OverheadPercent);
        Assert.Equal(0m, result.MarkupPercent);
    }

    /// <summary>
    /// Verifica che SaveAsync segua poi GetAsync con un contesto nuovo restituisca i valori salvati.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ThenGetAsync_WithNewContext_ReturnsSavedValues()
    {
        var input = new CostSettingsInput(32m, 60m, 15m, 10m, 12m, 45m);

        using (var ctx = _db.CreateContext())
        {
            var repo = new ErpSerramenti.Infrastructure.Catalog.CostSettingsRepository(ctx);
            var service = new CostSettingsService(repo);
            await service.SaveAsync(input, CancellationToken.None);
        }

        using (var ctx = _db.CreateContext())
        {
            var repo = new ErpSerramenti.Infrastructure.Catalog.CostSettingsRepository(ctx);
            var service = new CostSettingsService(repo);
            var result = await service.GetAsync(CancellationToken.None);

            Assert.Equal(32m, result.LaborHourlyRate);
            Assert.Equal(60m, result.LaborMinutesPerPiece);
            Assert.Equal(15m, result.LaborMinutesPerSash);
            Assert.Equal(10m, result.LaborMinutesPerSquareMeter);
            Assert.Equal(12m, result.OverheadPercent);
            Assert.Equal(45m, result.MarkupPercent);
        }
    }

    /// <summary>
    /// Verifica che chiamare SaveAsync due volte produca una sola riga nel database.
    /// </summary>
    [Fact]
    public async Task SaveAsync_Twice_CreatesOnlyOneRow()
    {
        var input1 = new CostSettingsInput(30m, 50m, 10m, 8m, 10m, 40m);
        var input2 = new CostSettingsInput(35m, 55m, 12m, 9m, 11m, 42m);

        using (var ctx = _db.CreateContext())
        {
            var repo = new ErpSerramenti.Infrastructure.Catalog.CostSettingsRepository(ctx);
            var service = new CostSettingsService(repo);
            await service.SaveAsync(input1, CancellationToken.None);
            await service.SaveAsync(input2, CancellationToken.None);
        }

        using var checkCtx = _db.CreateContext();
        var count = await checkCtx.Set<CostSettings>().CountAsync();
        Assert.Equal(1, count);
    }

    /// <summary>
    /// Verifica che valori non validi (es. OverheadPercent 500) lancino una DomainException.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WithInvalidValues_ThrowsDomainException()
    {
        using var ctx = _db.CreateContext();
        var repo = new ErpSerramenti.Infrastructure.Catalog.CostSettingsRepository(ctx);
        var service = new CostSettingsService(repo);

        var input = new CostSettingsInput(32m, 60m, 15m, 10m, 500m, 45m);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.SaveAsync(input, CancellationToken.None));
    }
}
