using ErpSerramenti.Application.Organization;
using ErpSerramenti.Domain.Organization;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Organization;

/// <summary>
/// Lettura del profilo aziendale dal database.
/// </summary>
public sealed class CompanyProfileReader : ICompanyProfileReader
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="CompanyProfileReader"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public CompanyProfileReader(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<CompanyProfile?> GetAsync(CancellationToken ct)
    {
        return await _db.Set<CompanyProfile>()
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(ct);
    }
}
