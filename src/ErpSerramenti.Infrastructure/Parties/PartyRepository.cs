using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Parties;

/// <summary>
/// Repository per la persistenza dei soggetti anagrafici.
/// </summary>
public sealed class PartyRepository : IPartyRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="PartyRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public PartyRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Party>> SearchAsync(
        string? text,
        PartyRoleFilter role,
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Party> query = _db.Set<Party>();

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        query = role switch
        {
            PartyRoleFilter.Customers => query.Where(p => p.IsCustomer),
            PartyRoleFilter.Suppliers => query.Where(p => p.IsSupplier),
            PartyRoleFilter.All => query,
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(t) ||
                p.Code.ToLower().Contains(t) ||
                (p.VatNumber != null && p.VatNumber.Contains(t)));
        }

        return await query
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Party?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Party>()
            .Include(p => p.Addresses)
            .Include(p => p.Contacts)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct)
    {
        return await _db.Set<Party>()
            .AnyAsync(p => p.Code == code && (excludeId == null || p.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Party party, CancellationToken ct)
    {
        await _db.Set<Party>().AddAsync(party, ct);
    }

    /// <inheritdoc />
    public void Remove(Party party)
    {
        _db.Set<Party>().Remove(party);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
