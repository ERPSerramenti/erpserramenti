using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Catalog;

/// <summary>
/// Repository per l'accesso ai dati delle finiture.
/// </summary>
public sealed class FinishRepository : IFinishRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="FinishRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public FinishRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Finish>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Finish> query = _db.Set<Finish>();

        if (!includeInactive)
        {
            query = query.Where(f => f.IsActive);
        }

        return await query
            .OrderBy(f => f.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Finish?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Finish>()
            .FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<Finish>()
            .AnyAsync(f => f.Code == code && (excludeId == null || f.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Finish finish, CancellationToken ct)
    {
        await _db.Set<Finish>().AddAsync(finish, ct);
    }

    /// <inheritdoc />
    public void Remove(Finish finish)
    {
        _db.Set<Finish>().Remove(finish);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
