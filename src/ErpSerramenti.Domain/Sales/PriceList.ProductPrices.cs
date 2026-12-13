using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Parte parziale di <see cref="PriceList"/> relativa ai prezzi dei prodotti commercializzati.
/// </summary>
public partial class PriceList
{
    private readonly List<ProductPrice> _productPrices = [];

    /// <summary>Elenco dei prezzi dei prodotti commercializzati nel listino.</summary>
    public IReadOnlyList<ProductPrice> ProductPrices => _productPrices.AsReadOnly();

    /// <summary>
    /// Imposta il prezzo di un prodotto commercializzato nel listino.
    /// Se il prodotto è già presente, aggiorna il prezzo; altrimenti lo aggiunge.
    /// </summary>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato.</param>
    /// <param name="price">Prezzo di vendita nel listino.</param>
    /// <returns>L'istanza <see cref="ProductPrice"/> creata o aggiornata.</returns>
    public ProductPrice SetProductPrice(int tradeProductId, decimal price)
    {
        var existing = FindProductPrice(tradeProductId);
        if (existing is not null)
        {
            existing.SetPrice(price);
            return existing;
        }

        var productPrice = new ProductPrice(Id, tradeProductId, price);
        _productPrices.Add(productPrice);
        return productPrice;
    }

    /// <summary>
    /// Rimuove un prodotto commercializzato dal listino.
    /// </summary>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato.</param>
    /// <exception cref="DomainException">Se il prodotto non è presente nel listino.</exception>
    public void RemoveProductPrice(int tradeProductId)
    {
        var existing = FindProductPrice(tradeProductId)
            ?? throw new DomainException("Prezzo del prodotto non trovato nel listino.");

        _productPrices.Remove(existing);
    }

    /// <summary>
    /// Cerca il prezzo di un prodotto commercializzato nel listino.
    /// </summary>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato.</param>
    /// <returns>L'istanza <see cref="ProductPrice"/> se trovata, altrimenti <c>null</c>.</returns>
    public ProductPrice? FindProductPrice(int tradeProductId)
    {
        return _productPrices.FirstOrDefault(pp => pp.TradeProductId == tradeProductId);
    }
}
