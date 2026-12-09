using ErpSerramenti.Domain.Profiles;
using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei set di regole di ferramenta.
/// </summary>
public partial class HardwareRuleSetsViewModel : ViewModelBase, ILoadablePage
{
    private readonly HardwareRuleSetService service;
    private readonly OpeningTypeService openingTypeService;
    private readonly KitService kitService;
    private readonly ArticleService articleService;
    private readonly ProfileSystemService profileSystemService;

    /// <summary>
    /// Collezione dei set di regole visualizzati.
    /// </summary>
    public ObservableCollection<HardwareRuleSet> Items { get; } = [];

    /// <summary>
    /// Liste di supporto per le ComboBox.
    /// </summary>
    public ObservableCollection<OpeningType> OpeningTypes { get; } = [];
    public ObservableCollection<ProfileSystem> ProfileSystems { get; } = [];
    public ObservableCollection<Article> Articles { get; } = [];
    public ObservableCollection<Kit> Kits { get; } = [];
    public IReadOnlyList<HandSide> HandSides { get; } = Enum.GetValues<HandSide>();

    /// <summary>
    /// Set di regole selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private HardwareRuleSet? selectedItem;

    /// <summary>
    /// Indica se mostrare anche i set disattivati.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice del set in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome del set in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Tipologia di apertura selezionata.
    /// </summary>
    [ObservableProperty]
    private OpeningType? selectedOpeningType;

    /// <summary>
    /// Sistema di profili selezionato (opzionale).
    /// </summary>
    [ObservableProperty]
    private ProfileSystem? selectedProfileSystem;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un set esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    // --- Regole ---

    /// <summary>
    /// Regole del set selezionato.
    /// </summary>
    public ObservableCollection<HardwareRule> Rules { get; } = [];

    /// <summary>
    /// Articolo selezionato per la nuova regola.
    /// </summary>
    [ObservableProperty]
    private Article? selectedArticle;

    /// <summary>
    /// Kit selezionato per la nuova regola.
    /// </summary>
    [ObservableProperty]
    private Kit? selectedKit;

    /// <summary>
    /// Quantità per la nuova regola.
    /// </summary>
    [ObservableProperty]
    private decimal? ruleQuantity = 1m;

    /// <summary>
    /// Indice anta per la nuova regola (null = tutte).
    /// </summary>
    [ObservableProperty]
    private int? ruleSashIndex;

    /// <summary>
    /// Fianco di apertura per la nuova regola.
    /// </summary>
    [ObservableProperty]
    private HandSide ruleSide = HandSide.None;

    /// <summary>
    /// Larghezza minima (mm) per il range della nuova regola.
    /// </summary>
    [ObservableProperty]
    private int? ruleMinWidthMm;

    /// <summary>
    /// Larghezza massima (mm) per il range della nuova regola.
    /// </summary>
    [ObservableProperty]
    private int? ruleMaxWidthMm;

    /// <summary>
    /// Altezza minima (mm) per il range della nuova regola.
    /// </summary>
    [ObservableProperty]
    private int? ruleMinHeightMm;

    /// <summary>
    /// Altezza massima (mm) per il range della nuova regola.
    /// </summary>
    [ObservableProperty]
    private int? ruleMaxHeightMm;

    /// <summary>
    /// Regola selezionata per la rimozione.
    /// </summary>
    [ObservableProperty]
    private HardwareRule? selectedRule;

    /// <summary>
    /// Costruttore del ViewModel set di regole ferramenta.
    /// </summary>
    public HardwareRuleSetsViewModel(
        HardwareRuleSetService service,
        OpeningTypeService openingTypeService,
        KitService kitService,
        ArticleService articleService,
        ProfileSystemService profileSystemService)
    {
        this.service = service;
        this.openingTypeService = openingTypeService;
        this.kitService = kitService;
        this.articleService = articleService;
        this.profileSystemService = profileSystemService;
    }

