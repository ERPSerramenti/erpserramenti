using ErpSerramenti.Domain.Parties;

namespace ErpSerramenti.Application.Parties;

/// <summary>
/// Contratto del repository per la persistenza delle condizioni di pagamento.
/// </summary>
public interface IPaymentTermRepository
{
    /// <summary>
    /// Elenca le condizioni di pagamento ordinate per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche le condizioni disattivate.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle condizioni di pagamento.</returns>
    Task<IReadOnlyList<PaymentTerm>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>
    /// Recupera una condizione di pagamento per identificativo.
    /// </summary>
    /// <param name="id">Identificativo della condizione di pagamento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La condizione trovata oppure null.</returns>
    Task<PaymentTerm?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se un codice è già in uso, escludendo eventualmente un identificativo.
    /// </summary>
    /// <param name="code">Codice da verificare.</param>
    /// <param name="excludeId">Identificativo da escludere dal controllo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>True se il codice esiste già.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>
    /// Aggiunge una nuova condizione di pagamento al repository.
    /// </summary>
    /// <param name="paymentTerm">La condizione da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(PaymentTerm paymentTerm, CancellationToken ct);

    /// <summary>
    /// Rimuove una condizione di pagamento dal repository.
    /// </summary>
    /// <param name="paymentTerm">La condizione da rimuovere.</param>
    void Remove(PaymentTerm paymentTerm);

    /// <summary>
    /// Salva le modifiche pendenti.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
