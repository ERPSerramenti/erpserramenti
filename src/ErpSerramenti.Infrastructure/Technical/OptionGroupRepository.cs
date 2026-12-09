using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Technical;

/// <summary>
/// Repository per l'accesso ai dati dei gruppi di opzioni.
/// </summary>
public sealed class OptionGroupRepository : IOptionGroupRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="OptionGroupRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public OptionGroupRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OptionGroup>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<OptionGroup> query = _db.Set<OptionGroup>()
            .Include(og => og.Values);

        if (!includeInactive)
        {
            query = query.Where(og => og.IsActive);
        }

        return await query
            .OrderBy(og => og.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<OptionGroup?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<OptionGroup>()
            .Include(og => og.Values)
            .FirstOrDefaultAsync(og => og.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<OptionGroup>()
            .AnyAsync(og => og.Code == code && (excludeId == null || og.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(OptionGroup optionGroup, CancellationToken ct)
    {
        await _db.Set<OptionGroup>().AddAsync(optionGroup, ct);
    }

    /// <inheritdoc />
    public void Remove(OptionGroup optionGroup)
    {
        _db.Set<OptionGroup>().Remove(optionGroup);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
