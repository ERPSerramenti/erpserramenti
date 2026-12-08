using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Parties;

/// <summary>
/// Rappresenta un indirizzo associato a un soggetto (sede legale, consegna, fatturazione).
/// </summary>
public class PartyAddress : Entity
{
    private string _street = null!;
    private string _city = null!;
    private string _country = null!;

    /// <summary>
    /// Costruttore senza parametri per EF Core.
    /// </summary>
    private PartyAddress() { }

    /// <summary>
    /// Crea un nuovo indirizzo per un soggetto.
    /// </summary>
    /// <param name="kind">Tipologia di indirizzo.</param>
    /// <param name="street">Via e numero civico (obbligatorio, max 200).</param>
    /// <param name="postalCode">CAP (opzionale, max 10).</param>
    /// <param name="city">Città (obbligatoria, max 100).</param>
    /// <param name="province">Provincia (opzionale, max 5).</param>
    /// <param name="country">Paese in formato ISO 3166-1 alfa-2 (default "IT").</param>
    internal PartyAddress(AddressKind kind, string street, string? postalCode, string city, string? province, string country)
    {
        Kind = kind;
        Street = ValidateStreet(street);
        PostalCode = NormalizeOptional(postalCode, 10, "CAP");
        City = ValidateCity(city);
        Province = NormalizeProvince(province);
        Country = ValidateCountry(country);
    }

    /// <summary>
    /// Identificatore del soggetto a cui l'indirizzo è associato.
    /// </summary>
    public int PartyId { get; private set; }

    /// <summary>
    /// Tipologia di indirizzo.
    /// </summary>
    public AddressKind Kind { get; private set; }

    /// <summary>
    /// Via e numero civico.
    /// </summary>
    public string Street
    {
        get => _street;
        private set => _street = value;
    }

    /// <summary>
    /// Codice di avvio postale (CAP).
    /// </summary>
    public string? PostalCode { get; private set; }

    /// <summary>
    /// Città.
    /// </summary>
    public string City
    {
        get => _city;
        private set => _city = value;
    }

    /// <summary>
    /// Provincia (sigla, max 5 caratteri).
    /// </summary>
    public string? Province { get; private set; }

    /// <summary>
    /// Paese in formato ISO 3166-1 alfa-2.
    /// </summary>
    public string Country
    {
        get => _country;
        private set => _country = value;
    }

    /// <summary>
    /// Aggiorna i dati dell'indirizzo.
    /// </summary>
    internal void Update(AddressKind kind, string street, string? postalCode, string city, string? province, string country)
    {
        Kind = kind;
        Street = ValidateStreet(street);
        PostalCode = NormalizeOptional(postalCode, 10, "CAP");
        City = ValidateCity(city);
        Province = NormalizeProvince(province);
        Country = ValidateCountry(country);
    }

    private static string ValidateStreet(string street)
    {
        if (string.IsNullOrWhiteSpace(street))
            throw new DomainException("L'indirizzo (via e numero civico) è obbligatorio.");

        var trimmed = street.Trim();
        if (trimmed.Length > 200)
            throw new DomainException("L'indirizzo non può superare 200 caratteri.");

        return trimmed;
    }

    private static string ValidateCity(string city)
    {
        if (string.IsNullOrWhiteSpace(city))
            throw new DomainException("La città è obbligatoria.");

        var trimmed = city.Trim();
        if (trimmed.Length > 100)
            throw new DomainException("La città non può superare 100 caratteri.");

        return trimmed;
    }

    private static string? NormalizeProvince(string? province)
    {
        if (string.IsNullOrWhiteSpace(province))
            return null;

        var trimmed = province.Trim().ToUpperInvariant();
        if (trimmed.Length > 5)
            throw new DomainException("La provincia non può superare 5 caratteri.");

        return trimmed;
    }

    private static string ValidateCountry(string country)
    {
        if (string.IsNullOrWhiteSpace(country))
            throw new DomainException("Il paese è obbligatorio.");

        var trimmed = country.Trim().ToUpperInvariant();
        if (trimmed.Length != 2)
            throw new DomainException("Il paese deve essere un codice ISO 3166-1 alfa-2 di 2 lettere.");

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
