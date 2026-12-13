using System.Collections.ObjectModel;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei listini di vendita.
/// </summary>
public partial class PriceListsViewModel : ViewModelBase, ILoadablePage
{
    private readonly PriceListService service;
    private readonly OpeningTypeService openingTypeService;
    private readonly ProfileSystemService profileSystemService;
    private readonly ErpSerramenti.Application.Catalog.FinishService finishService;
    private readonly ErpSerramenti.Application.Catalog.GlassService glassService;
    private readonly AccessoryService accessoryService;
    private readonly OptionGroupService optionGroupService;

    private IReadOnlyList<OpeningType> openingTypes = [];
    private IReadOnlyList<ProfileSystem> systems = [];

    /// <summary>
    /// Opzioni per il tipo di tabella prezzi.
    /// </summary>
    public IReadOnlyList<PriceTableMode> TableModes { get; } = Enum.GetValues<PriceTableMode>();

    /// <summary>
    /// Opzioni per il tipo di maggiorazione.
    /// </summary>
    public IReadOnlyList<SurchargeKind> SurchargeKinds { get; } = Enum.GetValues<SurchargeKind>();

    /// <summary>
    /// Elenco delle forme finestra disponibili per la maggiorazione.
    /// </summary>
    public static IReadOnlyList<WindowShape> SurchargeShapes { get; } = [WindowShape.Slanted, WindowShape.RoundArch, WindowShape.SegmentalArch];

    /// <summary>Forma scelta per la maggiorazione.</summary>
    [ObservableProperty]
    private WindowShape selectedSurchargeShape = WindowShape.Slanted;

    /// <summary>
    /// Indica se il tipo di maggiorazione selezionato è "Forma".
    /// </summary>
    public bool IsShapeSurcharge => SelectedSurchargeKind == SurchargeKind.Shape;

    /// <summary>
    /// Indica se il campo "Id elemento" deve essere visibile (nascosto per la forma).
    /// </summary>
    public bool IsItemIdVisible => !IsShapeSurcharge;

    partial void OnSelectedSurchargeKindChanged(SurchargeKind value)
    {
        OnPropertyChanged(nameof(IsShapeSurcharge));
        OnPropertyChanged(nameof(IsItemIdVisible));
        RefreshSurchargeTargets();

        if (value == SurchargeKind.Shape)
        {
            SurchargeItemId = (int)SelectedSurchargeShape;
        }
    }

    partial void OnSelectedSurchargeShapeChanged(WindowShape value)
    {
        if (IsShapeSurcharge)
        {
            SurchargeItemId = (int)value;
        }
    }

    /// <summary>
    /// Opzioni per la modalità di maggiorazione.
    /// </summary>
    public IReadOnlyList<SurchargeMode> SurchargeModes { get; } = Enum.GetValues<SurchargeMode>();

    /// <summary>
    /// Lista dei listini visualizzati.
    /// </summary>
    public ObservableCollection<PriceList> Items { get; } = [];

    /// <summary>
    /// Tipologie apertura disponibili.
    /// </summary>
    public ObservableCollection<OpeningType> OpeningTypeItems { get; } = [];

    /// <summary>
    /// Sistemi profili disponibili.
    /// </summary>
    public ObservableCollection<ProfileSystem> SystemItems { get; } = [];

    /// <summary>
    /// Tabelle del listino selezionato.
    /// </summary>
    public ObservableCollection<PriceTable> TableItems { get; } = [];

    /// <summary>
    /// Celle della tabella selezionata.
    /// </summary>
    public ObservableCollection<PriceCell> CellItems { get; } = [];

    /// <summary>
    /// Maggiorazioni del listino selezionato.
    /// </summary>
    public ObservableCollection<Surcharge> SurchargeItems { get; } = [];

    /// <summary>
    /// Listino selezionato.
    /// </summary>
    [ObservableProperty]
    private PriceList? selectedItem;

