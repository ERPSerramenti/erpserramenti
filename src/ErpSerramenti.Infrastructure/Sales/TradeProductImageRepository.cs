using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Sales;

/// <summary>
/// Implementazione EF Core del repository per le immagini dei prodotti commercializzati.
/// </summary>
public sealed class TradeProductImageRepository : ITradeProductImageRepository
{
    private readonly ErpDbContext _db;

    /// <summary>Crea una nuova istanza del repository.</summary>
    /// <param name="db">Il contesto database.</param>
    public TradeProductImageRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TradeProductImage>> ListAsync(int tradeProductId, CancellationToken ct)
    {
        return await _db.Set<TradeProductImage>()
            .Where(i => i.TradeProductId == tradeProductId)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<TradeProductImage?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<TradeProductImage>()
            .FirstOrDefaultAsync(i => i.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, byte[]>> MainThumbnailsAsync(IReadOnlyCollection<int> tradeProductIds, CancellationToken ct)
    {
        var ids = tradeProductIds.Distinct().ToList();

        var rows = await _db.Set<TradeProductImage>()
            .AsNoTracking()
            .Where(i => ids.Contains(i.TradeProductId))
            .OrderBy(i => i.TradeProductId)
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Select(i => new { i.TradeProductId, i.Thumbnail })
            .ToListAsync(ct);

        var result = new Dictionary<int, byte[]>();
        foreach (var row in rows)
        {
            result.TryAdd(row.TradeProductId, row.Thumbnail);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, byte[]>> MainImagesAsync(IReadOnlyCollection<int> tradeProductIds, CancellationToken ct)
    {
        var ids = tradeProductIds.Distinct().ToList();

        var idRows = await _db.Set<TradeProductImage>()
            .AsNoTracking()
            .Where(i => ids.Contains(i.TradeProductId))
            .OrderBy(i => i.TradeProductId)
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.TradeProductId })
            .ToListAsync(ct);

        var mainIds = new HashSet<int>();
        var productToMainId = new Dictionary<int, int>();
        foreach (var row in idRows)
        {
            if (productToMainId.TryAdd(row.TradeProductId, row.Id))
            {
                mainIds.Add(row.Id);
            }
        }

        if (mainIds.Count == 0)
            return new Dictionary<int, byte[]>();

        var contentRows = await _db.Set<TradeProductImage>()
            .AsNoTracking()
            .Where(i => mainIds.Contains(i.Id))
            .Select(i => new { i.TradeProductId, i.Content })
            .ToListAsync(ct);

        var result = new Dictionary<int, byte[]>();
        foreach (var row in contentRows)
        {
            result.TryAdd(row.TradeProductId, row.Content);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task AddAsync(TradeProductImage image, CancellationToken ct)
    {
        await _db.Set<TradeProductImage>().AddAsync(image, ct);
    }

    /// <inheritdoc />
    public void Remove(TradeProductImage image)
    {
        _db.Set<TradeProductImage>().Remove(image);
    }

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }
}
