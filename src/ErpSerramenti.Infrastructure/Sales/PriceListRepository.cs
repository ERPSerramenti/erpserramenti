using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Sales;

/// <summary>
/// Repository per l'accesso ai dati dei listini di vendita.
/// </summary>
public sealed class PriceListRepository : IPriceListRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="PriceListRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public PriceListRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PriceList>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<PriceList> query = _db.Set<PriceList>()
            .Include(p => p.Tables)
            .Include(p => p.Surcharges);

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        return await query
            .OrderBy(p => p.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<PriceList?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<PriceList>()
            .Include(p => p.Tables)
                .ThenInclude(t => t.Cells)
            .Include(p => p.Surcharges)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsCodeAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<PriceList>()
            .AnyAsync(p => p.Code == code && (excludeId == null || p.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(PriceList priceList, CancellationToken ct)
    {
        await _db.Set<PriceList>().AddAsync(priceList, ct);
    }

    /// <inheritdoc />
    public void Remove(PriceList priceList)
    {
        _db.Set<PriceList>().Remove(priceList);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
