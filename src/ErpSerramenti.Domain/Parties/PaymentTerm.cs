using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Parties;

/// <summary>
/// Rappresenta una condizione di pagamento (es. RT, 30gg, 60gg).
/// </summary>
public class PaymentTerm : Entity
{
    private string _code = null!;
    private string _description = null!;

    /// <summary>
    /// Costruttore senza parametri per EF Core.
    /// </summary>
    private PaymentTerm() { }

    /// <summary>
    /// Crea una nuova condizione di pagamento.
    /// </summary>
    /// <param name="code">Codice univoco (obbligatorio, max 20).</param>
    /// <param name="description">Descrizione (obbligatoria, max 200).</param>
    public PaymentTerm(string code, string description)
    {
        Code = ValidateCode(code);
        Description = ValidateDescription(description);
        IsActive = true;
    }

    /// <summary>
    /// Codice della condizione di pagamento.
    /// </summary>
    public string Code
    {
        get => _code;
        private set => _code = value;
    }

    /// <summary>
    /// Descrizione della condizione di pagamento.
    /// </summary>
    public string Description
    {
        get => _description;
        private set => _description = value;
    }

    /// <summary>
    /// Indica se la condizione di pagamento è attiva.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Aggiorna codice e descrizione della condizione di pagamento.
    /// </summary>
    /// <param name="code">Nuovo codice.</param>
    /// <param name="description">Nuova descrizione.</param>
    public void Update(string code, string description)
    {
        Code = ValidateCode(code);
        Description = ValidateDescription(description);
    }

    /// <summary>
    /// Attiva la condizione di pagamento.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva la condizione di pagamento.
    /// </summary>
    public void Deactivate() => IsActive = false;

    private static string ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice della condizione di pagamento è obbligatorio.");

        var trimmed = code.Trim().ToUpperInvariant();
        if (trimmed.Length > 20)
            throw new DomainException("Il codice della condizione di pagamento non può superare 20 caratteri.");

        return trimmed;
    }

    private static string ValidateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("La descrizione della condizione di pagamento è obbligatoria.");

        var trimmed = description.Trim();
        if (trimmed.Length > 200)
            throw new DomainException("La descrizione della condizione di pagamento non può superare 200 caratteri.");

        return trimmed;
    }
}
