using ErpSerramenti.Domain.Common;
namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Kit di ferramenta: raggruppa articoli con quantità e intervalli dimensionali.
/// </summary>
public class Kit : Entity
{
    private readonly List<KitItem> _items = [];

    /// <summary>Codice del kit (massimo 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome del kit (massimo 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Indica se il kit è attivo.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Collezione delle voci del kit.</summary>
    public IReadOnlyCollection<KitItem> Items => _items.AsReadOnly();

    /// <summary>Costruttore privato per EF Core.</summary>
    private Kit() { }

    /// <summary>
    /// Crea un nuovo kit.
    /// </summary>
    /// <param name="code">Codice del kit.</param>
    /// <param name="name">Nome del kit.</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public Kit(string code, string name)
    {
        Update(code, name);
    }

    /// <summary>
    /// Aggiorna i dati del kit.
    /// </summary>
    /// <param name="code">Codice del kit (massimo 20 caratteri).</param>
    /// <param name="name">Nome del kit (massimo 100 caratteri).</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public void Update(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new Domain.Common.DomainException("Il codice del kit è obbligatorio.");
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 20)
            throw new Domain.Common.DomainException("Il codice del kit non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new Domain.Common.DomainException("Il nome del kit è obbligatorio.");
        name = name.Trim();
        if (name.Length > 100)
            throw new Domain.Common.DomainException("Il nome del kit non può superare 100 caratteri.");
        Code = code;
        Name = name;
    }

    /// <summary>
    /// Attiva il kit.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il kit.
    /// </summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Aggiunge una voce al kit.
    /// </summary>
    /// <param name="articleId">Identificatore dell'articolo.</param>
    /// <param name="quantity">Quantità (deve essere positiva).</param>
    /// <param name="range">Intervallo dimensionale di applicabilità.</param>
    /// <returns>La voce di kit creata.</returns>
    /// <exception cref="Domain.Common.DomainException">Se la quantità non è positiva o l'intervallo non è valido.</exception>
    public KitItem AddItem(int articleId, decimal quantity, SizeRange range)
    {
        if (quantity <= 0)
            throw new Domain.Common.DomainException("La quantità deve essere maggiore di zero.");
        range.Validate();
        var item = new KitItem(Id, articleId, quantity, range);
        _items.Add(item);
        return item;
    }

    /// <summary>
    /// Rimuove una voce dal kit.
    /// </summary>
    /// <param name="itemId">Identificatore della voce da rimuovere.</param>
    /// <exception cref="Domain.Common.DomainException">Se la voce non esiste nel kit.</exception>
    public void RemoveItem(int itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new Domain.Common.DomainException("Voce del kit non trovata.");
        _items.Remove(item);
    }

    /// <summary>
    /// Restituisce le voci del kit applicabili alle dimensioni specificate.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <returns>Le voci compatibili con le dimensioni indicate.</returns>
    public IEnumerable<KitItem> ItemsFor(int widthMm, int heightMm)
    {
        return _items.Where(i => i.Range.Contains(widthMm, heightMm));
    }
}
