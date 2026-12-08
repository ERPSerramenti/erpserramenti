using ErpSerramenti.Domain.Common;
namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Accessorio per serramenti con modalità di calcolo della quantità configurabile.
/// </summary>
public class Accessory : Entity
{
    /// <summary>Codice dell'accessorio (massimo 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome dell'accessorio (massimo 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Categoria dell'accessorio.</summary>
    public AccessoryCategory Category { get; private set; }

    /// <summary>Modalità di calcolo della quantità.</summary>
    public QuantityMode QuantityMode { get; private set; }

    /// <summary>Quantità fissa (usata quando QuantityMode è Fixed).</summary>
    public decimal FixedQuantity { get; private set; }

    /// <summary>Identificatore dell'articolo di costo collegato (opzionale).</summary>
    public int? ArticleId { get; private set; }

    /// <summary>Indica se l'accessorio è attivo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Costruttore privato per EF Core.</summary>
    private Accessory() { }

    /// <summary>
    /// Crea un nuovo accessorio.
    /// </summary>
    /// <param name="code">Codice dell'accessorio.</param>
    /// <param name="name">Nome dell'accessorio.</param>
    /// <param name="category">Categoria dell'accessorio.</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public Accessory(string code, string name, AccessoryCategory category)
    {
        Update(code, name, category);
        QuantityMode = QuantityMode.Fixed;
        FixedQuantity = 1m;
        IsActive = true;
    }

    /// <summary>
    /// Aggiorna i dati dell'accessorio.
    /// </summary>
    /// <param name="code">Codice dell'accessorio (massimo 20 caratteri).</param>
    /// <param name="name">Nome dell'accessorio (massimo 100 caratteri).</param>
    /// <param name="category">Categoria dell'accessorio.</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public void Update(string code, string name, AccessoryCategory category)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new Domain.Common.DomainException("Il codice dell'accessorio è obbligatorio.");
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 20)
            throw new Domain.Common.DomainException("Il codice dell'accessorio non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new Domain.Common.DomainException("Il nome dell'accessorio è obbligatorio.");
        name = name.Trim();
        if (name.Length > 100)
            throw new Domain.Common.DomainException("Il nome dell'accessorio non può superare 100 caratteri.");
        Code = code;
        Name = name;
        Category = category;
    }

    /// <summary>
    /// Imposta la modalità di calcolo della quantità.
    /// </summary>
    /// <param name="mode">Modalità di calcolo.</param>
    /// <param name="fixedQuantity">Quantità fissa (richiesta solo se mode è Fixed, deve essere positiva).</param>
    /// <exception cref="Domain.Common.DomainException">Se la modalità è Fixed e la quantità non è positiva.</exception>
    public void SetQuantity(QuantityMode mode, decimal fixedQuantity)
    {
        if (mode == QuantityMode.Fixed && fixedQuantity <= 0)
            throw new Domain.Common.DomainException("La quantità fissa deve essere maggiore di zero.");
        QuantityMode = mode;
        FixedQuantity = fixedQuantity;
    }

    /// <summary>
    /// Imposta l'articolo di costo collegato.
    /// </summary>
    /// <param name="articleId">Identificatore dell'articolo (null per nessuno).</param>
    public void SetArticle(int? articleId)
    {
        ArticleId = articleId;
    }

    /// <summary>
    /// Attiva l'accessorio.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Disattiva l'accessorio.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Calcola la quantità di accessorio in base alle dimensioni del manufatto.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <returns>La quantità calcolata, arrotondata a 4 decimali.</returns>
    public decimal QuantityFor(int widthMm, int heightMm)
    {
        decimal result = QuantityMode switch
        {
            QuantityMode.Fixed => FixedQuantity,
            QuantityMode.PerimeterMeters => 2m * (widthMm + heightMm) / 1000m,
            QuantityMode.WidthMeters => widthMm / 1000m,
            QuantityMode.HeightMeters => heightMm / 1000m,
            QuantityMode.AreaSquareMeters => (decimal)widthMm * heightMm / 1_000_000m,
            _ => throw new Domain.Common.DomainException("Modalità di quantità non riconosciuta.")
        };

        return Math.Round(result, 4, MidpointRounding.AwayFromZero);
    }
}
