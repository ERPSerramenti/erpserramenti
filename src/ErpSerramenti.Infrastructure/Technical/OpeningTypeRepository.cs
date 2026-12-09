using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Technical;

/// <summary>
/// Repository per l'accesso ai dati dei tipi di apertura.
/// </summary>
public sealed class OpeningTypeRepository : IOpeningTypeRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="OpeningTypeRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public OpeningTypeRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OpeningType>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<OpeningType> query = _db.Set<OpeningType>()
            .Include(ot => ot.Layouts);

        if (!includeInactive)
        {
            query = query.Where(ot => ot.IsActive);
        }

        return await query
            .OrderBy(ot => ot.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<OpeningType?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<OpeningType>()
            .Include(ot => ot.Layouts)
            .FirstOrDefaultAsync(ot => ot.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<OpeningType>()
            .AnyAsync(ot => ot.Code == code && (excludeId == null || ot.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(OpeningType openingType, CancellationToken ct)
    {
        await _db.Set<OpeningType>().AddAsync(openingType, ct);
    }

    /// <inheritdoc />
    public void Remove(OpeningType openingType)
    {
        _db.Set<OpeningType>().Remove(openingType);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
