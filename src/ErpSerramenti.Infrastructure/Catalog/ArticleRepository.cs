using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Catalog;

/// <summary>
/// Repository per l'accesso ai dati degli articoli.
/// </summary>
public sealed class ArticleRepository : IArticleRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="ArticleRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public ArticleRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Article>> ListAsync(
        ArticleCategory? category,
        bool includeInactive,
        CancellationToken ct)
    {
        IQueryable<Article> query = _db.Set<Article>();

        if (category.HasValue)
        {
            query = query.Where(a => a.Category == category.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(a => a.IsActive);
        }

        return await query
            .OrderBy(a => a.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Article?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<Article>()
            .FirstOrDefaultAsync(a => a.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(
        string code,
        int? excludeId,
        CancellationToken ct)
    {
        return await _db.Set<Article>()
            .AnyAsync(a => a.Code == code && (excludeId == null || a.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(Article article, CancellationToken ct)
    {
        await _db.Set<Article>().AddAsync(article, ct);
    }

    /// <inheritdoc />
    public void Remove(Article article)
    {
        _db.Set<Article>().Remove(article);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
