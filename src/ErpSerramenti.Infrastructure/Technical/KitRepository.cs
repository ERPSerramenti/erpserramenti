using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Technical;

/// <summary>
/// Repository per l'accesso ai dati dei kit.
/// </summary>
public sealed class KitRepository : IKitRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="KitRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public KitRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Kit>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Kit> query = _db.Set<Kit>()
            .Include(k => k.Items);

        if (!includeInactive)
        {
            query = query.Where(k => k.IsActive);
        }

        return await query
            .OrderBy(k => k.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Kit?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Kit>()
            .Include(k => k.Items)
            .FirstOrDefaultAsync(k => k.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Kit>> GetManyAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct)
    {
        return await _db.Set<Kit>()
            .Include(k => k.Items)
            .Where(k => ids.Contains(k.Id))
            .OrderBy(k => k.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<Kit>()
            .AnyAsync(k => k.Code == code && (excludeId == null || k.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Kit kit, CancellationToken ct)
    {
        await _db.Set<Kit>().AddAsync(kit, ct);
    }

    /// <inheritdoc />
    public void Remove(Kit kit)
    {
        _db.Set<Kit>().Remove(kit);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
