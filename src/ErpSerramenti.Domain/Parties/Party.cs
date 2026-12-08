using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Parties;

/// <summary>
/// Rappresenta un soggetto dell'anagrafica: cliente, fornitore e/o produttore di sistemi.
/// </summary>
public class Party : Entity
{
    private string _code = null!;
    private string _name = null!;
    private readonly List<PartyAddress> _addresses = new();
    private readonly List<PartyContact> _contacts = new();

    /// <summary>
    /// Costruttore senza parametri per EF Core.
    /// </summary>
    private Party() { }

    /// <summary>
    /// Crea un nuovo soggetto.
    /// </summary>
    /// <param name="code">Codice univoco (obbligatorio, max 20).</param>
    /// <param name="name">Ragione sociale (obbligatoria, max 200).</param>
    /// <param name="isCustomer">Indica se il soggetto è un cliente.</param>
    /// <param name="isSupplier">Indica se il soggetto è un fornitore.</param>
    /// <param name="isSystemManufacturer">Indica se il soggetto è un produttore di sistemi.</param>
    public Party(string code, string name, bool isCustomer, bool isSupplier, bool isSystemManufacturer)
    {
        Code = ValidateCode(code);
        Name = ValidateName(name);
        SetRoles(isCustomer, isSupplier, isSystemManufacturer);
        IsActive = true;
    }

    /// <summary>
    /// Codice univoco del soggetto.
    /// </summary>
    public string Code
    {
        get => _code;
        private set => _code = value;
    }

    /// <summary>
    /// Ragione sociale del soggetto.
    /// </summary>
    public string Name
    {
        get => _name;
        private set => _name = value;
    }

    /// <summary>
    /// Indica se il soggetto è un cliente.
    /// </summary>
    public bool IsCustomer { get; private set; }

    /// <summary>
    /// Indica se il soggetto è un fornitore.
    /// </summary>
    public bool IsSupplier { get; private set; }

    /// <summary>
    /// Indica se il soggetto è un produttore di sistemi.
    /// </summary>
    public bool IsSystemManufacturer { get; private set; }

    /// <summary>
    /// Numero di partita IVA.
    /// </summary>
    public string? VatNumber { get; private set; }

    /// <summary>
    /// Codice fiscale.
    /// </summary>
    public string? TaxCode { get; private set; }

    /// <summary>
    /// Indirizzo email ordinario.
    /// </summary>
    public string? Email { get; private set; }

    /// <summary>
    /// Indirizzo di posta certificata (PEC).
    /// </summary>
    public string? Pec { get; private set; }

    /// <summary>
    /// Numero di telefono.
    /// </summary>
    public string? Phone { get; private set; }

    /// <summary>
    /// Codice SDI (codice destinatario), esattamente 7 caratteri se presente.
    /// </summary>
    public string? SdiCode { get; private set; }

    /// <summary>
    /// Identificatore della condizione di pagamento associata.
    /// </summary>
    public int? PaymentTermId { get; private set; }

    /// <summary>
    /// Note libere sul soggetto.
    /// </summary>
    public string? Notes { get; private set; }

    /// <summary>
    /// Indica se il soggetto è attivo.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Elenco degli indirizzi del soggetto.
    /// </summary>
    public IReadOnlyList<PartyAddress> Addresses => _addresses;

    /// <summary>
    /// Elenco dei contatti del soggetto.
    /// </summary>
    public IReadOnlyList<PartyContact> Contacts => _contacts;

    /// <summary>
    /// Aggiorna codice e ragione sociale.
    /// </summary>
    public void UpdateIdentity(string code, string name)
    {
        Code = ValidateCode(code);
        Name = ValidateName(name);
    }

    /// <summary>
    /// Imposta i ruoli del soggetto. Almeno uno deve essere true.
    /// </summary>
    public void SetRoles(bool isCustomer, bool isSupplier, bool isSystemManufacturer)
    {
        if (!isCustomer && !isSupplier && !isSystemManufacturer)
            throw new DomainException("Indicare almeno un ruolo: cliente, fornitore o produttore.");

        IsCustomer = isCustomer;
        IsSupplier = isSupplier;
        IsSystemManufacturer = isSystemManufacturer;
    }

    /// <summary>
    /// Aggiorna i dati fiscali del soggetto.
    /// </summary>
    public void UpdateFiscalData(string? vatNumber, string? taxCode, string? sdiCode)
    {
        VatNumber = NormalizeOptional(vatNumber, 20, "La partita IVA");
        TaxCode = NormalizeTaxCode(taxCode);
        SdiCode = NormalizeSdiCode(sdiCode);
    }

