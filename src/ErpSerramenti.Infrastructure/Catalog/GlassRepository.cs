using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Catalog;

/// <summary>
/// Repository per l'accesso ai dati dei vetri.
/// </summary>
public sealed class GlassRepository : IGlassRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="GlassRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public GlassRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Glass>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Glass> query = _db.Set<Glass>();

        if (!includeInactive)
        {
            query = query.Where(g => g.IsActive);
        }

        return await query
            .OrderBy(g => g.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Glass?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Glass>()
            .FirstOrDefaultAsync(g => g.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<Glass>()
            .AnyAsync(g => g.Code == code && (excludeId == null || g.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Glass glass, CancellationToken ct)
    {
        await _db.Set<Glass>().AddAsync(glass, ct);
    }

    /// <inheritdoc />
    public void Remove(Glass glass)
    {
        _db.Set<Glass>().Remove(glass);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
