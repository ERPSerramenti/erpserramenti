using ErpSerramenti.Domain.Sales;
using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Technical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Singola opzione selezionabile nel modulo di configurazione posizione.
/// </summary>
public partial class OptionChoice : ObservableObject
{
    /// <summary>Identificativo del valore opzione.</summary>
    public int ValueId { get; init; }

    /// <summary>Nome del gruppo di appartenenza.</summary>
    public string GroupName { get; init; } = string.Empty;

    /// <summary>Nome del valore opzione.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Indica se l'opzione è selezionata.</summary>
    [ObservableProperty]
    private bool isSelected;
}

/// <summary>
/// Rappresenta una riga di accessorio aggiunto alla posizione,
/// con le misure calcolate e il prezzo formattato.
/// </summary>
public partial class AccessoryLine : ObservableObject
{
    /// <summary>
    /// L'accessorio di catalogo associato a questa riga.
    /// </summary>
    public Accessory Accessory { get; init; } = null!;

    /// <summary>
    /// Testo formattato delle dimensioni dell'accessorio (es. "1200 × 1500 mm").
    /// </summary>
    [ObservableProperty]
    private string sizeText = "";

    /// <summary>
    /// Testo formattato del prezzo dell'accessorio.
    /// </summary>
    [ObservableProperty]
    private string priceText = "";

    /// <summary>
    /// Ricalcola misure e prezzo in base alle dimensioni del serramento e al numero di ante.
    /// </summary>
    /// <param name="widthMm">Larghezza del serramento in millimetri.</param>
    /// <param name="heightMm">Altezza del serramento in millimetri.</param>
    /// <param name="sashCount">Numero di ante del serramento.</param>
    public void Refresh(int widthMm, int heightMm, int sashCount)
    {
        var size = Accessory.SizeFor(widthMm, heightMm);

        var sizeStr = $"{size.WidthMm:0.#} × {size.HeightMm:0.#} mm";
        if (size.DepthMm.HasValue)
        {
            sizeStr += $" × {size.DepthMm.Value:0.#} mm di profondità";
        }

        SizeText = sizeStr;

        if (Accessory.CostAmount <= 0)
        {
            PriceText = "Prezzo non indicato";
            return;
        }

        var (quantity, total) = Accessory.CostFor(widthMm, heightMm, sashCount);

        var unit = Accessory.CostUnit switch
        {
            CostUnit.PerMeter => "m",
            CostUnit.PerSquareMeter => "m²",
            _ => "pz"
        };

        PriceText = $"{quantity:0.###} {unit} × {Accessory.CostAmount:N2} € = {total:N2} €";
    }
}

/// <summary>
/// ViewModel per la configurazione di una posizione (finestra) di un preventivo.
/// </summary>
public partial class PositionEditorViewModel : ViewModelBase, ILoadablePage
{
    private readonly OpeningTypeService openingTypeService;
    private readonly ProfileSystemService profileSystemService;
    private readonly ProfileService profileService;
    private readonly GlassService glassService;
    private readonly FinishService finishService;
    private readonly OptionGroupService optionGroupService;
    private readonly AccessoryService accessoryService;
    private readonly HardwareSheetService hardwareSheetService;
    private readonly OpeningService openingService;

    /// <summary>Tipologie di apertura disponibili.</summary>
    public ObservableCollection<OpeningType> OpeningTypes { get; } = [];

    /// <summary>Aperture (ante) del catalogo, per disegnare la tipologia.</summary>
    public Dictionary<int, Opening> Openings { get; } = [];

    /// <summary>Sistemi profilo disponibili.</summary>
    public ObservableCollection<ProfileSystem> Systems { get; } = [];

    /// <summary>Profili con ruolo telaio.</summary>
    public ObservableCollection<Profile> FrameProfiles { get; } = [];

    /// <summary>Profili con ruolo anta.</summary>
    public ObservableCollection<Profile> SashProfiles { get; } = [];

    /// <summary>Profili con ruolo fermavetro.</summary>
    public ObservableCollection<Profile> GlazingBeadProfiles { get; } = [];

    /// <summary>Profili con ruolo montante.</summary>
    public ObservableCollection<Profile> MullionProfiles { get; } = [];

    /// <summary>Vetri disponibili.</summary>
    public ObservableCollection<Glass> Glasses { get; } = [];

    /// <summary>Finiture disponibili.</summary>
    public ObservableCollection<Finish> Finishes { get; } = [];

    /// <summary>Schede ferramenta attive tra cui scegliere.</summary>
    public ObservableCollection<HardwareSheet> HardwareSheets { get; } = [];

