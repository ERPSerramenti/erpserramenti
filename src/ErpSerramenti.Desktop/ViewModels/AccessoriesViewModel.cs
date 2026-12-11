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
/// ViewModel per la gestione degli accessori.
/// </summary>
public partial class AccessoriesViewModel : ViewModelBase, ILoadablePage
{
    private readonly AccessoryService service;
    private readonly ArticleService articleService;

    /// <summary>
    /// Collezione degli accessori visualizzati.
    /// </summary>
    public ObservableCollection<Accessory> Items { get; } = [];

    /// <summary>
    /// Lista degli articoli disponibili per il collegamento.
    /// </summary>
    public ObservableCollection<Article> Articles { get; } = [];

    /// <summary>
    /// Categorie di accessorio disponibili.
    /// </summary>
    public IReadOnlyList<AccessoryCategory> Categories { get; } =
        Enum.GetValues<AccessoryCategory>();

    /// <summary>
    /// Modalità di quantità disponibili.
    /// </summary>
    public IReadOnlyList<QuantityMode> QuantityModes { get; } =
        Enum.GetValues<QuantityMode>();

    /// <summary>
    /// Sorgenti di misura per larghezza e altezza accessorio.
    /// </summary>
    public IReadOnlyList<AccessoryDimensionSource> DimensionSources { get; } =
        Enum.GetValues<AccessoryDimensionSource>();

    /// <summary>
    /// Accessorio selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private Accessory? selectedItem;

    /// <summary>
    /// Indica se mostrare anche gli accessori disattivati.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice dell'accessorio in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome dell'accessorio in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Categoria dell'accessorio in modifica.
    /// </summary>
    [ObservableProperty]
    private AccessoryCategory selectedCategory;

    /// <summary>
    /// Modalità di quantità dell'accessorio in modifica.
    /// </summary>
    [ObservableProperty]
    private QuantityMode selectedQuantityMode;

    /// <summary>
    /// Quantità fissa dell'accessorio in modifica.
    /// </summary>
    [ObservableProperty]
    private decimal? fixedQuantity;

    /// <summary>
    /// Articolo collegato all'accessorio (opzionale).
    /// </summary>
    [ObservableProperty]
    private Article? selectedArticle;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un accessorio esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Sorgente della larghezza accessorio.
    /// </summary>
    [ObservableProperty]
    private AccessoryDimensionSource widthSource;

    /// <summary>
    /// Sorgente dell'altezza accessorio.
    /// </summary>
    [ObservableProperty]
    private AccessoryDimensionSource heightSource;

    /// <summary>
    /// Correzione larghezza in millimetri.
    /// </summary>
    [ObservableProperty]
    private decimal? widthCorrectionMm;

    /// <summary>
    /// Correzione altezza in millimetri.
    /// </summary>
    [ObservableProperty]
    private decimal? heightCorrectionMm;

    /// <summary>
    /// Profondità in millimetri (opzionale).
    /// </summary>
    [ObservableProperty]
    private decimal? depthMm;

    /// <summary>Costo per unità dell'accessorio.</summary>
    [ObservableProperty]
    private decimal? costAmount;

    /// <summary>
    /// Elenco delle unità di costo disponibili per il calcolo del prezzo dell'accessorio.
    /// </summary>
    public static IReadOnlyList<CostUnit> CostUnits { get; } =
        [CostUnit.PerMeter, CostUnit.PerSquareMeter, CostUnit.PerPiece];

    /// <summary>
    /// Unità di costo selezionata per il calcolo del prezzo dell'accessorio.
    /// </summary>
    [ObservableProperty]
    private CostUnit selectedCostUnit = CostUnit.PerPiece;

    /// <summary>
    /// Etichetta descrittiva del metodo di calcolo del prezzo in base all'unità selezionata.
    /// </summary>
    public string CostLabel => SelectedCostUnit switch
    {
        CostUnit.PerMeter => "Prezzo € al metro lineare",
        CostUnit.PerSquareMeter => "Prezzo € al metro quadro",
        _ => "Prezzo € al pezzo"
    };

