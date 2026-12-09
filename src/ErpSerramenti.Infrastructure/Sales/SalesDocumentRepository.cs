using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Sales;

/// <summary>
/// Repository per l'accesso ai dati dei documenti di vendita.
/// </summary>
public sealed class SalesDocumentRepository : ISalesDocumentRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="SalesDocumentRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public SalesDocumentRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SalesDocument>> ListAsync(
        SalesDocumentKind? kind,
        CancellationToken ct)
    {
        // Le righe servono già nell'elenco: selezionando un documento devono comparire subito.
        IQueryable<SalesDocument> query = _db.Set<SalesDocument>()
            .AsNoTracking()
            .Include(d => d.Lines);

        if (kind.HasValue)
        {
            query = query.Where(d => d.Kind == kind.Value);
        }

        return await query
            .OrderByDescending(d => d.Year)
            .ThenByDescending(d => d.Number)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<SalesDocument?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<SalesDocument>()
            .Include(d => d.Lines)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<int> NextNumberAsync(
        SalesDocumentKind kind,
        int year,
        CancellationToken ct)
    {
        int? maxNumber = await _db.Set<SalesDocument>()
            .Where(d => d.Kind == kind && d.Year == year)
            .MaxAsync(d => (int?)d.Number, ct);

        return maxNumber.HasValue ? maxNumber.Value + 1 : 1;
    }

    /// <inheritdoc />
    public async Task AddAsync(SalesDocument document, CancellationToken ct)
    {
        await _db.Set<SalesDocument>().AddAsync(document, ct);
    }

    /// <inheritdoc />
    public void Remove(SalesDocument document)
    {
        _db.Set<SalesDocument>().Remove(document);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