    /// <summary>Scheda ferramenta scelta; null = quella proposta in automatico per tipologia e sistema.</summary>
    [ObservableProperty]
    private HardwareSheet? selectedHardwareSheet;

    /// <summary>Riporta la scelta della ferramenta su "automatica".</summary>
    [RelayCommand]
    private void ClearHardwareSheet() => SelectedHardwareSheet = null;

    /// <summary>Opzioni selezionabili.</summary>
    public ObservableCollection<OptionChoice> Options { get; } = [];

    /// <summary>
    /// Forme disponibili per la finestra.
    /// </summary>
    public static IReadOnlyList<WindowShape> Shapes { get; } =
        [WindowShape.Rectangle, WindowShape.Slanted, WindowShape.RoundArch, WindowShape.SegmentalArch];

    /// <summary>Forma della finestra scelta.</summary>
    [ObservableProperty]
    private WindowShape selectedShape = WindowShape.Rectangle;

    /// <summary>Altezza a destra per la finestra inclinata.</summary>
    [ObservableProperty]
    private decimal? heightRightMm;

    /// <summary>Altezza in chiave per l'arco ribassato.</summary>
    [ObservableProperty]
    private decimal? archHeightMm;

    /// <summary>
    /// Indica se la forma selezionata è inclinata.
    /// </summary>
    public bool IsSlanted => SelectedShape == WindowShape.Slanted;

    /// <summary>
    /// Indica se la forma selezionata è un arco ribassato.
    /// </summary>
    public bool IsSegmentalArch => SelectedShape == WindowShape.SegmentalArch;

    /// <summary>
    /// Indica se la forma selezionata è un arco a tutto sesto.
    /// </summary>
    public bool IsRoundArch => SelectedShape == WindowShape.RoundArch;

    /// <summary>
    /// Indica se la forma selezionata è un arco (tutto sesto o ribassato).
    /// </summary>
    public bool IsArch => IsSegmentalArch || IsRoundArch;

    /// <summary>
    /// Etichetta dinamica per il campo altezza.
    /// </summary>
    public string HeightLabel => IsSlanted
        ? "Altezza sinistra mm"
        : IsArch
            ? "Altezza ai lati mm"
            : "Altezza mm";

    /// <summary>
    /// Informazione calcolata per l'arco a tutto sesto (altezza in chiave e raggio).
    /// </summary>
    public string? RoundArchInfo => IsRoundArch && WidthMm > 0 && HeightMm > 0
        ? $"Altezza in chiave {HeightMm + WidthMm / 2:N0} mm (raggio {WidthMm / 2:N0} mm)"
        : null;

    partial void OnSelectedShapeChanged(WindowShape value)
    {
        OnPropertyChanged(nameof(IsSlanted));
        OnPropertyChanged(nameof(IsSegmentalArch));
        OnPropertyChanged(nameof(IsRoundArch));
        OnPropertyChanged(nameof(IsArch));
        OnPropertyChanged(nameof(HeightLabel));
        OnPropertyChanged(nameof(RoundArchInfo));

        if (value == WindowShape.Slanted && HeightRightMm is null)
        {
            HeightRightMm = HeightMm;
        }

        if (value == WindowShape.SegmentalArch && ArchHeightMm is null)
        {
            ArchHeightMm = HeightMm + (WidthMm is decimal w ? Math.Round(w / 4, 0, MidpointRounding.AwayFromZero) : 0);
        }
    }

    partial void OnWidthMmChanged(decimal? value)
    {
        OnPropertyChanged(nameof(RoundArchInfo));
    }

    partial void OnHeightMmChanged(decimal? value)
    {
        OnPropertyChanged(nameof(RoundArchInfo));
    }

    private decimal? HeightRightForGeometry => IsSlanted ? HeightRightMm : null;

    private decimal? ArchHeightForGeometry => IsRoundArch
        ? HeightMm + WidthMm / 2
        : IsSegmentalArch
            ? ArchHeightMm
            : null;

    private string? ValidateShape()
    {
        if (IsSlanted)
        {
            if (HeightRightMm is null or <= 0)
            {
                return "Per la finestra inclinata scrivi l'altezza a destra.";
            }

            if (HeightRightMm == HeightMm)
            {
                return "Le due altezze sono uguali: scegli la forma Rettangolare.";
            }

            return null;
        }

        if (IsSegmentalArch)
        {
            if (ArchHeightMm is null || ArchHeightMm <= HeightMm)
            {
                return "Per l'arco ribassato scrivi l'altezza in chiave, maggiore dell'altezza ai lati.";
            }

            if (ArchHeightMm > HeightMm + WidthMm / 2)
            {
                return "L'altezza in chiave supera il tutto sesto: al massimo altezza ai lati + metà larghezza.";
            }
        }

        return null;
    }

