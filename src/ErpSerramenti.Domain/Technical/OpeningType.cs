using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Tipo di apertura del catalogo tecnico (es. "Anta battente DX 2 ante").
/// Definisce dimensioni ammissibili, numero di ante e layout disponibili.
/// </summary>
public class OpeningType : Entity
{
    private readonly List<OpeningLayout> _layouts = [];

    /// <summary>
    /// Codice univoco del tipo di apertura (max 20 caratteri).
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Descrizione del tipo di apertura (max 100 caratteri).
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Tipologia di apertura.
    /// </summary>
    public OpeningKind Kind { get; private set; }

    /// <summary>
    /// Numero di ante (0 solo per aperture fisse, altrimenti 1-6).
    /// </summary>
    public int SashCount { get; private set; }

    /// <summary>
    /// Larghezza minima ammessa in millimetri.
    /// </summary>
    public int MinWidthMm { get; private set; }

    /// <summary>
    /// Larghezza massima ammessa in millimetri.
    /// </summary>
    public int MaxWidthMm { get; private set; }

    /// <summary>
    /// Altezza minima ammessa in millimetri.
    /// </summary>
    public int MinHeightMm { get; private set; }

    /// <summary>
    /// Altezza massima ammessa in millimetri.
    /// </summary>
    public int MaxHeightMm { get; private set; }

    /// <summary>
    /// Indica se il tipo è attivo nel catalogo.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Layout di apertura disponibili per questo tipo.
    /// </summary>
    public IReadOnlyList<OpeningLayout> Layouts => _layouts.AsReadOnly();

    /// <summary>
    /// Costruttore per EF Core.
    /// </summary>
    private OpeningType() { }

    /// <summary>
    /// Crea un nuovo tipo di apertura con i parametri specificati.
    /// </summary>
    /// <param name="code">Codice univoco (max 20 caratteri).</param>
    /// <param name="name">Descrizione (max 100 caratteri).</param>
    /// <param name="kind">Tipologia di apertura.</param>
    /// <param name="sashCount">Numero di ante (0 solo se fisso, altrimenti 1-6).</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public OpeningType(string code, string name, OpeningKind kind, int sashCount)
    {
        Update(code, name, kind, sashCount);
    }

    /// <summary>
    /// Aggiorna i dati anagrafici del tipo di apertura.
    /// </summary>
    /// <param name="code">Nuovo codice univoco (max 20 caratteri).</param>
    /// <param name="name">Nuova descrizione (max 100 caratteri).</param>
    /// <param name="kind">Nuova tipologia di apertura.</param>
    /// <param name="sashCount">Nuovo numero di ante.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public void Update(string code, string name, OpeningKind kind, int sashCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedCode = code.Trim().ToUpperInvariant();
        var trimmedName = name.Trim();

        if (trimmedCode.Length > 20)
            throw new DomainException("Il codice non può superare 20 caratteri.");

        if (trimmedName.Length > 100)
            throw new DomainException("Il nome non può superare 100 caratteri.");

        if (sashCount == 0 && kind != OpeningKind.Fixed)
            throw new DomainException("Il numero di ante deve essere almeno 1 per questo tipo di apertura.");

        if (sashCount < 0 || sashCount > 6)
            throw new DomainException("Il numero di ante deve essere compreso tra 0 e 6.");

        Code = trimmedCode;
        Name = trimmedName;
        Kind = kind;
        SashCount = sashCount;
    }

    /// <summary>
    /// Imposta i limiti dimensionali del tipo di apertura.
    /// </summary>
    /// <param name="minWidthMm">Larghezza minima in mm (deve essere &gt; 0).</param>
    /// <param name="maxWidthMm">Larghezza massima in mm (deve essere &ge; minima).</param>
    /// <param name="minHeightMm">Altezza minima in mm (deve essere &gt; 0).</param>
    /// <param name="maxHeightMm">Altezza massima in mm (deve essere &ge; minima).</param>
    /// <exception cref="DomainException">Se i limiti non sono validi.</exception>
    public void SetLimits(int minWidthMm, int maxWidthMm, int minHeightMm, int maxHeightMm)
    {
        if (minWidthMm <= 0)
            throw new DomainException("La larghezza minima deve essere maggiore di zero.");

        if (maxWidthMm < minWidthMm)
            throw new DomainException("La larghezza massima deve essere almeno uguale alla larghezza minima.");

        if (minHeightMm <= 0)
            throw new DomainException("L'altezza minima deve essere maggiore di zero.");

        if (maxHeightMm < minHeightMm)
            throw new DomainException("L'altezza massima deve essere almeno uguale all'altezza minima.");

        MinWidthMm = minWidthMm;
        MaxWidthMm = maxWidthMm;
        MinHeightMm = minHeightMm;
        MaxHeightMm = maxHeightMm;
    }

    /// <summary>
    /// Aggiunge un nuovo layout di apertura al tipo.
    /// </summary>
    /// <param name="code">Codice del layout (max 20 caratteri).</param>
    /// <param name="name">Descrizione del layout (max 100 caratteri).</param>
    /// <param name="mainSashSide">Lato dell'anta principale.</param>
    /// <param name="withHandle">Indica se il layout prevede maniglia.</param>
    /// <returns>Il layout creato.</returns>
    /// <exception cref="DomainException">Se il codice è duplicato o non valido.</exception>
    public OpeningLayout AddLayout(string code, string name, HandSide mainSashSide, bool withHandle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedCode = code.Trim().ToUpperInvariant();
        var trimmedName = name.Trim();

        if (trimmedCode.Length > 20)
            throw new DomainException("Il codice del layout non può superare 20 caratteri.");

        if (trimmedName.Length > 100)
            throw new DomainException("Il nome del layout non può superare 100 caratteri.");

        if (_layouts.Any(l => l.Code == trimmedCode))
            throw new DomainException($"Il layout con codice '{trimmedCode}' esiste già in questo tipo di apertura.");

        var layout = new OpeningLayout(this, trimmedCode, trimmedName, mainSashSide, withHandle);
        _layouts.Add(layout);
        return layout;
    }

    /// <summary>
    /// Rimuove un layout dal tipo.
    /// </summary>
    /// <param name="layoutId">Identificatore del layout da rimuovere.</param>
    /// <exception cref="DomainException">Se il layout non esiste.</exception>
    public void RemoveLayout(int layoutId)
    {
        var layout = _layouts.FirstOrDefault(l => l.Id == layoutId)
            ?? throw new DomainException("Layout non trovato.");

        _layouts.Remove(layout);
    }

    /// <summary>
    /// Verifica se il tipo accetta le dimensioni specificate.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <returns>true se le dimensioni sono nei limiti.</returns>
    public bool AcceptsSize(int widthMm, int heightMm)
    {
        return widthMm >= MinWidthMm && widthMm <= MaxWidthMm
            && heightMm >= MinHeightMm && heightMm <= MaxHeightMm;
    }

    /// <summary>
    /// Attiva il tipo di apertura nel catalogo.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il tipo di apertura nel catalogo.
    /// </summary>
    public void Deactivate() => IsActive = false;
}
