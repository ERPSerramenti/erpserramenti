using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Technical;

/// <summary>
/// Repository per l'accesso ai dati degli accessori.
/// </summary>
public sealed class AccessoryRepository : IAccessoryRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="AccessoryRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public AccessoryRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Accessory>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Accessory> query = _db.Set<Accessory>();

        if (!includeInactive)
        {
            query = query.Where(a => a.IsActive);
        }

        return await query
            .OrderBy(a => a.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Accessory?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Accessory>()
            .FirstOrDefaultAsync(a => a.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<Accessory>()
            .AnyAsync(a => a.Code == code && (excludeId == null || a.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Accessory accessory, CancellationToken ct)
    {
        await _db.Set<Accessory>().AddAsync(accessory, ct);
    }

    /// <inheritdoc />
    public void Remove(Accessory accessory)
    {
        _db.Set<Accessory>().Remove(accessory);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
