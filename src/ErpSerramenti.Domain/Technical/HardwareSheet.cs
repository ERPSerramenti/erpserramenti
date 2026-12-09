using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Scheda di ferramenta: raccoglie gli articoli importati da un servizio esterno per un tipo di apertura e un sistema di profili.
/// </summary>
public class HardwareSheet : Entity
{
    private readonly List<HardwareSheetItem> _items = [];

    /// <summary>Codice della scheda (massimo 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome della scheda (massimo 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Identificatore del sistema di profili; null = tutti i sistemi.</summary>
    public int? SystemId { get; private set; }

    /// <summary>Indica se la scheda è attiva.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Modalità di connessione al servizio esterno.</summary>
    public HardwareConnectionKind ConnectionKind { get; private set; } = HardwareConnectionKind.CsvFile;

    /// <summary>Nome del fornitore o servizio (massimo 100 caratteri).</summary>
    public string? ProviderName { get; private set; }

    /// <summary>Indirizzo del servizio o percorso (massimo 300 caratteri).</summary>
    public string? Address { get; private set; }

    /// <summary>Codice della scheda presso il fornitore (massimo 50 caratteri).</summary>
    public string? ExternalCode { get; private set; }

    /// <summary>Chiave di accesso (massimo 200 caratteri).</summary>
    public string? AccessKey { get; private set; }

    /// <summary>Nome dell'ultimo file importato (massimo 260 caratteri).</summary>
    public string? LastImportFileName { get; private set; }

    /// <summary>Data e ora UTC dell'ultima importazione.</summary>
    public DateTime? LastImportedAtUtc { get; private set; }

    /// <summary>Articoli della scheda.</summary>
    public IReadOnlyCollection<HardwareSheetItem> Items => _items.AsReadOnly();

    /// <summary>Costruttore privato per EF Core.</summary>
    private HardwareSheet() { }

    /// <summary>
    /// Crea una nuova scheda di ferramenta.
    /// </summary>
    /// <param name="code">Codice della scheda.</param>
    /// <param name="name">Nome della scheda.</param>
    /// <param name="systemId">Identificatore del sistema di profili (opzionale).</param>
    /// <exception cref="DomainException">Se il codice o il nome non sono validi.</exception>
    public HardwareSheet(string code, string name, int? systemId)
    {
        Update(code, name, systemId);
    }

    /// <summary>
    /// Aggiorna i dati della scheda.
    /// </summary>
    /// <param name="code">Codice della scheda (massimo 20 caratteri).</param>
    /// <param name="name">Nome della scheda (massimo 100 caratteri).</param>
    /// <param name="systemId">Identificatore del sistema di profili (opzionale).</param>
    /// <exception cref="DomainException">Se il codice o il nome non sono validi.</exception>
    public void Update(string code, string name, int? systemId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice della scheda è obbligatorio.");
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 20)
            throw new DomainException("Il codice della scheda non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome della scheda è obbligatorio.");
        name = name.Trim();
        if (name.Length > 100)
            throw new DomainException("Il nome della scheda non può superare 100 caratteri.");
        Code = code;
        Name = name;
        SystemId = systemId;
    }

    /// <summary>
    /// Imposta la connessione al servizio esterno.
    /// </summary>
    /// <param name="kind">Modalità di connessione.</param>
    /// <param name="providerName">Nome del fornitore (opzionale, max 100).</param>
    /// <param name="address">Indirizzo del servizio (opzionale, max 300).</param>
    /// <param name="externalCode">Codice scheda presso il fornitore (opzionale, max 50).</param>
    /// <param name="accessKey">Chiave di accesso (opzionale, max 200).</param>
    /// <exception cref="DomainException">Se un valore supera la lunghezza massima.</exception>
    public void SetConnection(HardwareConnectionKind kind, string? providerName, string? address,
        string? externalCode, string? accessKey)
    {
        providerName = providerName?.Trim();
        if (string.IsNullOrEmpty(providerName))
            providerName = null;
        else if (providerName.Length > 100)
            throw new DomainException("Il nome del fornitore non può superare 100 caratteri.");

        address = address?.Trim();
        if (string.IsNullOrEmpty(address))
            address = null;
        else if (address.Length > 300)
            throw new DomainException("L'indirizzo del servizio non può superare 300 caratteri.");

        externalCode = externalCode?.Trim();
        if (string.IsNullOrEmpty(externalCode))
            externalCode = null;
        else if (externalCode.Length > 50)
            throw new DomainException("Il codice scheda fornitore non può superare 50 caratteri.");

        accessKey = accessKey?.Trim();
        if (string.IsNullOrEmpty(accessKey))
            accessKey = null;
        else if (accessKey.Length > 200)
            throw new DomainException("La chiave di accesso non può superare 200 caratteri.");

        ConnectionKind = kind;
        ProviderName = providerName;
        Address = address;
        ExternalCode = externalCode;
        AccessKey = accessKey;
    }

    /// <summary>
    /// Sostituisce gli articoli della scheda con i nuovi forniti.
    /// </summary>
    /// <param name="items">Nuovi articoli.</param>
    /// <param name="fileName">Nome del file importato (opzionale, max 260).</param>
    /// <param name="importedAtUtc">Data e ora UTC dell'importazione.</param>
    /// <exception cref="DomainException">Se il nome del file supera 260 caratteri.</exception>
    public void ReplaceItems(IEnumerable<HardwareSheetItem> items, string? fileName, DateTime importedAtUtc)
    {
        _items.Clear();
        _items.AddRange(items);

        fileName = fileName?.Trim();
        if (string.IsNullOrEmpty(fileName))
            fileName = null;
        else if (fileName.Length > 260)
            throw new DomainException("Il nome del file non può superare 260 caratteri.");

        LastImportFileName = fileName;
        LastImportedAtUtc = importedAtUtc;
    }

    /// <summary>
    /// Restituisce gli articoli per una tipologia di apertura, ordinati per sequenza.
    /// </summary>
    /// <param name="openingTypeId">Identificatore della tipologia di apertura.</param>
    /// <returns>Lista ordinata per sequenza.</returns>
    public IReadOnlyList<HardwareSheetItem> ItemsFor(int openingTypeId)
    {
        return _items
            .Where(i => i.OpeningTypeId == openingTypeId)
            .OrderBy(i => i.Sequence)
            .ToList();
    }

    /// <summary>
    /// Verifica se la scheda contiene articoli per la tipologia di apertura indicata.
    /// </summary>
    /// <param name="openingTypeId">Identificatore della tipologia di apertura.</param>
    /// <returns>true se presente almeno un articolo.</returns>
    public bool Covers(int openingTypeId) => _items.Any(i => i.OpeningTypeId == openingTypeId);

    /// <summary>
    /// Attiva la scheda.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva la scheda.
    /// </summary>
    public void Deactivate() => IsActive = false;
}
