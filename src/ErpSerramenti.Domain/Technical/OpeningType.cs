using System.Text.Json;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Tipologia: telaio con le sue zone e aperture, abbinata ai listini.
/// </summary>
public class OpeningType : Entity
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null
    };

    private string _layoutJson = string.Empty;

    /// <summary>Codice univoco della tipologia (max 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome descrittivo della tipologia (max 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Categoria della tipologia.</summary>
    public OpeningCategory Category { get; private set; }

    /// <summary>Larghezza minima in millimetri.</summary>
    public int MinWidthMm { get; private set; }

    /// <summary>Larghezza massima in millimetri.</summary>
    public int MaxWidthMm { get; private set; }

    /// <summary>Altezza minima in millimetri.</summary>
    public int MinHeightMm { get; private set; }

    /// <summary>Altezza massima in millimetri.</summary>
    public int MaxHeightMm { get; private set; }

    /// <summary>Identificativo del vetro proposto di default.</summary>
    public int? DefaultGlassId { get; private set; }

    /// <summary>Indica se la tipologia è attiva.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Layout del telaio (deserializzato da JSON).</summary>
    public FrameZone Layout
    {
        get
        {
            if (string.IsNullOrEmpty(_layoutJson))
                return FrameZone.Leaf();
            return JsonSerializer.Deserialize<FrameZone>(_layoutJson, _jsonOptions) ?? FrameZone.Leaf();
        }
    }

    /// <summary>Numero totale di ante nel layout.</summary>
    public int SashCount => Layout.CountSashes();

    /// <summary>Costruttore privato per EF Core.</summary>
    private OpeningType() { }

    /// <summary>
    /// Crea una nuova tipologia.
    /// </summary>
    /// <param name="code">Codice univoco (max 20 caratteri).</param>
    /// <param name="name">Nome descrittivo (max 100 caratteri).</param>
    /// <param name="category">Categoria della tipologia.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public OpeningType(string code, string name, OpeningCategory category)
    {
        Update(code, name, category);
        IsActive = true;
        _layoutJson = string.Empty;
        MinWidthMm = 300;
        MaxWidthMm = 6000;
        MinHeightMm = 300;
        MaxHeightMm = 6000;
    }

    /// <summary>
    /// Aggiorna i dati della tipologia.
    /// </summary>
    /// <param name="code">Codice univoco (max 20 caratteri).</param>
    /// <param name="name">Nome descrittivo (max 100 caratteri).</param>
    /// <param name="category">Categoria della tipologia.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public void Update(string code, string name, OpeningCategory category)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice è obbligatorio.");
        if (code.Trim().Length > 20)
            throw new DomainException("Il codice non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome è obbligatorio.");
        if (name.Trim().Length > 100)
            throw new DomainException("Il nome non può superare 100 caratteri.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Category = category;
    }

    /// <summary>
    /// Imposta i limiti dimensionali della tipologia.
    /// </summary>
    /// <param name="minWidth">Larghezza minima in mm.</param>
    /// <param name="maxWidth">Larghezza massima in mm.</param>
    /// <param name="minHeight">Altezza minima in mm.</param>
    /// <param name="maxHeight">Altezza massima in mm.</param>
    /// <exception cref="DomainException">Se i limiti non sono validi.</exception>
    public void SetLimits(int minWidth, int maxWidth, int minHeight, int maxHeight)
    {
        if (minWidth <= 0)
            throw new DomainException("La larghezza minima deve essere maggiore di zero.");
        if (maxWidth < minWidth)
            throw new DomainException("La larghezza massima deve essere almeno uguale alla larghezza minima.");
        if (minHeight <= 0)
            throw new DomainException("L'altezza minima deve essere maggiore di zero.");
        if (maxHeight < minHeight)
            throw new DomainException("L'altezza massima deve essere almeno uguale all'altezza minima.");

        MinWidthMm = minWidth;
        MaxWidthMm = maxWidth;
        MinHeightMm = minHeight;
        MaxHeightMm = maxHeight;
    }

    /// <summary>
    /// Imposta il vetro proposto di default.
    /// </summary>
    /// <param name="glassId">Identificativo del vetro (null per nessuno).</param>
    public void SetDefaultGlass(int? glassId)
    {
        DefaultGlassId = glassId;
    }

    /// <summary>
    /// Imposta il layout del telaio.
    /// </summary>
    /// <param name="layout">Il nuovo layout.</param>
    /// <exception cref="ArgumentNullException">Se il layout è null.</exception>
    /// <exception cref="DomainException">Se il layout non è valido.</exception>
    public void SetLayout(FrameZone layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        layout.Validate();
        _layoutJson = JsonSerializer.Serialize(layout.Clone(), _jsonOptions);
    }

    /// <summary>
    /// Verifica se la tipologia accetta le dimensioni specificate.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <returns>True se le dimensioni sono accettabili.</returns>
    public bool AcceptsSize(int widthMm, int heightMm)
    {
        return widthMm >= MinWidthMm && widthMm <= MaxWidthMm
            && heightMm >= MinHeightMm && heightMm <= MaxHeightMm;
    }

    /// <summary>
    /// Attiva la tipologia.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva la tipologia.
    /// </summary>
    public void Deactivate() => IsActive = false;
}
