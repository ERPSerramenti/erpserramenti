using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Technical;

/// <summary>
/// Repository per l'accesso ai dati delle aperture.
/// </summary>
public sealed class OpeningRepository : IOpeningRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="OpeningRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public OpeningRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Opening>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Opening> query = _db.Set<Opening>();

        if (!includeInactive)
        {
            query = query.Where(o => o.IsActive);
        }

        return await query
            .OrderBy(o => o.Category)
            .ThenBy(o => o.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Opening?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Opening>()
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Opening>> GetManyAsync(
        IEnumerable<int> ids,
        CancellationToken ct)
    {
        var idList = ids.ToList();

        return await _db.Set<Opening>()
            .Where(o => idList.Contains(o.Id))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<Opening>()
            .AnyAsync(o => o.Code == code && (excludeId == null || o.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Opening opening, CancellationToken ct)
    {
        await _db.Set<Opening>().AddAsync(opening, ct);
    }

    /// <inheritdoc />
    public void Remove(Opening opening)
    {
        _db.Set<Opening>().Remove(opening);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