    /// <summary>
    /// Elenco completo degli accessori di catalogo disponibili per l'aggiunta alla posizione.
    /// </summary>
    public ObservableCollection<Accessory> AvailableAccessories { get; } = [];

    /// <summary>
    /// Accessorio attualmente selezionato nella combo per l'aggiunta.
    /// </summary>
    [ObservableProperty]
    private Accessory? accessoryToAdd;

    /// <summary>
    /// Lista degli accessori già aggiunti alla posizione corrente.
    /// </summary>
    public ObservableCollection<AccessoryLine> AddedAccessories { get; } = [];

    /// <summary>
    /// Aggiunge l'accessorio selezionato nella combo alla lista degli accessori della posizione.
    /// </summary>
    [RelayCommand]
    private void AddAccessory()
    {
        if (AccessoryToAdd is null)
        {
            ErrorMessage = "Scegli un accessorio dall'elenco.";
            return;
        }

        if (AddedAccessories.Any(a => a.Accessory.Id == AccessoryToAdd.Id))
        {
            ErrorMessage = "Questo accessorio è già nella posizione.";
            return;
        }

        var line = new AccessoryLine { Accessory = AccessoryToAdd };
        AddedAccessories.Add(line);
        ErrorMessage = null;
        RefreshAccessoryLines();
    }

    /// <summary>
    /// Rimuove un accessorio dalla lista degli accessori della posizione.
    /// </summary>
    /// <param name="line">La riga da rimuovere.</param>
    [RelayCommand]
    private void RemoveAccessory(AccessoryLine? line)
    {
        if (line is not null)
        {
            AddedAccessories.Remove(line);
        }
    }

    /// <summary>
    /// Ricalcola misure e prezzi di tutte le righe di accessorio in base alle dimensioni correnti.
    /// </summary>
    private void RefreshAccessoryLines()
    {
        if (WidthMm is null or <= 0 || HeightMm is null or <= 0)
        {
            return;
        }

        var sashCount = SelectedOpeningType?.SashCount ?? 0;

        foreach (var line in AddedAccessories)
        {
            line.Refresh((int)WidthMm.Value, (int)HeightMm.Value, sashCount);
        }
    }

    /// <summary>
    /// Imposta gli accessori della posizione a partire da una collezione di identificatori.
    /// </summary>
    /// <param name="ids">Gli identificatori degli accessori da aggiungere.</param>
    private void SetAccessories(IEnumerable<int> ids)
    {
        AddedAccessories.Clear();

        foreach (var id in ids)
        {
            var accessory = AvailableAccessories.FirstOrDefault(a => a.Id == id);
            if (accessory is not null)
            {
                AddedAccessories.Add(new AccessoryLine { Accessory = accessory });
            }
        }

        RefreshAccessoryLines();
    }

    /// <summary>Tipologia di apertura selezionata.</summary>
    [ObservableProperty]
    private OpeningType? selectedOpeningType;

    /// <summary>True se la tipologia (disegnata destra) va specchiata a sinistra.</summary>
    [ObservableProperty]
    private bool mirrored;


    /// <summary>Sistema profilo selezionato.</summary>
    [ObservableProperty]
    private ProfileSystem? selectedSystem;

    /// <summary>Profilo telaio selezionato.</summary>
    [ObservableProperty]
    private Profile? frameProfile;

    /// <summary>Profilo anta selezionato.</summary>
    [ObservableProperty]
    private Profile? sashProfile;

    /// <summary>Profilo fermavetro selezionato.</summary>
    [ObservableProperty]
    private Profile? glazingBeadProfile;

    /// <summary>Profilo montante selezionato.</summary>
    [ObservableProperty]
    private Profile? mullionProfile;

    /// <summary>Vetro selezionato.</summary>
    [ObservableProperty]
    private Glass? selectedGlass;

    /// <summary>Finitura selezionata.</summary>
    [ObservableProperty]
    private Finish? selectedFinish;

    /// <summary>Descrizione della posizione.</summary>
    [ObservableProperty]
    private string description = string.Empty;

    /// <summary>Quantità.</summary>
    [ObservableProperty]
    private decimal? quantity = 1;

    /// <summary>Larghezza in millimetri.</summary>
    [ObservableProperty]
    private decimal? widthMm = 1000;

    /// <summary>Altezza in millimetri.</summary>
    [ObservableProperty]
    private decimal? heightMm = 1400;


