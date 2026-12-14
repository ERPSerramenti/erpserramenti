using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Prodotto commercializzato (zanzariere, tapparelle, posa, ecc.)
/// acquistato o realizzato dal serramentista e rivenduto senza produzione interna.
/// </summary>
public class TradeProduct : Entity
{
    /// <summary>Costruttore privato vuoto per EF Core.</summary>
    private TradeProduct() { }

    /// <summary>Crea un nuovo prodotto commercializzato.</summary>
    /// <param name="code">Codice univoco del prodotto.</param>
    /// <param name="name">Descrizione del prodotto.</param>
    /// <param name="unit">Unità di misura.</param>
    /// <param name="purchaseCost">Costo d'acquisto.</param>
    /// <param name="salePrice">Prezzo di vendita base.</param>
    public TradeProduct(string code, string name, CostUnit unit, decimal purchaseCost, decimal salePrice)
    {
        Update(code, name, unit, purchaseCost, salePrice);
        IsActive = true;
    }

    /// <summary>Codice univoco del prodotto.</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Descrizione del prodotto.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Unità di misura del prodotto.</summary>
    public CostUnit Unit { get; private set; }

    /// <summary>Costo d'acquisto del prodotto.</summary>
    public decimal PurchaseCost { get; private set; }

    /// <summary>Prezzo di vendita base del prodotto.</summary>
    public decimal SalePrice { get; private set; }

    /// <summary>Note libere sul prodotto.</summary>
    public string? Notes { get; private set; }

    /// <summary>Indica se il prodotto è attivo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Id della categoria di appartenenza (opzionale).</summary>
    public int? CategoryId { get; private set; }

    /// <summary>Categoria di appartenenza (navigazione).</summary>
    public TradeProductCategory? Category { get; private set; }

    /// <summary>Modello della porta (opzionale).</summary>
    public string? Model { get; private set; }

    /// <summary>Finitura o colore della porta (opzionale).</summary>
    public string? Finish { get; private set; }

    /// <summary>Tipo di apertura della porta (opzionale).</summary>
    public DoorOpeningType? OpeningType { get; private set; }

    /// <summary>Fornitore del prodotto (opzionale).</summary>
    public string? Supplier { get; private set; }

    /// <summary>Indica se il prodotto ha dettagli porta compilati.</summary>
    public bool HasDoorDetails => Model is not null || Finish is not null || OpeningType is not null || Supplier is not null;

    /// <summary>
    /// Aggiorna i dati del prodotto commercializzato.
    /// </summary>
    /// <param name="code">Codice univoco del prodotto.</param>
    /// <param name="name">Descrizione del prodotto.</param>
    /// <param name="unit">Unità di misura.</param>
    /// <param name="purchaseCost">Costo d'acquisto.</param>
    /// <param name="salePrice">Prezzo di vendita base.</param>
    public void Update(string code, string name, CostUnit unit, decimal purchaseCost, decimal salePrice)
    {
        Code = ValidateCode(code);
        Name = ValidateName(name);
        Unit = unit;
        PurchaseCost = ValidateNonNegative(purchaseCost, "Il costo d'acquisto");
        SalePrice = ValidateNonNegative(salePrice, "Il prezzo di vendita");
    }

    /// <summary>
    /// Imposta le note del prodotto.
    /// </summary>
    /// <param name="notes">Testo delle note (vuoto o null per rimuovere).</param>
    public void SetNotes(string? notes)
    {
        Notes = ValidateNotes(notes);
    }

    /// <summary>
    /// Attiva il prodotto commercializzato.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Disattiva il prodotto commercializzato.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Imposta la categoria del prodotto.
    /// </summary>
    /// <param name="categoryId">Id della categoria (null per rimuovere).</param>
    public void SetCategory(int? categoryId)
    {
        if (categoryId.HasValue && categoryId.Value <= 0)
            throw new DomainException("L'Id della categoria deve essere maggiore di zero.");

        CategoryId = categoryId;
    }

    /// <summary>
    /// Imposta i dettagli della porta interna.
    /// </summary>
    /// <param name="model">Modello della porta.</param>
    /// <param name="finish">Finitura o colore.</param>
    /// <param name="openingType">Tipo di apertura.</param>
    /// <param name="supplier">Fornitore.</param>
    public void SetDoorDetails(string? model, string? finish, DoorOpeningType? openingType, string? supplier)
    {
        Model = OptionalText(model, 100, "Il modello");
        Finish = OptionalText(finish, 100, "La finitura");
        OpeningType = openingType;
        Supplier = OptionalText(supplier, 100, "Il fornitore");
    }

    /// <summary>
    /// Restituisce il prezzo di vendita per il prodotto nel listino indicato,
    /// oppure il prezzo base se il listino non ha un prezzo specifico.
    /// </summary>
    /// <param name="priceList">Listino di riferimento (opzionale).</param>
    /// <returns>Il prezzo di vendita.</returns>
    public decimal PriceFor(PriceList? priceList)
    {
        if (priceList is null)
            return SalePrice;

        var productPrice = priceList.FindProductPrice(Id);
        return productPrice?.Price ?? SalePrice;
    }

    private static string ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice del prodotto è obbligatorio.");

        var trimmed = code.Trim().ToUpperInvariant();
        if (trimmed.Length > 30)
            throw new DomainException("Il codice del prodotto non può superare 30 caratteri.");

        return trimmed;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome del prodotto è obbligatorio.");

        var trimmed = name.Trim();
        if (trimmed.Length > 200)
            throw new DomainException("Il nome del prodotto non può superare 200 caratteri.");

        return trimmed;
    }

    private static decimal ValidateNonNegative(decimal value, string fieldName)
    {
        if (value < 0)
            throw new DomainException($"{fieldName} non può essere negativo.");

        return value;
    }

    private static string? ValidateNotes(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
            return null;

        var trimmed = notes.Trim();
        if (trimmed.Length > 500)
            throw new DomainException("Le note non possono superare 500 caratteri.");

        return trimmed;
    }

    private static string? OptionalText(string? value, int max, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > max)
            throw new DomainException($"{fieldName} non può superare {max} caratteri.");

        return trimmed;
    }
}