    /// <summary>
    /// Testo di aiuto che descrive come viene calcolato il prezzo in base all'unità selezionata.
    /// </summary>
    public string CostHelp => SelectedCostUnit switch
    {
        CostUnit.PerMeter => "Si moltiplica per la larghezza dell'accessorio in metri (finestra + correzione) e per i pezzi.",
        CostUnit.PerSquareMeter => "Si moltiplica per larghezza × altezza dell'accessorio in m² e per i pezzi.",
        _ => "Si moltiplica per il numero di pezzi (quantità fissa o per anta)."
    };

    /// <summary>
    /// Notifica il cambiamento di <see cref="CostLabel"/> e <see cref="CostHelp"/> quando l'unità di costo selezionata cambia.
    /// </summary>
    partial void OnSelectedCostUnitChanged(CostUnit value)
    {
        OnPropertyChanged(nameof(CostLabel));
        OnPropertyChanged(nameof(CostHelp));
    }


    /// <summary>
    /// Testo di aiuto relativo alla modalità di quantità selezionata.
    /// </summary>
    public string QuantityModeHelp => SelectedQuantityMode switch
    {
        QuantityMode.Fixed => "Quantità fissa: viene usato il valore indicato nel campo \"Quantità fissa\".",
        QuantityMode.PerimeterMeters => "Metri di perimetro: la quantità è il perimetro dell'accessorio (misura finestra + correzioni) in metri (2×(larghezza+altezza)/1000).",
        QuantityMode.WidthMeters => "Metri di larghezza: la quantità è la larghezza dell'accessorio (misura finestra + correzioni) in metri (larghezza/1000).",
        QuantityMode.HeightMeters => "Metri di altezza: la quantità è l'altezza dell'accessorio (misura finestra + correzioni) in metri (altezza/1000).",
        QuantityMode.AreaSquareMeters => "Metri quadrati: la quantità è l'area dell'accessorio (misura finestra + correzioni) in mq (larghezza×altezza/1000000).",
        QuantityMode.PerSash => "Per anta: la quantità è il valore di \"Quantità fissa\" per ogni anta della tipologia (es. 1 = una per anta).",
        QuantityMode.ThreeSidesMeters => "Coprifilo su 3 lati: due altezze e la larghezza (misura finestra + correzioni), in metri. Pezzi tagliati a 45°.",
        QuantityMode.FourSidesMeters => "Coprifilo su 4 lati: due altezze e due larghezze (misura finestra + correzioni), in metri. Pezzi tagliati a 45°.",
        _ => string.Empty
    };

    /// <summary>
    /// Etichetta del campo valore larghezza.
    /// </summary>
    public string WidthValueLabel => WidthSource == AccessoryDimensionSource.Fixed ? "Misura mm" : "Correzione ± mm";

    /// <summary>
    /// Etichetta del campo valore altezza.
    /// </summary>
    public string HeightValueLabel => HeightSource == AccessoryDimensionSource.Fixed ? "Misura mm" : "Correzione ± mm";

    /// <summary>
    /// Esempio di dimensione calcolata su una finestra di riferimento 1000 × 1400 mm.
    /// </summary>
    public string SizeExample
    {
        get
        {
            var w = Resolve(WidthSource, WidthCorrectionMm ?? 0m);
            var h = Resolve(HeightSource, HeightCorrectionMm ?? 0m);
            var text = $"Esempio su finestra 1000 × 1400: accessorio {w:0.#} × {h:0.#} mm";
            if (DepthMm is > 0)
            {
                text += $" × {DepthMm.Value:0.#} mm di profondità";
            }

            return text;
        }
    }

    private static decimal Resolve(AccessoryDimensionSource source, decimal value) => source switch
    {
        AccessoryDimensionSource.WindowWidth => 1000m + value,
        AccessoryDimensionSource.WindowHeight => 1400m + value,
        _ => value
    };