    /// <summary>
    /// Tabella prezzi selezionata.
    /// </summary>
    [ObservableProperty]
    private PriceTable? selectedTable;

    /// <summary>
    /// Cella selezionata.
    /// </summary>
    [ObservableProperty]
    private PriceCell? selectedCell;

    /// <summary>
    /// Indica se mostrare anche i listini disattivati.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice del listino.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome del listino.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Data di validità del listino.
    /// </summary>
    [ObservableProperty]
    private DateTime? validFrom;

    /// <summary>
    /// Note del listino.
    /// </summary>
    [ObservableProperty]
    private string? notes;

    /// <summary>
    /// Indica se si sta modificando un listino esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Messaggio di errore.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Tipologia apertura selezionata per aggiungere una tabella.
    /// </summary>
    [ObservableProperty]
    private OpeningType? selectedOpeningType;

    /// <summary>
    /// Sistema profili selezionato per aggiungere una tabella.
    /// </summary>
    [ObservableProperty]
    private ProfileSystem? selectedSystem;

    /// <summary>
    /// Modalità tabella selezionata.
    /// </summary>
    [ObservableProperty]
    private PriceTableMode selectedTableMode;

    /// <summary>
    /// Prezzo al metro quadro per la tabella PerSquareMeter.
    /// </summary>
    [ObservableProperty]
    private decimal? tablePricePerSquareMeter;

    /// <summary>
    /// Metri quadri minimi per la tabella PerSquareMeter.
    /// </summary>
    [ObservableProperty]
    private decimal? tableMinimumSquareMeters;

    /// <summary>
    /// Larghezza cella in millimetri.
    /// </summary>
    [ObservableProperty]
    private int? cellWidthMm;

    /// <summary>
    /// Altezza cella in millimetri.
    /// </summary>
    [ObservableProperty]
    private int? cellHeightMm;

    /// <summary>
    /// Prezzo della cella.
    /// </summary>
    [ObservableProperty]
    private decimal? cellPrice;

    /// <summary>
    /// Tipo di maggiorazione selezionato.
    /// </summary>
    [ObservableProperty]
    private SurchargeKind selectedSurchargeKind;

    /// <summary>
    /// Id elemento per la maggiorazione.
    /// </summary>
    [ObservableProperty]
    private int surchargeItemId;

    /// <summary>
    /// Modalità maggiorazione selezionata.
    /// </summary>
    [ObservableProperty]
    private SurchargeMode selectedSurchargeMode;

    /// <summary>
    /// Importo della maggiorazione.
    /// </summary>
    [ObservableProperty]
    private decimal surchargeAmount;

    /// <summary>
    /// Indica se la tabella selezionata è in modalità Grid.
    /// </summary>
    public bool IsGrid => SelectedTable?.Mode == PriceTableMode.Grid;

    /// <summary>
    /// Indica se la tabella selezionata è in modalità PerSquareMeter.
    /// </summary>
    public bool IsPerSquareMeter => SelectedTable?.Mode == PriceTableMode.PerSquareMeter;

    /// <summary>
    /// Costruttore del ViewModel listini prezzi.
    /// </summary>
    public PriceListsViewModel(
        PriceListService service,
        OpeningTypeService openingTypeService,
        ProfileSystemService profileSystemService,
        ErpSerramenti.Application.Catalog.FinishService finishService,
        ErpSerramenti.Application.Catalog.GlassService glassService,
        AccessoryService accessoryService,
        OptionGroupService optionGroupService)
    {
        this.finishService = finishService;
        this.glassService = glassService;
        this.accessoryService = accessoryService;
        this.optionGroupService = optionGroupService;
        this.service = service;
        this.openingTypeService = openingTypeService;
        this.profileSystemService = profileSystemService;
    }

    /// <summary>
    /// Ricarica la lista dei listini.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        openingTypes = await openingTypeService.ListAsync(false, CancellationToken.None);
        systems = await profileSystemService.ListAsync(null, false, CancellationToken.None);

