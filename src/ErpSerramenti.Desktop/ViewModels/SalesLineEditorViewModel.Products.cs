using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Desktop.Converters;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Parte parziale del ViewModel per la gestione dei prodotti commercializzati nelle righe libere.
/// </summary>
public sealed partial class SalesLineEditorViewModel
{
    private TradeProductService? tradeProducts;
    private TradeProductImageService? productImages;
    private int? productPriceListId;
    private readonly List<ProductChoice> allProducts = [];
    private bool suppressProductApply;

    /// <summary>
    /// Collezione dei prodotti commercializzati filtrati per la categoria selezionata.
    /// </summary>
    public ObservableCollection<ProductChoice> Products { get; } = [];

    /// <summary>
    /// Collezione dei filtri categoria disponibili.
    /// </summary>
    public ObservableCollection<CategoryFilter> ProductCategories { get; } = [];

    /// <summary>
    /// Categoria prodotto selezionata per il filtro.
    /// </summary>
    [ObservableProperty]
    public partial CategoryFilter? SelectedProductCategory { get; set; }

    /// <summary>
    /// Prodotto commercializzato selezionato dall'utente.
    /// </summary>
    [ObservableProperty]
    public partial ProductChoice? SelectedProduct { get; set; }

    /// <summary>
    /// Indica se sono presenti prodotti commercializzati da selezionare.
    /// </summary>
    public bool HasProducts => allProducts.Count > 0;

    /// <summary>
    /// Indica se il prodotto selezionato è una porta (mostra i campi specifici).
    /// </summary>
    public bool IsDoorProduct => SelectedProduct?.Product.Category?.ShowsDoorFields == true;

    /// <summary>
    /// Elenco dei sensi di apertura porta disponibili.
    /// </summary>
    public static IReadOnlyList<string> DoorHands { get; } = ["Sinistra", "Destra"];

    /// <summary>
    /// Larghezza del vano porta in millimetri.
    /// </summary>
    [ObservableProperty]
    public partial decimal? DoorWidthMm { get; set; }

    /// <summary>
    /// Altezza del vano porta in millimetri.
    /// </summary>
    [ObservableProperty]
    public partial decimal? DoorHeightMm { get; set; }

    /// <summary>
    /// Spessore del muro in millimetri.
    /// </summary>
    [ObservableProperty]
    public partial decimal? WallThicknessMm { get; set; }

    /// <summary>
    /// Senso di apertura della porta.
    /// </summary>
    [ObservableProperty]
    public partial string? DoorHand { get; set; }

    /// <summary>
    /// Configura il servizio prodotti, il servizio immagini e la lista prezzi da usare per il calcolo del prezzo di vendita.
    /// </summary>
    /// <param name="service">Servizio per il caricamento dei prodotti commercializzati.</param>
    /// <param name="images">Servizio per il caricamento delle miniature dei prodotti.</param>
    /// <param name="priceListId">Identificatore della lista prezzi da applicare, oppure <c>null</c> per il prezzo base.</param>
    public void ConfigureProducts(TradeProductService service, TradeProductImageService images, int? priceListId)
    {
        tradeProducts = service;
        productImages = images;
        productPriceListId = priceListId;
    }

    partial void OnSelectedProductCategoryChanged(CategoryFilter? value)
    {
        ApplyProductFilter();
    }

    partial void OnSelectedProductChanged(ProductChoice? value)
    {
        OnPropertyChanged(nameof(IsDoorProduct));

        if (value is not null && !suppressProductApply && tradeProducts is not null)
        {
            _ = ApplyProductAsync(value);
        }
    }

    partial void OnDoorWidthMmChanged(decimal? value) => UpdateDoorDescription();

    partial void OnDoorHeightMmChanged(decimal? value) => UpdateDoorDescription();

    partial void OnWallThicknessMmChanged(decimal? value) => UpdateDoorDescription();

    partial void OnDoorHandChanged(string? value) => UpdateDoorDescription();

    /// <summary>
    /// Aggiorna la descrizione quando il prodotto è una porta e cambiano i parametri del vano.
    /// </summary>
    private void UpdateDoorDescription()
    {
        if (IsDoorProduct && SelectedProduct is not null)
        {
            Description = BuildDoorDescription(SelectedProduct.Product);
        }
    }

