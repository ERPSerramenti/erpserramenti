using System.Collections.ObjectModel;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei prodotti commercializzati.
/// </summary>
public partial class TradeProductsViewModel : ViewModelBase
{
    private readonly TradeProductService service;
    private readonly PriceListService priceLists;
    private readonly TradeProductCategoryService categoryService;
    private readonly TradeProductImageService imageService;

    /// <summary>
    /// Unità di misura disponibili.
    /// </summary>
    public static IReadOnlyList<CostUnit> Units { get; } = Enum.GetValues<CostUnit>();

    /// <summary>
    /// Collezione dei prodotti visualizzati.
    /// </summary>
    public ObservableCollection<TradeProduct> Items { get; } = [];

    /// <summary>
    /// Collezione dei listini disponibili.
    /// </summary>
    public ObservableCollection<PriceList> PriceListItems { get; } = [];

    /// <summary>
    /// Prodotto selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    public partial TradeProduct? SelectedItem { get; set; }

    /// <summary>
    /// Indica se mostrare anche i prodotti disattivati.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowInactive { get; set; }

    /// <summary>
    /// Codice del prodotto in modifica.
    /// </summary>
    [ObservableProperty]
    public partial string Code { get; set; } = string.Empty;

    /// <summary>
    /// Nome del prodotto in modifica.
    /// </summary>
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>
    /// Unità di misura del prodotto.
    /// </summary>
    [ObservableProperty]
    public partial CostUnit Unit { get; set; } = CostUnit.PerPiece;

    /// <summary>
    /// Costo d'acquisto del prodotto.
    /// </summary>
    [ObservableProperty]
    public partial decimal? PurchaseCost { get; set; }

    /// <summary>
    /// Prezzo di vendita base del prodotto.
    /// </summary>
    [ObservableProperty]
    public partial decimal? SalePrice { get; set; }

    /// <summary>
    /// Note del prodotto.
    /// </summary>
    [ObservableProperty]
    public partial string? Notes { get; set; }

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>
    /// Messaggio di stato da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    /// <summary>
    /// Listino selezionato per la visualizzazione del prezzo.
    /// </summary>
    [ObservableProperty]
    public partial PriceList? SelectedPriceList { get; set; }

    /// <summary>
    /// Prezzo del prodotto nel listino selezionato.
    /// </summary>
    [ObservableProperty]
    public partial decimal? ListPrice { get; set; }

    /// <summary>
    /// Descrizione del prezzo nel listino selezionato.
    /// </summary>
    [ObservableProperty]
    public partial string? ListPriceInfo { get; set; }

    /// <summary>
    /// Testo del margine sul prezzo base di vendita.
    /// </summary>
    public string MarginText
    {
        get
        {
            if (SalePrice is > 0)
            {
                var cost = PurchaseCost ?? 0m;
                var margin = SalePrice.Value - cost;
                var percent = margin / SalePrice.Value * 100m;
                return $"Margine sul prezzo base: {margin:N2} € ({percent:N1}%)";
            }

            return string.Empty;
        }
    }

    /// <summary>
    /// Costruttore del ViewModel prodotti commercializzati.
    /// </summary>
    /// <param name="service">Servizio applicativo prodotti.</param>
    /// <param name="priceLists">Servizio applicativo listini prezzi.</param>
    /// <param name="categoryService">Servizio applicativo categorie prodotti.</param>
    /// <param name="imageService">Servizio applicativo immagini prodotti.</param>
    public TradeProductsViewModel(TradeProductService service, PriceListService priceLists, TradeProductCategoryService categoryService, TradeProductImageService imageService)
    {
        this.service = service;
        this.priceLists = priceLists;
        this.categoryService = categoryService;
        this.imageService = imageService;
    }

    /// <summary>
    /// Ricarica la lista dei prodotti e dei listini.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await LoadCategoriesAsync();

        var list = await service.ListAsync(ShowInactive, CancellationToken.None);
        allItems.Clear();
        allItems.AddRange(list);
        ApplyFilter();

        var lists = await priceLists.ListAsync(false, CancellationToken.None);
        PriceListItems.Clear();
        foreach (var pl in lists)
        {
            PriceListItems.Add(pl);
        }
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnPurchaseCostChanged(decimal? value) => OnPropertyChanged(nameof(MarginText));

