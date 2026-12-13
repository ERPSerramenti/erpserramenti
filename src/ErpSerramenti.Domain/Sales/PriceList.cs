using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Listino di vendita: aggregato principale con tabelle di prezzi e supplementi.
/// </summary>
public partial class PriceList : Entity
{
    private readonly List<PriceTable> _tables = [];
    private readonly List<Surcharge> _surcharges = [];

    /// <summary>Codice del listino (massimo 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome del listino (massimo 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Data di validità dal.</summary>
    public DateOnly ValidFrom { get; private set; }

    /// <summary>Note libere (opzionale).</summary>
    public string? Notes { get; private set; }

    /// <summary>Indica se il listino è attivo.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Collezioni delle tabelle di prezzi.</summary>
    public IReadOnlyList<PriceTable> Tables => _tables.AsReadOnly();

    /// <summary>Collezione dei supplementi.</summary>
    public IReadOnlyList<Surcharge> Surcharges => _surcharges.AsReadOnly();

    /// <summary>Costruttore privato per EF Core.</summary>
    private PriceList() { }

    /// <summary>
    /// Crea un nuovo listino di vendita.
    /// </summary>
    /// <param name="code">Codice del listino.</param>
    /// <param name="name">Nome del listino.</param>
    /// <param name="validFrom">Data di validità dal.</param>
    /// <exception cref="DomainException">Se il codice o il nome non sono validi.</exception>
    public PriceList(string code, string name, DateOnly validFrom)
    {
        Update(code, name, validFrom, null);
    }

    /// <summary>
    /// Aggiorna i dati del listino.
    /// </summary>
    /// <param name="code">Codice del listino (massimo 20 caratteri).</param>
    /// <param name="name">Nome del listino (massimo 100 caratteri).</param>
    /// <param name="validFrom">Data di validità dal.</param>
    /// <param name="notes">Note libere (opzionale).</param>
    /// <exception cref="DomainException">Se il codice o il nome non sono validi.</exception>
    public void Update(string code, string name, DateOnly validFrom, string? notes)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice del listino è obbligatorio.");
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 20)
            throw new DomainException("Il codice del listino non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome del listino è obbligatorio.");
        name = name.Trim();
        if (name.Length > 100)
            throw new DomainException("Il nome del listino non può superare 100 caratteri.");
        Code = code;
        Name = name;
        ValidFrom = validFrom;
        Notes = notes?.Trim();
    }

    /// <summary>
    /// Attiva il listino.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il listino.
    /// </summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Aggiunge una tabella di prezzi al listino.
    /// </summary>
    /// <param name="openingTypeId">Identificatore della tipologia di apertura.</param>
    /// <param name="systemId">Identificatore del sistema (opzionale).</param>
    /// <param name="mode">Modalità di calcolo.</param>
    /// <returns>La tabella di prezzi creata.</returns>
    /// <exception cref="DomainException">Se esiste già una tabella con la stessa tipologia e sistema.</exception>
    public PriceTable AddTable(int openingTypeId, int? systemId, PriceTableMode mode)
    {
        var existing = _tables.FirstOrDefault(t =>
            t.OpeningTypeId == openingTypeId && t.SystemId == systemId);
        if (existing is not null)
            throw new DomainException("Esiste già una tabella con questa tipologia e sistema.");

        var table = new PriceTable(Id, openingTypeId, systemId, mode);
        _tables.Add(table);
        return table;
    }

    /// <summary>
    /// Corregge tipologia e sistema di una tabella senza perdere i prezzi.
    /// </summary>
    public void ReassignTable(int tableId, int openingTypeId, int? systemId)
    {
        var table = _tables.FirstOrDefault(t => t.Id == tableId)
            ?? throw new DomainException("Tabella di prezzi non trovata nel listino.");

        var duplicate = _tables.FirstOrDefault(t =>
            t.Id != tableId && t.OpeningTypeId == openingTypeId && t.SystemId == systemId);

        if (duplicate is not null)
            throw new DomainException("Esiste già una tabella con questa tipologia e sistema: modifica o rimuovi quella.");

        table.Reassign(openingTypeId, systemId);
    }

    /// <summary>
    /// Rimuove una tabella di prezzi dal listino.
    /// </summary>
    /// <param name="tableId">Identificatore della tabella da rimuovere.</param>
    /// <exception cref="DomainException">Se la tabella non esiste nel listino.</exception>
    public void RemoveTable(int tableId)
    {
        var table = _tables.FirstOrDefault(t => t.Id == tableId)
            ?? throw new DomainException("Tabella di prezzi non trovata nel listino.");
        _tables.Remove(table);
    }

    /// <summary>
    /// Cerca una tabella di prezzi per tipologia e sistema.
    /// Prima cerca quella con SystemId corrispondente, poi quella con SystemId null.
    /// </summary>
    /// <param name="openingTypeId">Identificatore della tipologia di apertura.</param>
    /// <param name="systemId">Identificatore del sistema.</param>
    /// <returns>La tabella trovata, oppure null.</returns>
    public PriceTable? FindTable(int openingTypeId, int systemId)
    {
        return _tables.FirstOrDefault(t =>
                   t.OpeningTypeId == openingTypeId && t.SystemId == systemId)
               ?? _tables.FirstOrDefault(t =>
                   t.OpeningTypeId == openingTypeId && t.SystemId == null);
    }

    /// <summary>
    /// Imposta o aggiorna un supplemento nel listino.
    /// </summary>
    /// <param name="kind">Tipologia del supplemento.</param>
    /// <param name="itemId">Identificatore dell'elemento.</param>
    /// <param name="mode">Modalità di calcolo.</param>
    /// <param name="amount">Importo del supplemento.</param>
    /// <returns>La supplemento aggiornato o creato.</returns>
    public Surcharge SetSurcharge(SurchargeKind kind, int itemId, SurchargeMode mode, decimal amount)
    {
        var existing = _surcharges.FirstOrDefault(s => s.Kind == kind && s.ItemId == itemId);
        if (existing is not null)
        {
            existing.Update(Id, kind, itemId, mode, amount);
            return existing;
        }

        var surcharge = new Surcharge(Id, kind, itemId, mode, amount);
        _surcharges.Add(surcharge);
        return surcharge;
    }

    /// <summary>
    /// Rimuove un supplemento dal listino.
    /// </summary>
    /// <param name="kind">Tipologia del supplemento.</param>
    /// <param name="itemId">Identificatore dell'elemento.</param>
    /// <exception cref="DomainException">Se il supplemento non esiste nel listino.</exception>
    public void RemoveSurcharge(SurchargeKind kind, int itemId)
    {
        var surcharge = _surcharges.FirstOrDefault(s => s.Kind == kind && s.ItemId == itemId)
            ?? throw new DomainException("Supplemento non trovato nel listino.");
        _surcharges.Remove(surcharge);
    }

    /// <summary>
    /// Cerca un supplemento per tipologia e identificatore elemento.
    /// </summary>
    /// <param name="kind">Tipologia del supplemento.</param>
    /// <param name="itemId">Identificatore dell'elemento.</param>
    /// <returns>Il supplemento trovato, oppure null.</returns>
    public Surcharge? FindSurcharge(SurchargeKind kind, int itemId)
    {
        return _surcharges.FirstOrDefault(s => s.Kind == kind && s.ItemId == itemId);
    }
}