    /// <summary>
    /// Costruisce la descrizione testuale del prodotto porta includendo modello, finitura, apertura e misure del vano.
    /// </summary>
    /// <param name="p">Il prodotto da descrivere.</param>
    /// <returns>La descrizione formattata, troncata a 500 caratteri.</returns>
    private string BuildDoorDescription(TradeProduct p)
    {
        var parti = new List<string> { p.Name };

        if (!string.IsNullOrEmpty(p.Model))
        {
            parti.Add($"modello {p.Model}");
        }

        if (!string.IsNullOrEmpty(p.Finish))
        {
            parti.Add($"finitura {p.Finish}");
        }

        if (p.OpeningType is not null)
        {
            parti.Add($"apertura {EnumDisplayConverter.Label(p.OpeningType).ToLowerInvariant()}");
        }

        if (DoorWidthMm > 0 && DoorHeightMm > 0)
        {
            parti.Add($"vano {DoorWidthMm:0} × {DoorHeightMm:0} mm");
        }

        if (!string.IsNullOrEmpty(DoorHand))
        {
            parti.Add($"senso {DoorHand.ToLowerInvariant()}");
        }

        if (WallThicknessMm > 0)
        {
            parti.Add($"muro {WallThicknessMm:0} mm");
        }

        var result = string.Join(", ", parti);
        return result.Length > 500 ? result[..500] : result;
    }

    /// <summary>
    /// Applica il filtro per categoria alla collezione dei prodotti visualizzati.
    /// </summary>
    private void ApplyProductFilter()
    {
        var keep = SelectedProduct;
        var wasSuppressed = suppressProductApply;
        suppressProductApply = true;
        try
        {
            Products.Clear();

            foreach (var c in allProducts)
            {
                if (SelectedProductCategory?.Id == null || c.Product.CategoryId == SelectedProductCategory.Id)
                {
                    Products.Add(c);
                }
            }

            if (keep is not null && Products.Contains(keep))
            {
                SelectedProduct = keep;
            }
        }
        finally
        {
            suppressProductApply = wasSuppressed;
        }
    }

    /// <summary>
    /// Carica l'elenco dei prodotti commercializzati attivi con le relative miniature.
    /// </summary>
    private async Task LoadProductsAsync()
    {
        if (tradeProducts is null || !IsFreeLine)
        {
            return;
        }

        var list = await tradeProducts.ListAsync(false, CancellationToken.None);

        var thumbs = productImages is null
            ? new Dictionary<int, byte[]>()
            : await productImages.MainThumbnailsAsync(list.Select(p => p.Id).ToList(), CancellationToken.None);

        allProducts.Clear();
        foreach (var p in list)
        {
            allProducts.Add(new ProductChoice(p, thumbs.TryGetValue(p.Id, out var t) ? t : null));
        }

        ProductCategories.Clear();
        ProductCategories.Add(new CategoryFilter(null, "Tutte le categorie"));

        var categories = list
            .Where(p => p.Category is not null)
            .Select(p => p.Category!)
            .DistinctBy(c => c.Id)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name);

        foreach (var c in categories)
        {
            ProductCategories.Add(new CategoryFilter(c.Id, c.Name));
        }

        try
        {
            suppressProductApply = true;
            SelectedProductCategory = ProductCategories[0];

            if (line?.TradeProductId is not null)
            {
                SelectedProduct = allProducts.FirstOrDefault(c => c.Product.Id == line.TradeProductId);
            }
        }
        finally
        {
            suppressProductApply = false;
        }

        OnPropertyChanged(nameof(HasProducts));
    }

    /// <summary>
    /// Applica al preventivo la descrizione, il costo e il prezzo del prodotto selezionato.
    /// </summary>
    private async Task ApplyProductAsync(ProductChoice choice)
    {
        try
        {
            Description = choice.Product.Category?.ShowsDoorFields == true
                ? BuildDoorDescription(choice.Product)
                : choice.Product.Name;

            UnitCost = choice.Product.PurchaseCost;
            UnitPrice = await tradeProducts!.PriceForAsync(choice.Product.Id, productPriceListId, CancellationToken.None);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Salva il collegamento tra la riga del documento e il prodotto commercializzato.
    /// </summary>
    /// <param name="lineId">Identificatore della riga del documento.</param>
    /// <param name="ct">Token di annullamento.</param>
    private async Task SaveProductLinkAsync(int lineId, CancellationToken ct)
    {
        if (!IsFreeLine)
        {
            return;
        }

        await service.SetLineProductAsync(documentId, lineId, SelectedProduct?.Product.Id, ct);
    }

    /// <summary>
    /// Scollega il prodotto dalla riga senza modificare descrizione e prezzi.
    /// </summary>
    [RelayCommand]
    private void ClearProduct()
    {
        suppressProductApply = true;
        SelectedProduct = null;
        suppressProductApply = false;
    }
}
