using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Profiles;

/// <summary>
/// Implementazione EF Core del repository per i sistemi di profilati.
/// </summary>
public sealed class ProfileSystemRepository : IProfileSystemRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="ProfileSystemRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public ProfileSystemRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProfileSystem>> ListAsync(
        int? manufacturerId,
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<ProfileSystem> query = _db.Set<ProfileSystem>().AsNoTracking();

        if (manufacturerId.HasValue)
        {
            query = query.Where(s => s.ManufacturerId == manufacturerId.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Name)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<ProfileSystem?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<ProfileSystem>()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> NameExistsAsync(
        int manufacturerId,
        string name,
        int? excludeId,
        CancellationToken ct)
    {
        IQueryable<ProfileSystem> query = _db.Set<ProfileSystem>()
            .Where(s => s.ManufacturerId == manufacturerId && s.Name == name);

        if (excludeId.HasValue)
        {
            query = query.Where(s => s.Id != excludeId.Value);
        }

        return await query.AnyAsync(ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(ProfileSystem system, CancellationToken ct)
    {
        await _db.Set<ProfileSystem>().AddAsync(system, ct);
    }

    /// <inheritdoc />
    public void Remove(ProfileSystem system)
    {
        _db.Set<ProfileSystem>().Remove(system);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