        OpeningTypeItems.Clear();
        foreach (var ot in openingTypes) OpeningTypeItems.Add(ot);

        SystemItems.Clear();
        foreach (var s in systems) SystemItems.Add(s);

        var list = await service.ListAsync(ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in list) Items.Add(item);

        await LoadSurchargeTargetsAsync();
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnSelectedItemChanged(PriceList? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            ValidFrom = value.ValidFrom.ToDateTime(new TimeOnly(0, 0));
            Notes = value.Notes;
            IsEditingExisting = true;
            RefreshTables(value);
            RefreshSurcharges(value);
        }
        else
        {
            TableItems.Clear();
            RebuildTableRows();
            CellItems.Clear();
            SurchargeItems.Clear();
            RebuildSurchargeRows();
        }
    }

    partial void OnSelectedTableChanged(PriceTable? value)
    {
        OnPropertyChanged(nameof(IsGrid));
        OnPropertyChanged(nameof(IsPerSquareMeter));

        if (value is not null)
        {
            TablePricePerSquareMeter = value.PricePerSquareMeter;
            TableMinimumSquareMeters = value.MinimumSquareMeters;
            CellItems.Clear();
            foreach (var c in value.Cells) CellItems.Add(c);
        }
        else
        {
            CellItems.Clear();
        }
    }

    partial void OnSelectedCellChanged(PriceCell? value)
    {
        if (value is not null)
        {
            CellWidthMm = value.WidthMm;
            CellHeightMm = value.HeightMm;
            CellPrice = value.Price;
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo listino.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        ValidFrom = DateTime.Today;
        Notes = null;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Salva il listino (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var dateOnly = ValidFrom.HasValue ? DateOnly.FromDateTime(ValidFrom.Value) : DateOnly.FromDateTime(DateTime.Today);

            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(SelectedItem.Id, Code, Name, dateOnly, Notes, CancellationToken.None);
            }
            else
            {
                await service.CreateAsync(Code, Name, dateOnly, Notes, CancellationToken.None);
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
    /// Attiva o disattiva il listino selezionato.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is null) return;
        await service.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, CancellationToken.None);
        await LoadAsync();
    }

    /// <summary>
    /// Elimina il listino selezionato.
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem is null) return;
        try
        {
            await service.DeleteAsync(SelectedItem.Id, CancellationToken.None);
            await LoadAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Aggiunge una tabella prezzi al listino selezionato.
    /// </summary>
    [RelayCommand]
    private async Task AddTableAsync()
    {
        if (SelectedItem is null || SelectedOpeningType is null) return;
        try
        {
            var systemId = SelectedSystem?.Id;
            var openingTypeId = SelectedOpeningType.Id;
            var existing = TableItems.FirstOrDefault(t => t.OpeningTypeId == openingTypeId && t.SystemId == systemId);
            if (existing is not null)
            {
                // La tabella c'è già: la seleziono così si vede subito dove compilarla.
                SelectTable(existing);
                ErrorMessage = "Questa tabella esiste già: l'ho selezionata, la trovi qui sotto.";
                return;
            }

            await service.EditAsync(SelectedItem.Id, l => l.AddTable(openingTypeId, systemId, SelectedTableMode), CancellationToken.None);
            await ReloadSelectedAsync();
            SelectTable(TableItems.FirstOrDefault(t => t.OpeningTypeId == openingTypeId && t.SystemId == systemId));
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Rimuove la tabella prezzi selezionata.
    /// </summary>
    [RelayCommand]
    private async Task RemoveTableAsync()
    {
        if (SelectedItem is null || SelectedTable is null) return;
        try
        {
            var tableId = SelectedTable.Id;
            await service.EditAsync(SelectedItem.Id, l => l.RemoveTable(tableId), CancellationToken.None);
            await ReloadSelectedAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Salva il prezzo al metro quadro della tabella selezionata.
    /// </summary>
    [RelayCommand]
    private async Task SaveSquareMeterPriceAsync()
    {
        if (SelectedItem is null || SelectedTable is null) return;
        try
        {
            var tableId = SelectedTable.Id;
            var price = TablePricePerSquareMeter ?? 0m;
            var min = TableMinimumSquareMeters ?? 0m;
            await service.EditAsync(SelectedItem.Id, l =>
            {
                var t = l.Tables.First(x => x.Id == tableId);
                t.SetSquareMeterPrice(price, min);
            }, CancellationToken.None);
            await ReloadSelectedAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Imposta la cella nella tabella Grid selezionata.
    /// </summary>
    [RelayCommand]
    private async Task SetCellAsync()
    {
        if (SelectedItem is null || SelectedTable is null) return;
        if (CellWidthMm is null or <= 0 || CellHeightMm is null or <= 0) return;
        try
        {
            var tableId = SelectedTable.Id;
            var w = CellWidthMm.Value;
            var h = CellHeightMm.Value;
            var p = CellPrice ?? 0m;
            await service.EditAsync(SelectedItem.Id, l =>
            {
                var t = l.Tables.First(x => x.Id == tableId);
                t.SetCell(w, h, p);
            }, CancellationToken.None);
            await ReloadSelectedAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Rimuove la cella selezionata dalla tabella Grid.
    /// </summary>
    [RelayCommand]
    private async Task RemoveCellAsync()
    {
        if (SelectedItem is null || SelectedTable is null || SelectedCell is null) return;
        try
        {
            var tableId = SelectedTable.Id;
            var w = SelectedCell.WidthMm;
            var h = SelectedCell.HeightMm;
            await service.EditAsync(SelectedItem.Id, l =>
            {
                var t = l.Tables.First(x => x.Id == tableId);
                t.RemoveCell(w, h);
            }, CancellationToken.None);
            await ReloadSelectedAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Imposta la maggiorazione nel listino selezionato.
    /// </summary>
    [RelayCommand]
    private async Task SetSurchargeAsync()
    {
        if (SelectedItem is null) return;
        if (SelectedSurchargeTarget is null)
        {
            ErrorMessage = "Scegli l'elemento a cui applicare la maggiorazione.";
            return;
        }
        try
        {
            var kind = SelectedSurchargeKind;
            var itemId = SurchargeItemId;
            var mode = SelectedSurchargeMode;
            var amount = SurchargeAmount;
            await service.EditAsync(SelectedItem.Id, l => l.SetSurcharge(kind, itemId, mode, amount), CancellationToken.None);
            await ReloadSelectedAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Rimuove la maggiorazione dal listino selezionato.
    /// </summary>
    [RelayCommand]
    private async Task RemoveSurchargeAsync()
    {
        if (SelectedItem is null) return;
        try
        {
            var kind = SelectedSurchargeKind;
            var itemId = SurchargeItemId;
            await service.EditAsync(SelectedItem.Id, l => l.RemoveSurcharge(kind, itemId), CancellationToken.None);
            await ReloadSelectedAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private void RefreshTables(PriceList list)
    {
        TableItems.Clear();
        foreach (var t in list.Tables) TableItems.Add(t);
        RebuildTableRows();
    }

    private void RefreshSurcharges(PriceList list)
    {
        SurchargeItems.Clear();
        foreach (var s in list.Surcharges) SurchargeItems.Add(s);
        RebuildSurchargeRows();
    }

    private async Task ReloadSelectedAsync()
    {
        if (SelectedItem is null) return;
        var tableId = SelectedTable?.Id;
        var list = await service.GetAsync(SelectedItem.Id, CancellationToken.None);
        if (list is null) return;

        var idx = Items.IndexOf(SelectedItem);
        if (idx >= 0) Items[idx] = list;
        SelectedItem = list;

        if (tableId.HasValue)
        {
            var match = TableItems.FirstOrDefault(t => t.Id == tableId.Value);
            if (match is not null) SelectTable(match);
        }
    }
}
