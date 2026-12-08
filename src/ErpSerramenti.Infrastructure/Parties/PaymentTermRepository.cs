using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Parties;

/// <summary>
/// Repository per la persistenza delle condizioni di pagamento.
/// </summary>
public sealed class PaymentTermRepository : IPaymentTermRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="PaymentTermRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public PaymentTermRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PaymentTerm>> ListAsync(bool includeInactive, CancellationToken ct)
    {
        IQueryable<PaymentTerm> query = _db.Set<PaymentTerm>();

        if (!includeInactive)
        {
            query = query.Where(pt => pt.IsActive);
        }

        return await query
            .OrderBy(pt => pt.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<PaymentTerm?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Set<PaymentTerm>()
            .FirstOrDefaultAsync(pt => pt.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct)
    {
        return await _db.Set<PaymentTerm>()
            .AnyAsync(pt => pt.Code == code && (excludeId == null || pt.Id != excludeId), ct);
    }

    /// <inheritdoc />
    public async Task AddAsync(PaymentTerm paymentTerm, CancellationToken ct)
    {
        await _db.Set<PaymentTerm>().AddAsync(paymentTerm, ct);
    }

    /// <inheritdoc />
    public void Remove(PaymentTerm paymentTerm)
    {
        _db.Set<PaymentTerm>().Remove(paymentTerm);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
