using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Technical;

/// <summary>
/// Repository per l'accesso ai dati dei set di regole hardware.
/// </summary>
public sealed class HardwareRuleSetRepository : IHardwareRuleSetRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="HardwareRuleSetRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public HardwareRuleSetRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<HardwareRuleSet>> ListAsync(
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<HardwareRuleSet> query = _db.Set<HardwareRuleSet>()
            .Include(rs => rs.Rules);

        if (!includeInactive)
        {
            query = query.Where(rs => rs.IsActive);
        }

        return await query
            .OrderBy(rs => rs.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<HardwareRuleSet?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<HardwareRuleSet>()
            .Include(rs => rs.Rules)
            .FirstOrDefaultAsync(rs => rs.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<HardwareRuleSet>> ListForOpeningTypeAsync(
        int openingTypeId,
        CancellationToken ct)
    {
        return await _db.Set<HardwareRuleSet>()
            .Include(rs => rs.Rules)
            .Where(rs => rs.OpeningTypeId == openingTypeId)
            .OrderBy(rs => rs.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<HardwareRuleSet>()
            .AnyAsync(rs => rs.Code == code && (excludeId == null || rs.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(HardwareRuleSet ruleSet, CancellationToken ct)
    {
        await _db.Set<HardwareRuleSet>().AddAsync(ruleSet, ct);
    }

    /// <inheritdoc />
    public void Remove(HardwareRuleSet ruleSet)
    {
        _db.Set<HardwareRuleSet>().Remove(ruleSet);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
