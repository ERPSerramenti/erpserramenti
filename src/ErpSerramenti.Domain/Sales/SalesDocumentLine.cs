using System.Text.Json;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Riga di un documento di vendita.
/// </summary>
public class SalesDocumentLine : Entity
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.General);

    private string? _configurationJson;

    /// <summary>Identificatore del documento di appartenenza.</summary>
    public int DocumentId { get; private set; }

    /// <summary>Progressivo della riga.</summary>
    public int Sequence { get; private set; }

    /// <summary>Descrizione della riga (obbligatoria, max 500 caratteri).</summary>
    public string Description { get; private set; } = null!;

    /// <summary>Quantità (deve essere > 0).</summary>
    public int Quantity { get; private set; }

    /// <summary>Prezzo unitario di listino (>= 0).</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Costo unitario (>= 0).</summary>
    public decimal UnitCost { get; private set; }

    /// <summary>Sconto percentuale sulla riga (0..100).</summary>
    public decimal DiscountPercent { get; private set; }

    /// <summary>
    /// Prodotto commercializzato da cui nasce la riga, null se riga libera senza prodotto o posizione configurata.
    /// </summary>
    public int? TradeProductId { get; private set; }

    /// <summary>
    /// Imposta il prodotto commercializzato collegato alla riga.
    /// </summary>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato, o null per scollegare.</param>
    internal void SetTradeProduct(int? tradeProductId)
    {
        if (tradeProductId is <= 0)
            throw new DomainException("Il prodotto indicato non è valido.");

        TradeProductId = tradeProductId;
    }

    /// <summary>Configurazione della posizione (null se riga libera).</summary>
    public PositionConfiguration? Configuration
    {
        get
        {
            if (_configurationJson is null)
                return null;
            return JsonSerializer.Deserialize<PositionConfiguration>(_configurationJson, _jsonOptions);
        }
    }

    /// <summary>Prezzo unitario netto al netto dello sconto.</summary>
    public decimal NetUnitPrice =>
        Math.Round(UnitPrice * (1 - DiscountPercent / 100m), 2, MidpointRounding.AwayFromZero);

    /// <summary>Totale riga al netto dello sconto.</summary>
    public decimal LineTotal => NetUnitPrice * Quantity;

    /// <summary>Totale costo della riga.</summary>
    public decimal LineCost => UnitCost * Quantity;

    /// <summary>Margine della riga (LineTotal - LineCost).</summary>
    public decimal LineMargin => LineTotal - LineCost;

    /// <summary>Costruttore privato per EF Core.</summary>
    private SalesDocumentLine() { }

    /// <summary>
    /// Crea una nuova riga di documento.
    /// </summary>
    /// <param name="sequence">Progressivo della riga.</param>
    /// <param name="description">Descrizione (obbligatoria, max 500 caratteri).</param>
    /// <param name="quantity">Quantità (deve essere > 0).</param>
    /// <param name="configuration">Configurazione della posizione (opzionale).</param>
    /// <param name="unitPrice">Prezzo unitario (>= 0).</param>
    /// <param name="unitCost">Costo unitario (>= 0).</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    internal SalesDocumentLine(int sequence, string description, int quantity,
        PositionConfiguration? configuration, decimal unitPrice, decimal unitCost)
    {
        Update(description, quantity, configuration, 0);
        SetPricing(unitPrice, unitCost);
        SetSequence(sequence);
    }

    /// <summary>
    /// Aggiorna i dati della riga.
    /// </summary>
    /// <param name="description">Descrizione (obbligatoria, max 500 caratteri).</param>
    /// <param name="quantity">Quantità (deve essere > 0).</param>
    /// <param name="configuration">Configurazione della posizione (opzionale).</param>
    /// <param name="discountPercent">Sconto percentuale (0..100).</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    internal void Update(string description, int quantity, PositionConfiguration? configuration, decimal discountPercent)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("La descrizione della riga è obbligatoria.");
        description = description.Trim();
        if (description.Length > 500)
            throw new DomainException("La descrizione della riga non può superare 500 caratteri.");
        if (quantity <= 0)
            throw new DomainException("La quantità deve essere maggiore di zero.");
        if (discountPercent < 0 || discountPercent > 100)
            throw new DomainException("Lo sconto percentuale deve essere tra 0 e 100.");
        if (configuration is not null)
            configuration.Validate();

        Description = description;
        Quantity = quantity;
        DiscountPercent = discountPercent;
        _configurationJson = configuration is not null
            ? JsonSerializer.Serialize(configuration, _jsonOptions)
            : null;
    }

    /// <summary>
    /// Imposta i prezzi della riga.
    /// </summary>
    /// <param name="unitPrice">Prezzo unitario (>= 0).</param>
    /// <param name="unitCost">Costo unitario (>= 0).</param>
    /// <exception cref="DomainException">Se un prezzo è negativo.</exception>
    internal void SetPricing(decimal unitPrice, decimal unitCost)
    {
        if (unitPrice < 0)
            throw new DomainException("Il prezzo unitario non può essere negativo.");
        if (unitCost < 0)
            throw new DomainException("Il costo unitario non può essere negativo.");
        UnitPrice = unitPrice;
        UnitCost = unitCost;
    }

    /// <summary>
    /// Imposta il progressivo della riga.
    /// </summary>
    /// <param name="sequence">Nuovo progressivo (deve essere > 0).</param>
    /// <exception cref="DomainException">Se il progressivo non è positivo.</exception>
    internal void SetSequence(int sequence)
    {
        if (sequence <= 0)
            throw new DomainException("Il progressivo deve essere maggiore di zero.");
        Sequence = sequence;
    }
}