    /// <summary>Messaggio di errore.</summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Costruttore del ViewModel editor posizione.
    /// </summary>
    public PositionEditorViewModel(
        OpeningTypeService openingTypeService,
        ProfileSystemService profileSystemService,
        ProfileService profileService,
        GlassService glassService,
        FinishService finishService,
        OptionGroupService optionGroupService,
        AccessoryService accessoryService,
        HardwareSheetService hardwareSheetService,
        OpeningService openingService)
    {
        this.openingService = openingService;
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(SelectedOpeningType) or nameof(SelectedHardwareSheet)
                or nameof(WidthMm) or nameof(HeightMm) or nameof(FrameProfile) or nameof(SashProfile)
                or nameof(MullionProfile) or nameof(Mirrored) or nameof(SashMullionProfile)
                or nameof(SelectedShape) or nameof(HeightRightMm) or nameof(ArchHeightMm))
            {
                RefreshHandleHeights();
                RefreshAccessoryLines();
                if (e.PropertyName == nameof(SelectedOpeningType))
                    ResetDividers();
                else
                    RefreshDividers();
            }
        };
        this.hardwareSheetService = hardwareSheetService;
        this.openingTypeService = openingTypeService;
        this.profileSystemService = profileSystemService;
        this.profileService = profileService;
        this.glassService = glassService;
        this.finishService = finishService;
        this.optionGroupService = optionGroupService;
        this.accessoryService = accessoryService;
    }

    /// <summary>
    /// Valore intero della quantità.
    /// </summary>
    public int QuantityValue => (int)(Quantity ?? 1);

    /// <summary>
    /// Carica i dati di catalogo e le opzioni.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await LoadDataAsync(CancellationToken.None);
    }

    /// <summary>
    /// Carica i dati di catalogo e le opzioni.
    /// </summary>
    public async Task LoadDataAsync(CancellationToken ct)
    {
        try
        {
            var types = await openingTypeService.ListAsync(false, ct);
            OpeningTypes.Clear();
            foreach (var t in types) OpeningTypes.Add(t);

            Openings.Clear();
            foreach (var o in await openingService.ListAsync(true, ct)) Openings[o.Id] = o;

            var systems = await profileSystemService.ListAsync(null, false, ct);
            Systems.Clear();
            foreach (var s in systems) Systems.Add(s);

            var glasses = await glassService.ListAsync(false, ct);
            Glasses.Clear();
            foreach (var g in glasses) Glasses.Add(g);

            var finishes = await finishService.ListAsync(false, ct);
            Finishes.Clear();
            foreach (var f in finishes) Finishes.Add(f);

            var sheets = await hardwareSheetService.ListAsync(false, ct);
            HardwareSheets.Clear();
            foreach (var sheet in sheets) HardwareSheets.Add(sheet);

            var accessories = await accessoryService.ListAsync(false, ct);
            AvailableAccessories.Clear();
            foreach (var a in accessories) AvailableAccessories.Add(a);

            var groups = await optionGroupService.ListAsync(false, ct);
            Options.Clear();
            foreach (var group in groups.Where(g => g.IsActive))
            {
                foreach (var val in group.Values)
                {
                    Options.Add(new OptionChoice
                    {
                        ValueId = val.Id,
                        GroupName = group.Name,
                        Name = val.Name
                    });
                }
            }

            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    partial void OnSelectedOpeningTypeChanged(OpeningType? value)
    {
        if (value is not null)
        {
            // Se una sola scheda contiene le aperture di questa tipologia, la propone già scelta.
            var openingIds = value.Layout.AllOpeningIds().Distinct().ToList();
            var covering = HardwareSheets.Where(s => openingIds.Any(s.Covers)).ToList();
            if (SelectedHardwareSheet is null || !openingIds.Any(SelectedHardwareSheet.Covers))
                SelectedHardwareSheet = covering.Count == 1 ? covering[0] : null;

            // Il vetro proposto è quello della tipologia.
            if (value.DefaultGlassId is int glassId && Glasses.FirstOrDefault(g => g.Id == glassId) is { } glass)
                SelectedGlass = glass;
            if (string.IsNullOrEmpty(Description))
            {
                Description = value.Name;
            }
        }
    }

    partial void OnSelectedSystemChanged(ProfileSystem? value)
    {
        FrameProfiles.Clear();
        SashProfiles.Clear();
        GlazingBeadProfiles.Clear();
        MullionProfiles.Clear();
        FrameProfile = null;
        SashProfile = null;
        GlazingBeadProfile = null;
        MullionProfile = null;
        SashMullionProfile = null;

        if (value is not null)
        {
            ProfilesLoading = LoadProfilesForSystemAsync(value.Id);
        }
    }

    /// <summary>
    /// Caricamento in corso dei profili del sistema scelto (da attendere prima di impostare i profili).
    /// </summary>
    private Task ProfilesLoading { get; set; } = Task.CompletedTask;

    private async Task LoadProfilesForSystemAsync(int systemId)
    {
        try
        {
            var profiles = await profileService.ListBySystemAsync(systemId, false, CancellationToken.None);

            var frame = profiles.FirstOrDefault(p => p.Role == ProfileRole.Frame);
            var sash = profiles.FirstOrDefault(p => p.Role == ProfileRole.Sash);
            var bead = profiles.FirstOrDefault(p => p.Role == ProfileRole.GlazingBead);
            // Piantoni e traversi usano profili con ruolo montante o traverso
            var mullion = profiles.FirstOrDefault(p => p.Role == ProfileRole.Mullion)
                ?? profiles.FirstOrDefault(p => p.Role == ProfileRole.Transom);
            var transom = profiles.FirstOrDefault(p => p.Role == ProfileRole.Transom) ?? mullion;

            FrameProfiles.Clear();
            SashProfiles.Clear();
            GlazingBeadProfiles.Clear();
            MullionProfiles.Clear();

            foreach (var p in profiles.Where(p => p.Role == ProfileRole.Frame)) FrameProfiles.Add(p);
            foreach (var p in profiles.Where(p => p.Role == ProfileRole.Sash)) SashProfiles.Add(p);
            foreach (var p in profiles.Where(p => p.Role == ProfileRole.GlazingBead)) GlazingBeadProfiles.Add(p);
            foreach (var p in profiles.Where(p => p.Role is ProfileRole.Mullion or ProfileRole.Transom)) MullionProfiles.Add(p);

            FrameProfile = frame;
            SashProfile = sash;
            GlazingBeadProfile = bead;
            MullionProfile = mullion;
            SashMullionProfile = transom;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Costruisce la configurazione della posizione dopo la validazione.
    /// </summary>
    public PositionConfiguration? Build()
    {
        ErrorMessage = null;

        if (SelectedOpeningType is null)
        {
            ErrorMessage = "Seleziona una tipologia di apertura.";
            return null;
        }

        if (SelectedSystem is null)
        {
            ErrorMessage = "Seleziona un sistema profilo.";
            return null;
        }

        if (FrameProfile is null)
        {
            ErrorMessage = "Seleziona un profilo telaio.";
            return null;
        }

        if (SelectedGlass is null)
        {
            ErrorMessage = "Seleziona un vetro.";
            return null;
        }

        if (WidthMm is null or <= 0)
        {
            ErrorMessage = "La larghezza deve essere maggiore di zero.";
            return null;
        }

        if (HeightMm is null or <= 0)
        {
            ErrorMessage = "L'altezza deve essere maggiore di zero.";
            return null;
        }

        if (ValidateShape() is { } shapeError)
        {
            ErrorMessage = shapeError;
            return null;
        }

        if (SelectedOpeningType.SashCount > 0 && SashProfile is null)
        {
            ErrorMessage = "Seleziona un profilo anta per questa tipologia.";
            return null;
        }

        return new PositionConfiguration
        {
            OpeningTypeId = SelectedOpeningType.Id,
            Mirrored = Mirrored,
            HandleHeightMm = SelectedHandleHeight,
            SystemId = SelectedSystem.Id,
            WidthMm = (int)WidthMm,
            HeightMm = (int)HeightMm,
            Shape = SelectedShape,
            HeightRightMm = IsSlanted ? (int?)HeightRightMm : null,
            ArchHeightMm = IsSegmentalArch ? (int?)ArchHeightMm : null,
            FrameProfileId = FrameProfile.Id,
            SashProfileId = SashProfile?.Id,
            GlazingBeadProfileId = GlazingBeadProfile?.Id,
            MullionProfileId = MullionProfile?.Id,
            SashMullionProfileId = HasSashGrids ? SashMullionProfile?.Id : null,
            DividerAxes = CustomAxesForConfiguration,
            GlassId = SelectedGlass.Id,
            FinishId = SelectedFinish?.Id,
            OptionValueIds = Options.Where(o => o.IsSelected).Select(o => o.ValueId).ToList(),
            AccessoryIds = AddedAccessories.Select(a => a.Accessory.Id).ToList(),
            HardwareSheetId = SelectedHardwareSheet?.Id
        };
    }
}
