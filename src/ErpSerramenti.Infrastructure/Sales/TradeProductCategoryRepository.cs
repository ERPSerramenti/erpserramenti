using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Sales;

/// <summary>
/// Implementazione EF Core del repository per le categorie di prodotti commercializzati.
/// </summary>
public sealed class TradeProductCategoryRepository : ITradeProductCategoryRepository
{
    private readonly ErpDbContext _db;

    /// <summary>Crea una nuova istanza del repository.</summary>
    /// <param name="db">Il contesto database.</param>
    public TradeProductCategoryRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TradeProductCategory>> ListAsync(CancellationToken ct)
    {
        return await _db.Set<TradeProductCategory>()
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<TradeProductCategory?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<TradeProductCategory>()
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken ct)
    {
        var n = name.Trim().ToLower();

        return await _db.Set<TradeProductCategory>()
            .AnyAsync(c => c.Name.ToLower() == n
                && (excludeId == null || c.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task<bool> IsInUseAsync(int id, CancellationToken ct)
    {
        return await _db.Set<TradeProduct>()
            .AnyAsync(p => p.CategoryId == id, ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(TradeProductCategory category, CancellationToken ct)
    {
        await _db.Set<TradeProductCategory>().AddAsync(category, ct);
    }

    /// <inheritdoc />
    public void Remove(TradeProductCategory category)
    {
        _db.Set<TradeProductCategory>().Remove(category);
    }

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }
}
