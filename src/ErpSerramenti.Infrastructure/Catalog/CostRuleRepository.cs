using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Catalog;

/// <summary>
/// Repository per l'accesso ai dati delle regole di costo.
/// </summary>
public sealed class CostRuleRepository : ICostRuleRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="CostRuleRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public CostRuleRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CostRule>> ListForAsync(
        CostItemKind kind,
        int itemId,
        CancellationToken ct)
    {
        IQueryable<CostRule> query = _db.Set<CostRule>();

        query = kind switch
        {
            CostItemKind.Profile => query.Where(cr => cr.ProfileId == itemId),
            CostItemKind.Article => query.Where(cr => cr.ArticleId == itemId),
            CostItemKind.Glass   => query.Where(cr => cr.GlassId == itemId),
            _ => query.Where(cr => false)
        };

        return await query
            .OrderByDescending(cr => cr.ValidFrom)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<CostRule?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<CostRule>()
            .FirstOrDefaultAsync(cr => cr.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(CostRule costRule, CancellationToken ct)
    {
        await _db.Set<CostRule>().AddAsync(costRule, ct);
    }

    /// <inheritdoc />
    public void Remove(CostRule costRule)
    {
        _db.Set<CostRule>().Remove(costRule);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
