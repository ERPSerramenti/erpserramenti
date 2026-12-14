using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio applicativo per la gestione dei prodotti commercializzati.
/// </summary>
public sealed class TradeProductService
{
    private readonly ITradeProductRepository repository;
    private readonly IPriceListRepository priceLists;

    /// <summary>
    /// Costruttore del servizio prodotti commercializzati.
    /// </summary>
    /// <param name="repository">Repository dei prodotti.</param>
    /// <param name="priceLists">Repository dei listini prezzi.</param>
    public TradeProductService(ITradeProductRepository repository, IPriceListRepository priceLists)
    {
        this.repository = repository;
        this.priceLists = priceLists;
    }

    /// <summary>
    /// Elenca i prodotti commercializzati ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i prodotti disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei prodotti.</returns>
    public Task<IReadOnlyList<TradeProduct>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Recupera un prodotto commercializzato per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del prodotto.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il prodotto trovato oppure null.</returns>
    public Task<TradeProduct?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Crea un nuovo prodotto commercializzato.
    /// </summary>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il prodotto creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<TradeProduct> CreateAsync(TradeProductInput input, CancellationToken ct)
    {
        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var product = new TradeProduct(normalizedCode, input.Name, input.Unit, input.PurchaseCost, input.SalePrice);
        product.SetNotes(input.Notes);
        product.SetCategory(input.CategoryId);
        product.SetDoorDetails(input.Model, input.Finish, input.OpeningType, input.Supplier);

        await repository.AddAsync(product, ct);
        await repository.SaveChangesAsync(ct);

        return product;
    }

    /// <summary>
    /// Aggiorna un prodotto commercializzato esistente.
    /// </summary>
    /// <param name="id">Identificativo del prodotto.</param>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il prodotto aggiornato.</returns>
    /// <exception cref="DomainException">Se il prodotto non esiste o il codice è duplicato.</exception>
    public async Task<TradeProduct> UpdateAsync(int id, TradeProductInput input, CancellationToken ct)
    {
        var product = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Prodotto non trovato.");

        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        product.Update(normalizedCode, input.Name, input.Unit, input.PurchaseCost, input.SalePrice);
        product.SetNotes(input.Notes);
        product.SetCategory(input.CategoryId);
        product.SetDoorDetails(input.Model, input.Finish, input.OpeningType, input.Supplier);

        await repository.SaveChangesAsync(ct);

        return product;
    }

    /// <summary>
    /// Attiva o disattiva un prodotto commercializzato.
    /// </summary>
    /// <param name="id">Identificativo del prodotto.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il prodotto non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var product = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Prodotto non trovato.");

        if (active)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un prodotto commercializzato. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del prodotto.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var product = await repository.GetAsync(id, ct);

        if (product is null)
        {
            return;
        }

        repository.Remove(product);
        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Calcola il prezzo di un prodotto, applicando il listino se specificato.
    /// </summary>
    /// <param name="productId">Identificativo del prodotto.</param>
    /// <param name="priceListId">Identificativo del listino (opzionale).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il prezzo calcolato.</returns>
    /// <exception cref="DomainException">Se il prodotto non esiste.</exception>
    public async Task<decimal> PriceForAsync(int productId, int? priceListId, CancellationToken ct)
    {
        var product = await repository.GetAsync(productId, ct)
            ?? throw new DomainException("Prodotto non trovato.");

        if (priceListId is null)
        {
            return product.SalePrice;
        }

        var priceList = await priceLists.GetAsync(priceListId.Value, ct);

        if (priceList is null)
        {
            return product.SalePrice;
        }

        return product.PriceFor(priceList);
    }

    /// <summary>
    /// Imposta o rimuove il prezzo di un prodotto in un listino.
    /// </summary>
    /// <param name="priceListId">Identificativo del listino.</param>
    /// <param name="productId">Identificativo del prodotto.</param>
    /// <param name="price">Prezzo da impostare, o null per rimuovere.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il listino o il prodotto non esistono.</exception>
    public async Task SetListPriceAsync(int priceListId, int productId, decimal? price, CancellationToken ct)
    {
        var priceList = await priceLists.GetAsync(priceListId, ct)
            ?? throw new DomainException("Listino non trovato.");

        var product = await repository.GetAsync(productId, ct)
            ?? throw new DomainException("Prodotto non trovato.");

        if (price is null)
        {
            var existing = priceList.FindProductPrice(productId);
            if (existing is not null)
            {
                priceList.RemoveProductPrice(productId);
            }
        }
        else
        {
            priceList.SetProductPrice(productId, price.Value);
        }

        await priceLists.SaveChangesAsync(ct);
    }
}
