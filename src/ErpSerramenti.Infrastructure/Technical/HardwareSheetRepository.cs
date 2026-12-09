using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Technical;

/// <summary>
/// Repository per l'accesso ai dati delle schede ferramenta.
/// </summary>
public sealed class HardwareSheetRepository : IHardwareSheetRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="HardwareSheetRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public HardwareSheetRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<HardwareSheet>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<HardwareSheet> query = _db.Set<HardwareSheet>()
            .Include(s => s.Items);

        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<HardwareSheet?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<HardwareSheet>()
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<HardwareSheet>()
            .AnyAsync(s => s.Code == code && (excludeId == null || s.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(HardwareSheet sheet, CancellationToken ct)
    {
        await _db.Set<HardwareSheet>().AddAsync(sheet, ct);
    }

    /// <inheritdoc />
    public void Remove(HardwareSheet sheet)
    {
        _db.Set<HardwareSheet>().Remove(sheet);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
