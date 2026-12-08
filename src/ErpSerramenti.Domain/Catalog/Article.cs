using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Catalog;

/// <summary>
/// Articolo di catalogo (ferramenta, guarnizione, accessorio, materiale di consumo, servizio).
/// </summary>
public class Article : Entity
{
    private string _code = null!;
    private string _description = null!;
    private int? _supplierId;
    private string? _supplierCode;

    /// <summary>Costruttore vuoto per EF Core.</summary>
    private Article() { }

    /// <summary>
    /// Crea un nuovo articolo.
    /// </summary>
    /// <param name="code">Codice articolo (obbligatorio, max 30).</param>
    /// <param name="description">Descrizione (obbligatoria, max 200).</param>
    /// <param name="category">Categoria dell'articolo.</param>
    /// <param name="unit">Unità di misura e di costo.</param>
    /// <exception cref="DomainException">Se i dati non sono validi.</exception>
    public Article(string code, string description, ArticleCategory category, CostUnit unit)
    {
        Code = code;
        Description = description;
        Category = category;
        Unit = unit;
        IsActive = true;
    }

    /// <summary>Codice articolo (obbligatorio, max 30).</summary>
    public string Code
    {
        get => _code;
        private set => _code = value;
    }

    /// <summary>Descrizione (obbligatoria, max 200).</summary>
    public string Description
    {
        get => _description;
        private set => _description = value;
    }

    /// <summary>Categoria dell'articolo.</summary>
    public ArticleCategory Category { get; private set; }

    /// <summary>Unità di misura e di costo.</summary>
    public CostUnit Unit { get; private set; }

    /// <summary>Identificativo del soggetto fornitore.</summary>
    public int? SupplierId
    {
        get => _supplierId;
        private set => _supplierId = value;
    }

    /// <summary>Codice fornitore (max 50).</summary>
    public string? SupplierCode
    {
        get => _supplierCode;
        private set => _supplierCode = value;
    }

    /// <summary>Indica se l'articolo è attivo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Aggiorna i dati principali dell'articolo.
    /// </summary>
    /// <param name="code">Nuovo codice articolo.</param>
    /// <param name="description">Nuova descrizione.</param>
    /// <param name="category">Nuova categoria.</param>
    /// <param name="unit">Nuova unità di misura e costo.</param>
    /// <exception cref="DomainException">Se i dati non sono validi.</exception>
    public void Update(string code, string description, ArticleCategory category, CostUnit unit)
    {
        Code = code;
        Description = description;
        Category = category;
        Unit = unit;
    }

    /// <summary>
    /// Imposta il fornitore dell'articolo.
    /// </summary>
    /// <param name="supplierId">Identificativo del fornitore (opzionale).</param>
    /// <param name="supplierCode">Codice fornitore (opzionale, max 50).</param>
    /// <exception cref="DomainException">Se il codice fornitore supera 50 caratteri.</exception>
    public void SetSupplier(int? supplierId, string? supplierCode)
    {
        if (supplierCode is not null)
        {
            supplierCode = supplierCode.Trim();
            if (supplierCode.Length == 0)
            {
                supplierCode = null;
            }
            else if (supplierCode.Length > 50)
            {
                throw new DomainException("Il codice fornitore non può superare 50 caratteri.");
            }
        }

        SupplierId = supplierId;
        SupplierCode = supplierCode;
    }

    /// <summary>
    /// Attiva l'articolo.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva l'articolo.
    /// </summary>
    public void Deactivate() => IsActive = false;

    private static string ValidateCode(string? code)
    {
        if (code is null)
        {
            throw new DomainException("Il codice articolo è obbligatorio.");
        }

        code = code.Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            throw new DomainException("Il codice articolo è obbligatorio.");
        }

        if (code.Length > 30)
        {
            throw new DomainException("Il codice articolo non può superare 30 caratteri.");
        }

        return code;
    }

    private static string ValidateDescription(string? description)
    {
        if (description is null)
        {
            throw new DomainException("La descrizione articolo è obbligatoria.");
        }

        description = description.Trim();
        if (description.Length == 0)
        {
            throw new DomainException("La descrizione articolo è obbligatoria.");
        }

        if (description.Length > 200)
        {
            throw new DomainException("La descrizione articolo non può superare 200 caratteri.");
        }

        return description;
    }
}
