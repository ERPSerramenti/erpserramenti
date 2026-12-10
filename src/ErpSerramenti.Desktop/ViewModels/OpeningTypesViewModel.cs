using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Desktop.Drawing;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Scelta vetro per la tipologia.
/// </summary>
public sealed record GlassChoice(int? Id, string Label);

/// <summary>
/// Riga anta nella lista delle aperture di una zona.
/// </summary>
public sealed record ZoneOpeningRow(int Position, int OpeningId, string Label);

/// <summary>
/// Scelta per l'indice di sovrapposizione.
/// </summary>
public sealed record OverlapChoice(int? Index, string Label);

/// <summary>
/// ViewModel per la gestione delle tipologie di aperture con editor delle zone del telaio.
/// </summary>
public partial class OpeningTypesViewModel : ViewModelBase, ILoadablePage
{
    private readonly OpeningTypeService service;
    private readonly OpeningService openingService;
    private readonly GlassService glassService;

    [ObservableProperty]
    private string code = "";
    [ObservableProperty]
    private string name = "";
    [ObservableProperty]
    private OpeningCategory category;
    [ObservableProperty]
    private decimal? minWidthMm = 300;
    [ObservableProperty]
    private decimal? maxWidthMm = 3000;
    [ObservableProperty]
    private decimal? minHeightMm = 300;
    [ObservableProperty]
    private decimal? maxHeightMm = 3000;
    private FrameZone layout = FrameZone.Leaf();
    private Dictionary<int, Opening> openingsById = new();
    private bool refreshing;

    [ObservableProperty]
    private OpeningType? selectedItem;

    [ObservableProperty]
    private bool showInactive;

    [ObservableProperty]
    private GlassChoice? selectedGlass;

    [ObservableProperty]
    private string? selectedZonePath = "";

    [ObservableProperty]
    private ZoneOpeningRow? selectedZoneOpening;

    [ObservableProperty]
    private OverlapChoice? selectedOverlap;

    [ObservableProperty]
    private decimal? zoneWeight;

    [ObservableProperty]
    private Opening? openingToAdd;

    [ObservableProperty]
    private bool isLeafSelected;

    [ObservableProperty]
    private bool canEditWeight;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private bool isEditingExisting;

    [ObservableProperty]
    private string zoneDescription = "";

    [ObservableProperty]
    private string layoutSummary = "";

    [ObservableProperty]
    private WindowGeometry? previewGeometry;

    public ObservableCollection<OpeningType> Items { get; } = new();
    public ObservableCollection<GlassChoice> GlassChoices { get; } = new();
    public ObservableCollection<Opening> AvailableOpenings { get; } = new();
    public ObservableCollection<ZoneOpeningRow> ZoneOpenings { get; } = new();
    public ObservableCollection<OverlapChoice> OverlapChoices { get; } = new();
    public IReadOnlyList<OpeningCategory> Categories { get; } = Enum.GetValues<OpeningCategory>();

    public OpeningTypesViewModel(
        OpeningTypeService service,
        OpeningService openingService,
        GlassService glassService)
    {
        this.service = service;
        this.openingService = openingService;
        this.glassService = glassService;
    }

    /// <summary>
    /// Carica i dati iniziali: aperture, vetri e tipologie.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            ErrorMessage = null;
            StatusMessage = null;

            var openings = await openingService.ListAsync(true, CancellationToken.None);
            openingsById = openings.ToDictionary(o => o.Id);

            var glasses = await glassService.ListAsync(false, CancellationToken.None);
            GlassChoices.Clear();
            GlassChoices.Add(new GlassChoice(null, "Nessun vetro proposto"));
            foreach (var g in glasses)
                GlassChoices.Add(new GlassChoice(g.Id, g.Description));

            var types = await service.ListAsync(ShowInactive, CancellationToken.None);
            var selectedId = SelectedItem?.Id;
            Items.Clear();
            foreach (var t in types)
                Items.Add(t);

