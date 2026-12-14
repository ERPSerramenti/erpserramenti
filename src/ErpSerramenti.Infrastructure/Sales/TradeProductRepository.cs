using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Sales;

/// <summary>
/// Implementazione EF Core del repository per i prodotti commercializzati.
/// </summary>
public sealed class TradeProductRepository : ITradeProductRepository
{
    private readonly ErpDbContext _db;

    /// <summary>Crea una nuova istanza del repository.</summary>
    /// <param name="db">Il contesto database.</param>
    public TradeProductRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TradeProduct>> ListAsync(bool includeInactive, CancellationToken ct)
    {
        var query = _db.Set<TradeProduct>().Include(tp => tp.Category).AsQueryable();

        if (!includeInactive)
            query = query.Where(tp => tp.IsActive);

        return await query
            .OrderBy(tp => tp.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<TradeProduct?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<TradeProduct>()
            .Include(tp => tp.Category)
            .FirstOrDefaultAsync(tp => tp.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        return await _db.Set<TradeProduct>()
            .AnyAsync(tp => tp.Code == normalizedCode
                && (excludeId == null || tp.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(TradeProduct product, CancellationToken ct)
    {
        await _db.Set<TradeProduct>().AddAsync(product, ct);
    }

    /// <inheritdoc />
    public void Remove(TradeProduct product)
    {
        _db.Set<TradeProduct>().Remove(product);
    }

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }
}