    /// <summary>
    /// Aggiorna i dati di contatto del soggetto.
    /// </summary>
    public void UpdateContactData(string? email, string? pec, string? phone)
    {
        Email = NormalizeOptional(email, 200, "L'email");
        Pec = NormalizeOptional(pec, 200, "La PEC");
        Phone = NormalizeOptional(phone, 50, "Il telefono");
    }

    /// <summary>
    /// Imposta la condizione di pagamento associata.
    /// </summary>
    public void SetPaymentTerm(int? id) => PaymentTermId = id;

    /// <summary>
    /// Imposta le note del soggetto.
    /// </summary>
    public void SetNotes(string? notes) => Notes = NormalizeOptional(notes, int.MaxValue, "Le note");

    /// <summary>
    /// Attiva il soggetto.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il soggetto.
    /// </summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Aggiunge un indirizzo al soggetto. È possibile avere al massimo un indirizzo di tipo <see cref="AddressKind.Registered"/>.
    /// </summary>
    public PartyAddress AddAddress(AddressKind kind, string street, string? postalCode, string city, string? province, string country = "IT")
    {
        if (kind == AddressKind.Registered && _addresses.Any(a => a.Kind == AddressKind.Registered))
            throw new DomainException("Il soggetto ha già un indirizzo di sede legale.");

        var address = new PartyAddress(kind, street, postalCode, city, province, country);
        _addresses.Add(address);
        return address;
    }

    /// <summary>
    /// Aggiorna un indirizzo esistente del soggetto.
    /// </summary>
    public void UpdateAddress(int addressId, AddressKind kind, string street, string? postalCode, string city, string? province, string country = "IT")
    {
        var address = _addresses.FirstOrDefault(a => a.Id == addressId)
            ?? throw new DomainException($"Indirizzo con Id {addressId} non trovato.");

        if (kind == AddressKind.Registered && _addresses.Any(a => a.Kind == AddressKind.Registered && a.Id != addressId))
            throw new DomainException("Il soggetto ha già un indirizzo di sede legale.");

        address.Update(kind, street, postalCode, city, province, country);
    }

    /// <summary>
    /// Rimuove un indirizzo dal soggetto.
    /// </summary>
    public void RemoveAddress(int addressId)
    {
        var address = _addresses.FirstOrDefault(a => a.Id == addressId)
            ?? throw new DomainException($"Indirizzo con Id {addressId} non trovato.");

        _addresses.Remove(address);
    }

    /// <summary>
    /// Aggiunge un contatto al soggetto.
    /// </summary>
    public PartyContact AddContact(string name, string? role, string? email, string? phone)
    {
        var contact = new PartyContact(name, role, email, phone);
        _contacts.Add(contact);
        return contact;
    }

    /// <summary>
    /// Aggiorna un contatto esistente del soggetto.
    /// </summary>
    public void UpdateContact(int contactId, string name, string? role, string? email, string? phone)
    {
        var contact = _contacts.FirstOrDefault(c => c.Id == contactId)
            ?? throw new DomainException($"Contatto con Id {contactId} non trovato.");

        contact.Update(name, role, email, phone);
    }

    /// <summary>
    /// Rimuove un contatto dal soggetto.
    /// </summary>
    public void RemoveContact(int contactId)
    {
        var contact = _contacts.FirstOrDefault(c => c.Id == contactId)
            ?? throw new DomainException($"Contatto con Id {contactId} non trovato.");

        _contacts.Remove(contact);
    }

    private static string ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice del soggetto è obbligatorio.");

        var trimmed = code.Trim().ToUpperInvariant();
        if (trimmed.Length > 20)
            throw new DomainException("Il codice del soggetto non può superare 20 caratteri.");

        return trimmed;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("La ragione sociale è obbligatoria.");

        var trimmed = name.Trim();
        if (trimmed.Length > 200)
            throw new DomainException("La ragione sociale non può superare 200 caratteri.");

        return trimmed;
    }

    private static string? NormalizeTaxCode(string? taxCode)
    {
        if (string.IsNullOrWhiteSpace(taxCode))
            return null;

        var trimmed = taxCode.Trim().ToUpperInvariant();
        if (trimmed.Length > 20)
            throw new DomainException("Il codice fiscale non può superare 20 caratteri.");

        return trimmed;
    }

    private static string? NormalizeSdiCode(string? sdiCode)
    {
        if (string.IsNullOrWhiteSpace(sdiCode))
            return null;

        var trimmed = sdiCode.Trim().ToUpperInvariant();
        if (trimmed.Length != 7)
            throw new DomainException("Il codice SDI deve essere di esattamente 7 caratteri.");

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