    /// <summary>
    /// Ricarica la lista dei set di regole.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        // Senza le liste di supporto i menu tipologia, sistema, articolo e kit restano vuoti.
        await LoadLookupsAsync();
        var list = await service.ListAsync(ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in list)
        {
            Items.Add(item);
        }
    }

    /// <summary>
    /// Carica le liste di supporto (tipologie, sistemi, articoli, kit).
    /// </summary>
    [RelayCommand]
    private async Task LoadLookupsAsync()
    {
        var openings = await openingTypeService.ListAsync(false, CancellationToken.None);
        OpeningTypes.Clear();
        foreach (var o in openings) OpeningTypes.Add(o);

        var systems = await profileSystemService.ListAsync(null, false, CancellationToken.None);
        ProfileSystems.Clear();
        foreach (var s in systems) ProfileSystems.Add(s);

        var articles = await articleService.ListAsync(null, false, CancellationToken.None);
        Articles.Clear();
        foreach (var a in articles) Articles.Add(a);

        var kits = await kitService.ListAsync(false, CancellationToken.None);
        Kits.Clear();
        foreach (var k in kits) Kits.Add(k);
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnSelectedItemChanged(HardwareRuleSet? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            SelectedOpeningType = OpeningTypes.FirstOrDefault(o => o.Id == value.OpeningTypeId);
            SelectedProfileSystem = value.SystemId.HasValue
                ? ProfileSystems.FirstOrDefault(s => s.Id == value.SystemId.Value)
                : null;
            IsEditingExisting = true;
            RefreshRules(value);
        }
        else
        {
            Rules.Clear();
        }
    }

    private void RefreshRules(HardwareRuleSet ruleSet)
    {
        Rules.Clear();
        foreach (var r in ruleSet.Rules.OrderBy(r => r.Sequence))
        {
            Rules.Add(r);
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo set di regole.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        SelectedOpeningType = null;
        SelectedProfileSystem = null;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
        Rules.Clear();
    }

    /// <summary>
    /// Salva il set di regole (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (SelectedOpeningType is null)
            {
                ErrorMessage = "Selezionare una tipologia di apertura.";
                return;
            }

            var openingTypeId = SelectedOpeningType.Id;
            var systemId = SelectedProfileSystem?.Id;

            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(SelectedItem.Id, Code, Name, openingTypeId, systemId, CancellationToken.None);
            }
            else
            {
                await service.CreateAsync(Code, Name, openingTypeId, systemId, CancellationToken.None);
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
    /// Attiva o disattiva il set selezionato.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is null) return;
        await service.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, CancellationToken.None);
        await LoadAsync();
    }

    /// <summary>
    /// Elimina il set selezionato.
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem is null) return;
        await service.DeleteAsync(SelectedItem.Id, CancellationToken.None);
        SelectedItem = null;
        await LoadAsync();
    }

    /// <summary>
    /// Azzera il sistema di profili (applicabile a tutti i sistemi).
    /// </summary>
    [RelayCommand]
    private void ClearSystem()
    {
        SelectedProfileSystem = null;
    }

    /// <summary>
    /// Aggiunge una regola al set selezionato.
    /// </summary>
    [RelayCommand]
    private async Task AddRuleAsync()
    {
        if (SelectedItem is null)
        {
            ErrorMessage = "Selezionare un set prima di aggiungere regole.";
            return;
        }

        try
        {
            var range = new SizeRange(RuleMinWidthMm, RuleMaxWidthMm, RuleMinHeightMm, RuleMaxHeightMm);
            var articleId = SelectedArticle?.Id;
            var kitId = SelectedKit?.Id;

            await service.EditAsync(SelectedItem.Id, s =>
                s.AddRule(articleId, kitId, RuleQuantity ?? 1m, RuleSashIndex, RuleSide, range, null),
                CancellationToken.None);

            var updated = await service.GetAsync(SelectedItem.Id, CancellationToken.None);
            if (updated is not null)
            {
                RefreshRules(updated);
            }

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
    /// Rimuove la regola selezionata dal set.
    /// </summary>
    [RelayCommand]
    private async Task RemoveRuleAsync()
    {
        if (SelectedItem is null || SelectedRule is null) return;

        try
        {
            var ruleId = SelectedRule.Id;
            await service.EditAsync(SelectedItem.Id, s => s.RemoveRule(ruleId), CancellationToken.None);

            var updated = await service.GetAsync(SelectedItem.Id, CancellationToken.None);
            if (updated is not null)
            {
                RefreshRules(updated);
            }

            SelectedRule = null;
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
