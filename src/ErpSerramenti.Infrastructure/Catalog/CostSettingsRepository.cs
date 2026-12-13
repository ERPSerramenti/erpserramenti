using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Catalog;

/// <summary>
/// Implementazione EF Core del repository per le impostazioni dei costi.
/// </summary>
public sealed class CostSettingsRepository(ErpDbContext db) : ICostSettingsRepository
{
    /// <inheritdoc/>
    public async Task<CostSettings?> GetAsync(CancellationToken ct)
    {
        return await db.Set<CostSettings>()
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync(ct);
    }

    /// <inheritdoc/>
    public async Task AddAsync(CostSettings settings, CancellationToken ct)
    {
        await db.Set<CostSettings>().AddAsync(settings, ct);
    }

    /// <inheritdoc/>
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }
}