    /// <summary>
    /// Costruttore del ViewModel accessori.
    /// </summary>
    /// <param name="service">Servizio applicativo accessori.</param>
    /// <param name="articleService">Servizio applicativo articoli.</param>
    public AccessoriesViewModel(AccessoryService service, ArticleService articleService)
    {
        this.service = service;
        this.articleService = articleService;
    }

    /// <summary>
    /// Ricarica la lista degli accessori e degli articoli.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        var list = await service.ListAsync(ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in list)
        {
            Items.Add(item);
        }

        var articles = await articleService.ListAsync(null, false, CancellationToken.None);
        Articles.Clear();
        foreach (var article in articles)
        {
            Articles.Add(article);
        }
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnSelectedQuantityModeChanged(QuantityMode value) => OnPropertyChanged(nameof(QuantityModeHelp));

    partial void OnWidthSourceChanged(AccessoryDimensionSource value)
    {
        OnPropertyChanged(nameof(SizeExample));
        OnPropertyChanged(nameof(WidthValueLabel));
    }

    partial void OnHeightSourceChanged(AccessoryDimensionSource value)
    {
        OnPropertyChanged(nameof(SizeExample));
        OnPropertyChanged(nameof(HeightValueLabel));
    }

    partial void OnWidthCorrectionMmChanged(decimal? value) => OnPropertyChanged(nameof(SizeExample));

    partial void OnHeightCorrectionMmChanged(decimal? value) => OnPropertyChanged(nameof(SizeExample));

    partial void OnDepthMmChanged(decimal? value) => OnPropertyChanged(nameof(SizeExample));

    partial void OnSelectedItemChanged(Accessory? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            SelectedCategory = value.Category;
            SelectedQuantityMode = value.QuantityMode;
            FixedQuantity = value.FixedQuantity;
            WidthSource = value.WidthSource;
            HeightSource = value.HeightSource;
            WidthCorrectionMm = value.WidthCorrectionMm;
            HeightCorrectionMm = value.HeightCorrectionMm;
            DepthMm = value.DepthMm;
            CostAmount = value.CostAmount;
            SelectedCostUnit = value.CostUnit;
            SelectedArticle = value.ArticleId is not null
                ? Articles.FirstOrDefault(a => a.Id == value.ArticleId)
                : null;
            IsEditingExisting = true;
        }
        else
        {
            SelectedArticle = null;
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo accessorio.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        SelectedCategory = AccessoryCategory.Other;
        SelectedQuantityMode = QuantityMode.Fixed;
        FixedQuantity = 1m;
        WidthSource = AccessoryDimensionSource.WindowWidth;
        HeightSource = AccessoryDimensionSource.WindowHeight;
        WidthCorrectionMm = 0m;
        HeightCorrectionMm = 0m;
        DepthMm = null;
        CostAmount = 0m;
        SelectedCostUnit = CostUnit.PerPiece;
        SelectedArticle = null;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Azzera il collegamento all'articolo.
    /// </summary>
    [RelayCommand]
    private void ClearArticle()
    {
        SelectedArticle = null;
    }

    /// <summary>
    /// Salva l'accessorio (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var articleId = SelectedArticle?.Id;
            var depth = DepthMm is > 0 ? DepthMm : null;

            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(
                    SelectedItem.Id, Code, Name, SelectedCategory,
                    SelectedQuantityMode, FixedQuantity ?? 0m, articleId,
                    WidthSource, WidthCorrectionMm ?? 0m,
                    HeightSource, HeightCorrectionMm ?? 0m, depth,
                    SelectedCostUnit, CostAmount ?? 0m, CancellationToken.None);
            }
            else
            {
                await service.CreateAsync(
                    Code, Name, SelectedCategory,
                    SelectedQuantityMode, FixedQuantity ?? 0m, articleId,
                    WidthSource, WidthCorrectionMm ?? 0m,
                    HeightSource, HeightCorrectionMm ?? 0m, depth,
                    SelectedCostUnit, CostAmount ?? 0m, CancellationToken.None);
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
    /// Attiva o disattiva l'accessorio selezionato.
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
    /// Elimina l'accessorio selezionato.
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
            await service.DeleteAsync(SelectedItem.Id, CancellationToken.None);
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
