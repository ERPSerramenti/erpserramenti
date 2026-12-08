using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione degli articoli di catalogo.
/// </summary>
public partial class ArticlesViewModel : ViewModelBase, ILoadablePage
{
    private readonly ArticleService service;
    private readonly PartyService parties;
    private readonly CostRuleService costRuleService;

    /// <summary>
    /// Categorie di articolo disponibili.
    /// </summary>
    public static IReadOnlyList<ArticleCategory> Categories { get; } = Enum.GetValues<ArticleCategory>();

    /// <summary>
    /// Unità di costo disponibili.
    /// </summary>
    public static IReadOnlyList<CostUnit> Units { get; } = [CostUnit.PerMeter, CostUnit.PerKilogram];

    /// <summary>
    /// Filtri categoria disponibili (null = tutte).
    /// </summary>
    public static IReadOnlyList<ArticleCategory?> CategoryFilters { get; } =
        [null, .. Enum.GetValues<ArticleCategory>()];

    /// <summary>
    /// Collezione degli articoli visualizzati.
    /// </summary>
    public ObservableCollection<Article> Items { get; } = [];

    /// <summary>
    /// Collezione dei fornitori caricati.
    /// </summary>
    public ObservableCollection<Party> Suppliers { get; } = [];

    /// <summary>
    /// Articolo selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private Article? selectedItem;

    /// <summary>
    /// Fornitore selezionato per l'articolo in modifica.
    /// </summary>
    [ObservableProperty]
    private Party? selectedSupplier;

    /// <summary>
    /// Filtro per categoria (null = tutte).
    /// </summary>
    [ObservableProperty]
    private ArticleCategory? categoryFilter;

    /// <summary>
    /// Indica se mostrare anche gli articoli disattivi.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice dell'articolo in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Descrizione dell'articolo in modifica.
    /// </summary>
    [ObservableProperty]
    private string description = string.Empty;

    /// <summary>
    /// Categoria dell'articolo in modifica.
    /// </summary>
    [ObservableProperty]
    private ArticleCategory category;

    /// <summary>
    /// Unità di misura dell'articolo in modifica.
    /// </summary>
    [ObservableProperty]
    private CostUnit unit = CostUnit.PerMeter;

    /// <summary>
    /// Codice fornitore manuale.
    /// </summary>
    [ObservableProperty]
    private string? supplierCode;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un articolo esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// ViewModel delle regole di costo per l'articolo selezionato.
    /// </summary>
    [ObservableProperty]
    private CostRulesViewModel? costRules;

    /// <summary>
    /// Costruttore del ViewModel articoli.
    /// </summary>
    /// <param name="service">Servizio applicativo articoli.</param>
    /// <param name="parties">Servizio applicativo controparti.</param>
    /// <param name="costRules">Servizio applicativo regole di costo.</param>
    public ArticlesViewModel(ArticleService service, PartyService parties, CostRuleService costRules)
    {
        this.service = service;
        this.parties = parties;
        this.costRuleService = costRules;
    }

    /// <summary>
    /// Ricarica la lista degli articoli e dei fornitori.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        var list = await service.ListAsync(CategoryFilter, ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in list)
        {
            Items.Add(item);
        }

        var supplierList = await parties.SearchAsync(null, PartyRoleFilter.Suppliers, false, CancellationToken.None);
        Suppliers.Clear();
        foreach (var supplier in supplierList)
        {
            Suppliers.Add(supplier);
        }
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnCategoryFilterChanged(ArticleCategory? value) => _ = LoadAsync();

    partial void OnSelectedItemChanged(Article? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Description = value.Description;
            Category = value.Category;
            Unit = value.Unit;
            SupplierCode = value.SupplierCode;
            SelectedSupplier = Suppliers.FirstOrDefault(s => s.Id == value.SupplierId);
            IsEditingExisting = true;
            CostRules = new CostRulesViewModel(costRuleService, CostItemKind.Article, value.Id);
            _ = CostRules.LoadCommand.ExecuteAsync(null);
        }
        else
        {
            CostRules = null;
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo articolo.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Description = string.Empty;
        Category = Categories[0];
        Unit = CostUnit.PerMeter;
        SelectedSupplier = null;
        SupplierCode = null;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Salva l'articolo (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var input = new ArticleInput(
                Code,
                Description,
                Category,
                Unit,
                SelectedSupplier?.Id,
                SupplierCode);

            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(SelectedItem.Id, input, CancellationToken.None);
            }
            else
            {
                await service.CreateAsync(input, CancellationToken.None);
            }

            await LoadAsync();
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
    /// Attiva o disattiva l'articolo selezionato.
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
}