            if (selectedId.HasValue)
                SelectedItem = Items.FirstOrDefault(t => t.Id == selectedId.Value);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Errore nel caricamento: {ex.Message}";
        }
    }

    /// <summary>
    /// Ricarica solo le aperture (es. dopo averne creata una nella scheda Aperture),
    /// senza perdere la tipologia che si sta disegnando.
    /// </summary>
    public async Task RefreshOpeningsAsync()
    {
        try
        {
            var openings = await openingService.ListAsync(true, CancellationToken.None);
            openingsById = openings.ToDictionary(o => o.Id);
            RefreshAvailableOpenings();
            RefreshZone();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Errore nel caricamento delle aperture: {ex.Message}";
        }
    }

    partial void OnSelectedItemChanged(OpeningType? value)
    {
        if (value is null) return;

        Code = value.Code;
        Name = value.Name;
        Category = value.Category;
        MinWidthMm = value.MinWidthMm;
        MaxWidthMm = value.MaxWidthMm;
        MinHeightMm = value.MinHeightMm;
        MaxHeightMm = value.MaxHeightMm;
        layout = value.Layout.Clone();
        IsEditingExisting = true;
        SelectedZonePath = "";

        SelectedGlass = GlassChoices.FirstOrDefault(g => g.Id == value.DefaultGlassId)
                        ?? GlassChoices.FirstOrDefault();

        RefreshAvailableOpenings();
        RefreshZone();
    }

    /// <summary>
    /// Crea una nuova tipologia vuota.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = "";
        Name = "";
        Category = OpeningCategory.Window;
        MinWidthMm = 300;
        MaxWidthMm = 3000;
        MinHeightMm = 300;
        MaxHeightMm = 3000;
        layout = FrameZone.Leaf();
        SelectedItem = null;
        IsEditingExisting = false;
        SelectedZonePath = "";
        SelectedGlass = GlassChoices.FirstOrDefault();
        ErrorMessage = null;
        StatusMessage = null;
        RefreshAvailableOpenings();
        RefreshZone();
    }

    /// <summary>
    /// Salva la tipologia corrente (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ErrorMessage = null;
            StatusMessage = null;

            int typeId;
            if (!IsEditingExisting)
            {
                var created = await service.CreateAsync(
                    Code, Name, Category,
                    (int)(MinWidthMm ?? 300), (int)(MaxWidthMm ?? 3000),
                    (int)(MinHeightMm ?? 300), (int)(MaxHeightMm ?? 3000),
                    CancellationToken.None);
                typeId = created.Id;
            }
            else
            {
                typeId = SelectedItem!.Id;
            }

            await service.UpdateAsync(
                typeId, Code, Name, Category,
                (int)(MinWidthMm ?? 300), (int)(MaxWidthMm ?? 3000),
                (int)(MinHeightMm ?? 300), (int)(MaxHeightMm ?? 3000),
                SelectedGlass?.Id,
                CancellationToken.None);

            await service.SetLayoutAsync(typeId, layout, CancellationToken.None);

            await LoadAsync();
            SelectedItem = Items.FirstOrDefault(t => t.Id == typeId);
            StatusMessage = "Tipologia salvata.";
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
    /// Attiva o disattiva la tipologia selezionata.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is null) return;
        try
        {
            ErrorMessage = null;
            await service.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, CancellationToken.None);
            await LoadAsync();
            SelectedItem = Items.FirstOrDefault(t => t.Id == SelectedItem.Id);
            StatusMessage = "Stato aggiornato.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Elimina la tipologia selezionata.
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem is null) return;
        try
        {
            ErrorMessage = null;
            await service.DeleteAsync(SelectedItem.Id, CancellationToken.None);
            await LoadAsync();
            StatusMessage = "Tipologia eliminata.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Divide la zona selezionata con un piantone verticale.
    /// </summary>
    [RelayCommand]
    private void SplitVertical()
    {
        var zone = SelectedZone;
        if (zone is null) return;

        if (zone.Kind == ZoneKind.Leaf)
        {
            var firstChild = zone.Clone();
            var secondChild = FrameZone.Leaf();
            zone.Kind = ZoneKind.Mullions;
            zone.Children = new List<FrameZone> { firstChild, secondChild };
            zone.OpeningIds.Clear();
            zone.OverlappingIndex = null;
            SelectedZonePath = string.IsNullOrEmpty(SelectedZonePath) ? "0" : SelectedZonePath + ".0";
        }
        else if (zone.Kind == ZoneKind.Mullions)
        {
            zone.Children.Add(FrameZone.Leaf());
        }
        else
        {
            var wrapped = zone.Clone();
            var leaf = FrameZone.Leaf();
            zone.Kind = ZoneKind.Mullions;
            zone.Children = new List<FrameZone> { wrapped, leaf };
            zone.OpeningIds.Clear();
            zone.OverlappingIndex = null;
            SelectedZonePath = string.IsNullOrEmpty(SelectedZonePath) ? "0" : SelectedZonePath + ".0";
        }

        Changed();
    }

    /// <summary>
    /// Divide la zona selezionata con un traverso orizzontale.
    /// </summary>
    [RelayCommand]
    private void SplitHorizontal()
    {
        var zone = SelectedZone;
        if (zone is null) return;

        if (zone.Kind == ZoneKind.Leaf)
        {
            var firstChild = zone.Clone();
            var secondChild = FrameZone.Leaf();
            zone.Kind = ZoneKind.Transoms;
            zone.Children = new List<FrameZone> { firstChild, secondChild };
            zone.OpeningIds.Clear();
            zone.OverlappingIndex = null;
            SelectedZonePath = string.IsNullOrEmpty(SelectedZonePath) ? "0" : SelectedZonePath + ".0";
        }
        else if (zone.Kind == ZoneKind.Transoms)
        {
            zone.Children.Add(FrameZone.Leaf());
        }
        else
        {
            var wrapped = zone.Clone();
            var leaf = FrameZone.Leaf();
            zone.Kind = ZoneKind.Transoms;
            zone.Children = new List<FrameZone> { wrapped, leaf };
            zone.OpeningIds.Clear();
            zone.OverlappingIndex = null;
            SelectedZonePath = string.IsNullOrEmpty(SelectedZonePath) ? "0" : SelectedZonePath + ".0";
        }

        Changed();
    }

    /// <summary>
    /// Rimuove la divisione della zona selezionata o della zona padre.
    /// </summary>
    [RelayCommand]
    private void RemoveDivision()
    {
        var zone = SelectedZone;
        string path = SelectedZonePath ?? "";

        if (zone is null || zone.Kind == ZoneKind.Leaf)
        {
            path = ParentPath(path);
            zone = layout.FindByPath(path) ?? layout;
        }

        if (zone.Kind == ZoneKind.Leaf) return;

        var allIds = zone.AllOpeningIds().ToList();
        zone.Kind = ZoneKind.Leaf;
        zone.Children.Clear();
        zone.OpeningIds.Clear();
        zone.OpeningIds.AddRange(allIds);
        zone.OverlappingIndex = null;
        SelectedZonePath = path;
        Changed();
    }

    /// <summary>
    /// Aggiunge un'anta alla zona foglia selezionata.
    /// </summary>
    [RelayCommand]
    private void AddOpening()
    {
        var zone = SelectedZone;
        if (zone is null) return;

        if (zone.Kind != ZoneKind.Leaf)
        {
            ErrorMessage = "Scegli una zona senza divisioni per aggiungere un'anta.";
            return;
        }

        if (OpeningToAdd is null) return;

        zone.OpeningIds.Add(OpeningToAdd.Id);
        Changed();
    }

    /// <summary>
    /// Rimuove l'anta selezionata dalla zona foglia.
    /// </summary>
    [RelayCommand]
    private void RemoveOpening()
    {
        if (SelectedZoneOpening is null) return;
        var zone = SelectedZone;
        if (zone is null || zone.Kind != ZoneKind.Leaf) return;

        var pos = SelectedZoneOpening.Position;
        if (pos >= 0 && pos < zone.OpeningIds.Count)
        {
            zone.OpeningIds.RemoveAt(pos);
            if (pos < zone.SashGrids.Count)
                zone.SashGrids.RemoveAt(pos);
            if (zone.OverlappingIndex.HasValue && zone.OverlappingIndex.Value >= zone.OpeningIds.Count)
                zone.OverlappingIndex = null;
        }

        Changed();
    }

    /// <summary>
    /// Svuota la zona foglia rendendola vetro fisso.
    /// </summary>
    [RelayCommand]
    private void ClearZone()
    {
        var zone = SelectedZone;
        if (zone is null || zone.Kind != ZoneKind.Leaf) return;

        zone.OpeningIds.Clear();
        zone.SashGrids.Clear();
        zone.OverlappingIndex = null;
        Changed();
    }

    partial void OnSelectedOverlapChanged(OverlapChoice? value)
    {
        if (refreshing) return;
        var zone = SelectedZone;
        if (zone is not null && zone.Kind == ZoneKind.Leaf && value is not null)
        {
            zone.OverlappingIndex = value.Index;
            UpdatePreview();
        }
    }

    partial void OnZoneWeightChanged(decimal? value)
    {
        if (refreshing) return;
        if (CanEditWeight && value.HasValue && value.Value > 0)
        {
            var zone = SelectedZone;
            if (zone is not null)
            {
                zone.Weight = value.Value;
                UpdatePreview();
            }
        }
    }

    partial void OnSelectedZonePathChanged(string? value)
    {
        RefreshZone();
    }

    partial void OnCategoryChanged(OpeningCategory value)
    {
        RefreshAvailableOpenings();
    }

    /// <summary>Piantoni dentro l'anta selezionata della zona.</summary>
    [ObservableProperty]
    private decimal? sashMullions;

    /// <summary>Traversi dentro l'anta selezionata della zona.</summary>
    [ObservableProperty]
    private decimal? sashTransoms;

    /// <summary>True se è selezionata un'anta della zona (si possono scegliere le sue divisioni).</summary>
    public bool IsZoneOpeningSelected => SelectedZoneOpening is not null;

    partial void OnSelectedZoneOpeningChanged(ZoneOpeningRow? value)
    {
        OnPropertyChanged(nameof(IsZoneOpeningSelected));
        var wasRefreshing = refreshing;
        refreshing = true;
        var grid = value is null ? null : SelectedZone?.GridAt(value.Position);
        SashMullions = grid?.Mullions ?? 0;
        SashTransoms = grid?.Transoms ?? 0;
        refreshing = wasRefreshing;
    }

    partial void OnSashMullionsChanged(decimal? value) => SetSashGrid();

    partial void OnSashTransomsChanged(decimal? value) => SetSashGrid();

    /// <summary>Salva le divisioni dell'anta selezionata nella zona.</summary>
    private void SetSashGrid()
    {
        if (refreshing || SelectedZoneOpening is null) return;
        var zone = SelectedZone;
        if (zone is null || zone.Kind != ZoneKind.Leaf) return;

        int pos = SelectedZoneOpening.Position;
        while (zone.SashGrids.Count <= pos)
            zone.SashGrids.Add(new SashGrid());
        zone.SashGrids[pos].Mullions = (int)Math.Clamp(SashMullions ?? 0, 0, 4);
        zone.SashGrids[pos].Transoms = (int)Math.Clamp(SashTransoms ?? 0, 0, 4);

        // Aggiorna l'etichetta dell'anta senza perdere la selezione
        var oName = openingsById.TryGetValue(SelectedZoneOpening.OpeningId, out var o) ? o.Name : $"ID {SelectedZoneOpening.OpeningId}";
        var row = new ZoneOpeningRow(pos, SelectedZoneOpening.OpeningId, $"Anta {pos + 1}: {oName}{GridLabel(zone.GridAt(pos))}");
        refreshing = true;
        ZoneOpenings[pos] = row;
        SelectedZoneOpening = row;
        refreshing = false;

        LayoutSummary = BuildLayoutSummary();
        UpdatePreview();
    }

    private static string GridLabel(SashGrid? grid)
    {
        if (grid is null) return "";
        var parts = new List<string>();
        if (grid.Transoms > 0) parts.Add(grid.Transoms == 1 ? "1 traverso" : $"{grid.Transoms} traversi");
        if (grid.Mullions > 0) parts.Add(grid.Mullions == 1 ? "1 piantone" : $"{grid.Mullions} piantoni");
        return " · " + string.Join(", ", parts);
    }

    private FrameZone? SelectedZone => layout.FindByPath(SelectedZonePath ?? "") ?? layout;

    private static string ParentPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        var lastDot = path.LastIndexOf('.');
        return lastDot < 0 ? "" : path[..lastDot];
    }

    private void Changed()
    {
        ErrorMessage = null;
        RefreshZone();
    }

    private void RefreshZone()
    {
        refreshing = true;
        try
        {
            var zone = SelectedZone;
            if (zone is null) return;

            IsLeafSelected = zone.Kind == ZoneKind.Leaf;
            CanEditWeight = !string.IsNullOrEmpty(SelectedZonePath);

            ZoneWeight = zone.Weight;

            var pathLabel = string.IsNullOrEmpty(SelectedZonePath) ? "Telaio intero" : $"Zona {SelectedZonePath}";
            var kindLabel = zone.Kind switch
            {
                ZoneKind.Mullions => " · divisa con piantoni",
                ZoneKind.Transoms => " · divisa con traversi",
                _ => ""
            };

            if (zone.Kind == ZoneKind.Leaf)
            {
                var nAnte = zone.OpeningIds.Count;
                var anteLabel = nAnte > 0 ? $" · {nAnte} ant" + (nAnte == 1 ? "a" : "e") : " · vetro fisso";
                ZoneDescription = pathLabel + kindLabel + anteLabel;
            }
            else
            {
                ZoneDescription = pathLabel + kindLabel;
            }

            ZoneOpenings.Clear();
            OverlapChoices.Clear();
            SelectedZoneOpening = null;
            SelectedOverlap = null;

            if (zone.Kind == ZoneKind.Leaf)
            {
                for (int i = 0; i < zone.OpeningIds.Count; i++)
                {
                    var oId = zone.OpeningIds[i];
                    var oName = openingsById.TryGetValue(oId, out var o) ? o.Name : $"ID {oId}";
                    ZoneOpenings.Add(new ZoneOpeningRow(i, oId, $"Anta {i + 1}: {oName}{GridLabel(zone.GridAt(i))}"));
                }

                // La prima anta già selezionata: si vedono subito le sue divisioni
                SelectedZoneOpening = ZoneOpenings.FirstOrDefault();

                if (zone.OpeningIds.Count >= 2)
                {
                    OverlapChoices.Add(new OverlapChoice(null, "Automatico: sormonta l'anta con la maniglia"));
                    for (int i = 0; i < zone.OpeningIds.Count; i++)
                        OverlapChoices.Add(new OverlapChoice(i, $"Sormonta l'anta {i + 1}"));

                    if (zone.OverlappingIndex.HasValue)
                        SelectedOverlap = OverlapChoices.FirstOrDefault(c => c.Index == zone.OverlappingIndex.Value);
                    else
                        SelectedOverlap = OverlapChoices.FirstOrDefault();
                }
            }

            LayoutSummary = BuildLayoutSummary();
            UpdatePreview();
        }
        finally
        {
            refreshing = false;
        }
    }

    private void UpdatePreview()
    {
        PreviewGeometry = null;

        decimal w = 1200;
        decimal h = Category == OpeningCategory.FrenchDoor ? 2200 : 1400;

        int dividers = layout.CountDividers();
        w += dividers * 600;

        PreviewGeometry = GeometryPreview.Build(
            layout, openingsById, w, h, 70, 80, 8, 0, false, 75, 60);
    }

    private void RefreshAvailableOpenings()
    {
        AvailableOpenings.Clear();
        foreach (var o in openingsById.Values.Where(o => o.IsActive && o.Category == Category))
            AvailableOpenings.Add(o);

        if (OpeningToAdd is not null && !AvailableOpenings.Contains(OpeningToAdd))
            OpeningToAdd = null;

        var kind = Category == OpeningCategory.FrenchDoor ? "portafinestra" : "finestra";
        OpeningPlaceholder = AvailableOpenings.Count > 0
            ? "Scegli un'apertura"
            : $"Nessuna apertura per {kind}: cambia \"Usata per\" o creane una in Aperture";
    }

    /// <summary>Testo della scelta apertura: dice perché la lista è vuota.</summary>
    [ObservableProperty]
    private string openingPlaceholder = "Scegli un'apertura";

    private string BuildLayoutSummary()
    {
        int sashes = layout.CountSashes();
        int dividers = layout.CountDividers();
        int fixedGlass = CountFixedGlassZones(layout);

        var parts = new List<string>();
        if (sashes > 0)
            parts.Add($"{sashes} ant" + (sashes == 1 ? "a" : "e"));
        if (dividers > 0)
            parts.Add($"{dividers} divisor" + (dividers == 1 ? "e" : "i"));
        if (fixedGlass > 0)
            parts.Add($"{fixedGlass} vetro fisso".Replace("vetro fisso", fixedGlass == 1 ? "vetro fisso" : "vetri fissi"));

        return parts.Count > 0 ? string.Join(", ", parts) : "Telaio vuoto";
    }

    private static int CountFixedGlassZones(FrameZone zone)
    {
        if (zone.Kind == ZoneKind.Leaf)
            return zone.OpeningIds.Count == 0 ? 1 : 0;

        return zone.Children.Sum(c => CountFixedGlassZones(c));
    }
}
