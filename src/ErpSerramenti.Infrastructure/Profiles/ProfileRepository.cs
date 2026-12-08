using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Profiles;

/// <summary>
/// Implementazione EF Core del repository per i profili.
/// </summary>
public sealed class ProfileRepository : IProfileRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="ProfileRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public ProfileRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Profile>> ListBySystemAsync(
        int systemId,
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Profile> query = _db.Set<Profile>()
            .AsNoTracking()
            .Where(p => p.SystemId == systemId);

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        return await query
            .OrderBy(p => p.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Profile?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Profile>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        int systemId,
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        IQueryable<Profile> query = _db.Set<Profile>()
            .Where(p => p.SystemId == systemId && p.Code == code);

        if (excludeId.HasValue)
        {
            query = query.Where(p => p.Id != excludeId.Value);
        }

        return await query.AnyAsync(ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Profile profile, CancellationToken ct)
    {
        await _db.Set<Profile>().AddAsync(profile, ct);
    }

    /// <inheritdoc />
    public void Remove(Profile profile)
    {
        _db.Set<Profile>().Remove(profile);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
