using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Prezzo specifico di un prodotto commercializzato all'interno di un listino.
/// </summary>
public class ProductPrice : Entity
{
    /// <summary>Costruttore privato vuoto per EF Core.</summary>
    private ProductPrice() { }

    /// <summary>Crea un nuovo prezzo prodotto per un listino.</summary>
    /// <param name="priceListId">Identificativo del listino.</param>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato.</param>
    /// <param name="price">Prezzo di vendita nel listino.</param>
    internal ProductPrice(int priceListId, int tradeProductId, decimal price)
    {
        PriceListId = priceListId;
        TradeProductId = tradeProductId;
        SetPrice(price);
    }

    /// <summary>Identificativo del listino di riferimento.</summary>
    public int PriceListId { get; private set; }

    /// <summary>Identificativo del prodotto commercializzato.</summary>
    public int TradeProductId { get; private set; }

    /// <summary>Prezzo di vendita nel listino.</summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// Aggiorna il prezzo del prodotto nel listino.
    /// </summary>
    /// <param name="price">Il nuovo prezzo (deve essere ≥ 0).</param>
    internal void SetPrice(decimal price)
    {
        if (price < 0)
            throw new DomainException("Il prezzo non può essere negativo.");

        Price = price;
    }
}