    partial void OnSalePriceChanged(decimal? value) => OnPropertyChanged(nameof(MarginText));

    partial void OnSelectedItemChanged(TradeProduct? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            Unit = value.Unit;
            PurchaseCost = value.PurchaseCost;
            SalePrice = value.SalePrice;
            Notes = value.Notes;
            ApplyExtraFields(value);
        }
        else
        {
            Code = string.Empty;
            Name = string.Empty;
            Unit = CostUnit.PerPiece;
            PurchaseCost = null;
            SalePrice = null;
            Notes = null;
            ApplyExtraFields(null);
        }

        ErrorMessage = null;
        UpdateListPrice();
        _ = LoadImagesAsync(value);
    }

    partial void OnSelectedPriceListChanged(PriceList? value) => UpdateListPrice();

    private void UpdateListPrice()
    {
        if (SelectedItem is null || SelectedPriceList is null)
        {
            ListPrice = null;
            ListPriceInfo = null;
            return;
        }

        var price = SelectedPriceList.FindProductPrice(SelectedItem.Id)?.Price;
        ListPrice = price;
        ListPriceInfo = price is null
            ? $"Nel listino {SelectedPriceList.Name} vale il prezzo base {SelectedItem.SalePrice:N2} €."
            : $"Nel listino {SelectedPriceList.Name} il prezzo è {price:N2} €.";
    }

    /// <summary>
    /// Prepara la creazione di un nuovo prodotto.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        SelectedItem = null;
        Code = string.Empty;
        Name = string.Empty;
        Unit = CostUnit.PerPiece;
        PurchaseCost = null;
        SalePrice = null;
        Notes = null;
        ApplyExtraFields(null);
        _ = LoadImagesAsync(null);
        ErrorMessage = null;
        StatusMessage = null;
    }

    /// <summary>
    /// Salva il prodotto (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var isNew = SelectedItem is null;

            var input = new TradeProductInput(
                Code,
                Name,
                Unit,
                PurchaseCost ?? 0m,
                SalePrice ?? 0m,
                Notes,
                SelectedCategory?.Id,
                ShowDoorFields ? DoorModel : null,
                ShowDoorFields ? DoorFinish : null,
                ShowDoorFields ? DoorOpening : null,
                ShowDoorFields ? DoorSupplier : null);

            TradeProduct saved;
            if (SelectedItem is not null)
            {
                saved = await service.UpdateAsync(SelectedItem.Id, input, CancellationToken.None);
            }
            else
            {
                saved = await service.CreateAsync(input, CancellationToken.None);
            }

            await LoadAsync();
            if (!Items.Any(i => i.Id == saved.Id))
            {
                SelectedFilter = FilterOptions.FirstOrDefault();
            }

            SelectedItem = Items.FirstOrDefault(i => i.Id == saved.Id);
            StatusMessage = isNew
                ? "Prodotto salvato. Ora puoi aggiungere le immagini."
                : "Prodotto salvato.";
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            ErrorMessage = "Il record è stato modificato da un'altra postazione. Ricarica e riprova.";
        }
    }

    /// <summary>
    /// Attiva o disattiva il prodotto selezionato.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        await service.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, CancellationToken.None);
        await LoadAsync();
    }

    /// <summary>
    /// Salva il prezzo del prodotto nel listino selezionato.
    /// </summary>
    [RelayCommand]
    private async Task SaveListPriceAsync()
    {
        if (SelectedItem is null || SelectedPriceList is null)
        {
            ErrorMessage = "Scegli un prodotto e un listino.";
            return;
        }

        try
        {
            await service.SetListPriceAsync(SelectedPriceList.Id, SelectedItem.Id, ListPrice, CancellationToken.None);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            return;
        }

        ErrorMessage = null;

        var selectedListId = SelectedPriceList.Id;
        var lists = await priceLists.ListAsync(false, CancellationToken.None);
        PriceListItems.Clear();
        foreach (var pl in lists)
        {
            PriceListItems.Add(pl);
        }

        SelectedPriceList = PriceListItems.FirstOrDefault(p => p.Id == selectedListId);
        UpdateListPrice();

        StatusMessage = ListPrice is null
            ? "Nel listino vale di nuovo il prezzo base."
            : "Prezzo del listino salvato.";
    }
}
