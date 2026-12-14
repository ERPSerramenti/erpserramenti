using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Parte parziale del ViewModel per la gestione delle categorie prodotto e il filtro.
/// </summary>
public partial class TradeProductsViewModel
{
    /// <summary>Tutti i prodotti caricati, prima del filtro.</summary>
    private readonly List<TradeProduct> allItems = [];

    /// <summary>Tipi di apertura porta disponibili.</summary>
    public static IReadOnlyList<DoorOpeningType> OpeningTypes { get; } = Enum.GetValues<DoorOpeningType>();

    /// <summary>Collezione delle categorie per la selezione.</summary>
    public ObservableCollection<TradeProductCategory> Categories { get; } = [];

    /// <summary>Opzioni di filtro per categoria.</summary>
    public ObservableCollection<CategoryFilter> FilterOptions { get; } = [];

    /// <summary>Filtro categoria attualmente selezionato.</summary>
    [ObservableProperty]
    public partial CategoryFilter? SelectedFilter { get; set; }

    partial void OnSelectedFilterChanged(CategoryFilter? value) => ApplyFilter();

    /// <summary>Categoria del prodotto in modifica.</summary>
    [ObservableProperty]
    public partial TradeProductCategory? SelectedCategory { get; set; }

    partial void OnSelectedCategoryChanged(TradeProductCategory? value) => OnPropertyChanged(nameof(ShowDoorFields));

    /// <summary>Indica se la categoria selezionata mostra i campi porta.</summary>
    public bool ShowDoorFields => SelectedCategory?.ShowsDoorFields == true;

    /// <summary>Modello della porta.</summary>
    [ObservableProperty]
    public partial string? DoorModel { get; set; }

    /// <summary>Finitura della porta.</summary>
    [ObservableProperty]
    public partial string? DoorFinish { get; set; }

    /// <summary>Tipo di apertura della porta.</summary>
    [ObservableProperty]
    public partial DoorOpeningType? DoorOpening { get; set; }

    /// <summary>Fornitore della porta.</summary>
    [ObservableProperty]
    public partial string? DoorSupplier { get; set; }

    /// <summary>Categoria selezionata per la gestione (aggiungi/modifica/elimina).</summary>
    [ObservableProperty]
    public partial TradeProductCategory? ManagedCategory { get; set; }

    /// <summary>Nome della categoria in gestione.</summary>
    [ObservableProperty]
    public partial string CategoryName { get; set; } = string.Empty;

    /// <summary>Indica se la categoria in gestione mostra i campi porta.</summary>
    [ObservableProperty]
    public partial bool CategoryIsDoor { get; set; }

    partial void OnManagedCategoryChanged(TradeProductCategory? value)
    {
        if (value is not null)
        {
            CategoryName = value.Name;
            CategoryIsDoor = value.ShowsDoorFields;
        }
    }

    /// <summary>Applica il filtro per categoria agli elementi visibili.</summary>
    private void ApplyFilter()
    {
        Items.Clear();
        foreach (var p in allItems)
        {
            if (SelectedFilter?.Id is null || p.CategoryId == SelectedFilter.Id)
            {
                Items.Add(p);
            }
        }
    }

    /// <summary>Carica le categorie e ricostruisce le opzioni di filtro.</summary>
    private async Task LoadCategoriesAsync()
    {
        var previousFilterId = SelectedFilter?.Id;
        var previousCategoryId = SelectedCategory?.Id;

        var categories = await categoryService.ListAsync(CancellationToken.None);

        Categories.Clear();
        foreach (var c in categories)
            Categories.Add(c);

        FilterOptions.Clear();
        FilterOptions.Add(new CategoryFilter(null, "Tutte le categorie"));
        foreach (var c in categories)
            FilterOptions.Add(new CategoryFilter(c.Id, c.Name));

        SelectedFilter = FilterOptions.FirstOrDefault(f => f.Id == previousFilterId)
                         ?? FilterOptions.FirstOrDefault();

        SelectedCategory = previousCategoryId is not null
            ? Categories.FirstOrDefault(c => c.Id == previousCategoryId)
            : null;
    }

    /// <summary>Applica i campi extra (categoria, porta) al prodotto selezionato o li azzera.</summary>
    private void ApplyExtraFields(TradeProduct? product)
    {
        if (product is null)
        {
            SelectedCategory = SelectedFilter?.Id is not null
                ? Categories.FirstOrDefault(c => c.Id == SelectedFilter.Id)
                : null;
            DoorModel = null;
            DoorFinish = null;
            DoorSupplier = null;
            DoorOpening = null;
        }
        else
        {
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == product.CategoryId);
            DoorModel = product.Model;
            DoorFinish = product.Finish;
            DoorOpening = product.OpeningType;
            DoorSupplier = product.Supplier;
        }
    }

    /// <summary>Aggiunge una nuova categoria.</summary>
    [RelayCommand]
    private async Task AddCategoryAsync()
    {
        try
        {
            await categoryService.CreateAsync(CategoryName, CategoryIsDoor, CancellationToken.None);
            await LoadCategoriesAsync();
            StatusMessage = "Categoria aggiunta.";
            ErrorMessage = null;
            CategoryName = string.Empty;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Aggiorna la categoria selezionata.</summary>
    [RelayCommand]
    private async Task UpdateCategoryAsync()
    {
        if (ManagedCategory is null)
        {
            ErrorMessage = "Scegli la categoria da modificare.";
            return;
        }

        try
        {
            var id = ManagedCategory.Id;
            await categoryService.UpdateAsync(id, CategoryName, CategoryIsDoor, CancellationToken.None);
            await LoadCategoriesAsync();
            ManagedCategory = Categories.FirstOrDefault(c => c.Id == id);
            StatusMessage = "Categoria salvata.";
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Elimina la categoria selezionata.</summary>
    [RelayCommand]
    private async Task DeleteCategoryAsync()
    {
        if (ManagedCategory is null)
        {
            ErrorMessage = "Scegli la categoria da eliminare.";
            return;
        }

        try
        {
            await categoryService.DeleteAsync(ManagedCategory.Id, CancellationToken.None);
            await LoadCategoriesAsync();
            ManagedCategory = null;
            StatusMessage = "Categoria eliminata.";
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}

/// <summary>Voce del filtro per categoria.</summary>
public sealed record CategoryFilter(int? Id, string Name);
