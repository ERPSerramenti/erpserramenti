using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;

namespace ErpSerramenti.Application.Parties;

/// <summary>
/// Servizio applicativo per la gestione delle condizioni di pagamento.
/// </summary>
public sealed class PaymentTermService
{
    private readonly IPaymentTermRepository repository;

    /// <summary>
    /// Costruttore del servizio condizioni di pagamento.
    /// </summary>
    /// <param name="repository">Repository delle condizioni di pagamento.</param>
    public PaymentTermService(IPaymentTermRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca le condizioni di pagamento ordinate per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche le condizioni disattivate.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle condizioni di pagamento.</returns>
    public Task<IReadOnlyList<PaymentTerm>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Crea una nuova condizione di pagamento.
    /// </summary>
    /// <param name="code">Codice della condizione.</param>
    /// <param name="description">Descrizione della condizione.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La condizione creata.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<PaymentTerm> CreateAsync(string code, string description, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var paymentTerm = new PaymentTerm(normalizedCode, description);

        await repository.AddAsync(paymentTerm, ct);
        await repository.SaveChangesAsync(ct);

        return paymentTerm;
    }

    /// <summary>
    /// Aggiorna una condizione di pagamento esistente.
    /// </summary>
    /// <param name="id">Identificativo della condizione di pagamento.</param>
    /// <param name="code">Nuovo codice.</param>
    /// <param name="description">Nuova descrizione.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La condizione aggiornata.</returns>
    /// <exception cref="DomainException">Se la condizione non esiste o il codice è duplicato.</exception>
    public async Task<PaymentTerm> UpdateAsync(int id, string code, string description, CancellationToken ct)
    {
        var paymentTerm = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Condizione di pagamento non trovata.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        paymentTerm.Update(normalizedCode, description);

        await repository.SaveChangesAsync(ct);

        return paymentTerm;
    }

    /// <summary>
    /// Attiva o disattiva una condizione di pagamento.
    /// </summary>
    /// <param name="id">Identificativo della condizione di pagamento.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se la condizione non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var paymentTerm = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Condizione di pagamento non trovata.");

        if (active)
        {
            paymentTerm.Activate();
        }
        else
        {
            paymentTerm.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina una condizione di pagamento. Se non trovata non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo della condizione di pagamento.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var paymentTerm = await repository.GetAsync(id, ct);

        if (paymentTerm is null)
        {
            return;
        }

        repository.Remove(paymentTerm);
        await repository.SaveChangesAsync(ct);
    }
}
