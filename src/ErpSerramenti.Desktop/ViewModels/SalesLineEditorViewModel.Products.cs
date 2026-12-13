using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Parte parziale del ViewModel per la gestione dei prodotti commercializzati nelle righe libere.
/// </summary>
public sealed partial class SalesLineEditorViewModel
{
    private TradeProductService? tradeProducts;
    private int? productPriceListId;

    /// <summary>
    /// Collezione dei prodotti commercializzati disponibili per la selezione.
    /// </summary>
    public ObservableCollection<TradeProduct> Products { get; } = [];

    /// <summary>
    /// Prodotto commercializzato selezionato dall'utente.
    /// </summary>
    [ObservableProperty]
    public partial TradeProduct? SelectedProduct { get; set; }

    /// <summary>
    /// Indica se sono presenti prodotti commercializzati da selezionare.
    /// </summary>
    public bool HasProducts => Products.Count > 0;

    /// <summary>
    /// Configura il servizio prodotti e la lista prezzi da usare per il calcolo del prezzo di vendita.
    /// </summary>
    /// <param name="service">Servizio per il caricamento dei prodotti commercializzati.</param>
    /// <param name="priceListId">Identificatore della lista prezzi da applicare, oppure <c>null</c> per il prezzo base.</param>
    public void ConfigureProducts(TradeProductService service, int? priceListId)
    {
        tradeProducts = service;
        productPriceListId = priceListId;
    }

    /// <summary>
    /// Carica l'elenco dei prodotti commercializzati attivi.
    /// </summary>
    private async Task LoadProductsAsync()
    {
        if (tradeProducts is null || !IsFreeLine)
        {
            return;
        }

        var list = await tradeProducts.ListAsync(false, CancellationToken.None);

        Products.Clear();
        foreach (var product in list)
        {
            Products.Add(product);
        }

        OnPropertyChanged(nameof(HasProducts));
    }

    /// <summary>
    /// Reagisce alla selezione di un prodotto applicandone descrizione, costo e prezzo.
    /// </summary>
    partial void OnSelectedProductChanged(TradeProduct? value)
    {
        if (value is null || tradeProducts is null)
        {
            return;
        }

        _ = ApplyProductAsync(value);
    }

    /// <summary>
    /// Applica al preventivo la descrizione, il costo e il prezzo del prodotto selezionato.
    /// </summary>
    private async Task ApplyProductAsync(TradeProduct product)
    {
        try
        {
            Description = product.Name;
            UnitCost = product.PurchaseCost;
            UnitPrice = await tradeProducts!.PriceForAsync(product.Id, productPriceListId, CancellationToken.None);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
