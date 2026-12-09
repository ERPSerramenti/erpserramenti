using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Rappresenta un articolo contenuto in un kit, con i dati di visualizzazione.
/// </summary>
public sealed class KitItemRow
{
    /// <summary>Identificativo dell'articolo nel catalogo.</summary>
    public int ArticleId { get; init; }

    /// <summary>Codice dell'articolo.</summary>
    public string ArticleCode { get; init; } = string.Empty;

    /// <summary>Descrizione dell'articolo.</summary>
    public string ArticleDescription { get; init; } = string.Empty;

    /// <summary>Quantità di articoli per singolo serramento.</summary>
    public decimal Quantity { get; init; }

    /// <summary>Identificativo della riga del kit (per la rimozione).</summary>
    public int KitItemId { get; init; }

    /// <summary>Larghezza minima in millimetri (opzionale).</summary>
    public int? MinWidthMm { get; init; }

    /// <summary>Larghezza massima in millimetri (opzionale).</summary>
    public int? MaxWidthMm { get; init; }

    /// <summary>Altezza minima in millimetri (opzionale).</summary>
    public int? MinHeightMm { get; init; }

    /// <summary>Altezza massima in millimetri (opzionale).</summary>
    public int? MaxHeightMm { get; init; }
}

/// <summary>
/// ViewModel per la gestione dei kit di ferramenta.
/// </summary>
public partial class KitsViewModel : ViewModelBase, ILoadablePage
{
    private readonly KitService kitService;
    private readonly ArticleService articleService;

    /// <summary>
    /// Elenco dei tipi di categoria articolo per la ComboBox.
    /// </summary>
    public IReadOnlyList<ArticleCategory> ArticleCategories { get; } =
        Enum.GetValues<ArticleCategory>();

    /// <summary>
    /// Elenco dei tipi di unità di costo per la ComboBox.
    /// </summary>
    public IReadOnlyList<CostUnit> CostUnits { get; } =
        Enum.GetValues<CostUnit>();

    /// <summary>
    /// Collezione dei kit visualizzati.
    /// </summary>
    public ObservableCollection<Kit> Items { get; } = [];

    /// <summary>
    /// Collezione degli articoli del kit selezionato.
    /// </summary>
    public ObservableCollection<KitItemRow> KitItems { get; } = [];

    /// <summary>
    /// Lista completa degli articoli per la ComboBox di selezione.
    /// </summary>
    public ObservableCollection<Article> AllArticles { get; } = [];

    /// <summary>
    /// Kit selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private Kit? selectedItem;

    /// <summary>
    /// Indica se mostrare anche i kit disattivati.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice del kit in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome del kit in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un kit esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Articolo selezionato per l'aggiunta al kit.
    /// </summary>
    [ObservableProperty]
    private Article? selectedArticleToAdd;

    /// <summary>
    /// Quantità da aggiungere al kit.
    /// </summary>
    [ObservableProperty]
    private decimal? addQuantity;

    /// <summary>
    /// Larghezza minima in millimetri per il filtro dell'articolo.
    /// </summary>
    [ObservableProperty]
    private int? addMinWidthMm;

    /// <summary>
    /// Larghezza massima in millimetri per il filtro dell'articolo.
    /// </summary>
    [ObservableProperty]
    private int? addMaxWidthMm;

    /// <summary>
    /// Altezza minima in millimetri per il filtro dell'articolo.
    /// </summary>
    [ObservableProperty]
    private int? addMinHeightMm;

    /// <summary>
    /// Altezza massima in millimetri per il filtro dell'articolo.
    /// </summary>
    [ObservableProperty]
    private int? addMaxHeightMm;

    /// <summary>
    /// Riga degli articoli del kit selezionato.
    /// </summary>
    [ObservableProperty]
    private KitItemRow? selectedKitItem;

    /// <summary>
    /// Costruttore del ViewModel kit.
    /// </summary>
    /// <param name="kitService">Servizio applicativo kit.</param>
    /// <param name="articleService">Servizio applicativo articoli.</param>
    public KitsViewModel(KitService kitService, ArticleService articleService)
    {
        this.kitService = kitService;
        this.articleService = articleService;
    }

    /// <summary>
    /// Ricarica la lista dei kit e degli articoli.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        var kits = await kitService.ListAsync(ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in kits)
        {
            Items.Add(item);
        }

        var articles = await articleService.ListAsync(null, false, CancellationToken.None);
        AllArticles.Clear();
        foreach (var article in articles)
        {
            AllArticles.Add(article);
        }
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnSelectedItemChanged(Kit? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            IsEditingExisting = true;
            LoadKitItems(value);
        }
        else
        {
            KitItems.Clear();
        }
    }

    private void LoadKitItems(Kit kit)
    {
        KitItems.Clear();
        foreach (var item in kit.Items)
        {
            var article = AllArticles.FirstOrDefault(a => a.Id == item.ArticleId);
            KitItems.Add(new KitItemRow
            {
                ArticleId = item.ArticleId,
                ArticleCode = article?.Code ?? "?",
                ArticleDescription = article?.Description ?? "?",
                Quantity = item.Quantity,
                KitItemId = item.Id,
                MinWidthMm = item.Range.MinWidthMm,
                MaxWidthMm = item.Range.MaxWidthMm,
                MinHeightMm = item.Range.MinHeightMm,
                MaxHeightMm = item.Range.MaxHeightMm,
            });
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo kit.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
        KitItems.Clear();
    }

    /// <summary>
    /// Salva il kit (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (IsEditingExisting && SelectedItem is not null)
            {
                await kitService.UpdateAsync(SelectedItem.Id, Code, Name, CancellationToken.None);
            }
            else
            {
                await kitService.CreateAsync(Code, Name, CancellationToken.None);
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
    /// Attiva o disattiva il kit selezionato.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        await kitService.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, CancellationToken.None);
        await LoadAsync();
    }

    /// <summary>
    /// Elimina il kit selezionato.
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        try
        {
            await kitService.DeleteAsync(SelectedItem.Id, CancellationToken.None);
            SelectedItem = null;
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
    /// Aggiunge un articolo al kit selezionato.
    /// </summary>
    [RelayCommand]
    private async Task AddItemAsync()
    {
        if (SelectedItem is null || SelectedArticleToAdd is null)
        {
            ErrorMessage = "Seleziona un kit e un articolo da aggiungere.";
            return;
        }

        try
        {
            var range = new SizeRange(AddMinWidthMm, AddMaxWidthMm, AddMinHeightMm, AddMaxHeightMm);
            var qty = AddQuantity ?? 1m;

            await kitService.EditAsync(
                SelectedItem.Id,
                k => k.AddItem(SelectedArticleToAdd.Id, qty, range),
                CancellationToken.None);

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
    /// Rimuove l'articolo selezionato dal kit.
    /// </summary>
    [RelayCommand]
    private async Task RemoveItemAsync()
    {
        if (SelectedItem is null || SelectedKitItem is null)
        {
            return;
        }

        try
        {
            await kitService.EditAsync(
                SelectedItem.Id,
                k => k.RemoveItem(SelectedKitItem.KitItemId),
                CancellationToken.None);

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
}
