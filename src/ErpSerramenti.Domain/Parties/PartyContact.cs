using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Parties;

/// <summary>
/// Rappresenta un contatto (persona di riferimento) associato a un soggetto.
/// </summary>
public class PartyContact : Entity
{
    private string _name = null!;

    /// <summary>
    /// Costruttore senza parametri per EF Core.
    /// </summary>
    private PartyContact() { }

    /// <summary>
    /// Crea un nuovo contatto per un soggetto.
    /// </summary>
    /// <param name="name">Nome del contatto (obbligatorio, max 100).</param>
    /// <param name="role">Ruolo (opzionale, max 100).</param>
    /// <param name="email">Indirizzo email (opzionale, max 200).</param>
    /// <param name="phone">Numero di telefono (opzionale, max 50).</param>
    internal PartyContact(string name, string? role, string? email, string? phone)
    {
        Name = ValidateName(name);
        Role = NormalizeOptional(role, 100, "Il ruolo");
        Email = NormalizeOptional(email, 200, "L'email");
        Phone = NormalizeOptional(phone, 50, "Il telefono");
    }

    /// <summary>
    /// Identificatore del soggetto a cui il contatto è associato.
    /// </summary>
    public int PartyId { get; private set; }

    /// <summary>
    /// Nome del contatto.
    /// </summary>
    public string Name
    {
        get => _name;
        private set => _name = value;
    }

    /// <summary>
    /// Ruolo del contatto all'interno del soggetto.
    /// </summary>
    public string? Role { get; private set; }

    /// <summary>
    /// Indirizzo email del contatto.
    /// </summary>
    public string? Email { get; private set; }

    /// <summary>
    /// Numero di telefono del contatto.
    /// </summary>
    public string? Phone { get; private set; }

    /// <summary>
    /// Aggiorna i dati del contatto.
    /// </summary>
    internal void Update(string name, string? role, string? email, string? phone)
    {
        Name = ValidateName(name);
        Role = NormalizeOptional(role, 100, "Il ruolo");
        Email = NormalizeOptional(email, 200, "L'email");
        Phone = NormalizeOptional(phone, 50, "Il telefono");
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome del contatto è obbligatorio.");

        var trimmed = name.Trim();
        if (trimmed.Length > 100)
            throw new DomainException("Il nome del contatto non può superare 100 caratteri.");

        return trimmed;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainException($"{fieldName} non può superare {maxLength} caratteri.");

        return trimmed;
    }
}
