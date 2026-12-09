using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Desktop.Converters;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la pagina Schede ferramenta.
/// </summary>
public partial class HardwareSheetsViewModel : ViewModelBase, ILoadablePage
{
    private readonly HardwareSheetService service;
    private readonly OpeningTypeService openingTypeService;
    private readonly ProfileSystemService profileSystemService;
    private Dictionary<int, string> openingNames = new();

    /// <summary>
    /// Inizializza una nuova istanza del ViewModel.
    /// </summary>
    public HardwareSheetsViewModel(
        HardwareSheetService service,
        OpeningTypeService openingTypeService,
        ProfileSystemService profileSystemService)
    {
        this.service = service;
        this.openingTypeService = openingTypeService;
        this.profileSystemService = profileSystemService;
    }

    /// <summary>Elenco delle schede ferramenta caricate.</summary>
    public ObservableCollection<HardwareSheet> Items { get; } = [];

    /// <summary>Scheda ferramenta selezionata.</summary>
    [ObservableProperty]
    public partial HardwareSheet? SelectedItem { get; set; }

    private bool showInactive;

    /// <summary>Se vero, include anche le schede disattivate.</summary>
    public bool ShowInactive
    {
        get => showInactive;
        set
        {
            if (SetProperty(ref showInactive, value))
                _ = LoadAsync(CancellationToken.None);
        }
    }

    /// <summary>Elenco dei sistemi profili disponibili.</summary>
    public ObservableCollection<ProfileSystem> ProfileSystems { get; } = [];

    /// <summary>Sistema profili selezionato per la scheda corrente.</summary>
    [ObservableProperty]
    public partial ProfileSystem? SelectedSystem { get; set; }

    /// <summary>Tutti i tipi di collegamento al fornitore.</summary>
    public IReadOnlyList<HardwareConnectionKind> ConnectionKinds { get; } =
        Enum.GetValues<HardwareConnectionKind>();

    /// <summary>Codice della scheda in modifica.</summary>
    [ObservableProperty]
    public partial string Code { get; set; } = "";

    /// <summary>Nome della scheda in modifica.</summary>
    [ObservableProperty]
    public partial string Name { get; set; } = "";

    /// <summary>Nome del fornitore o servizio.</summary>
    [ObservableProperty]
    public partial string? ProviderName { get; set; }

    /// <summary>Indirizzo o percorso del servizio.</summary>
    [ObservableProperty]
    public partial string? Address { get; set; }

    /// <summary>Codice scheda presso il fornitore.</summary>
    [ObservableProperty]
    public partial string? ExternalCode { get; set; }

    /// <summary>Chiave di accesso al servizio.</summary>
    [ObservableProperty]
    public partial string? AccessKey { get; set; }

    /// <summary>Tipo di collegamento al fornitore.</summary>
    [ObservableProperty]
    public partial HardwareConnectionKind ConnectionKind { get; set; } = HardwareConnectionKind.CsvFile;

    /// <summary>Messaggio di errore da mostrare.</summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>Messaggio sull'esito dell'importazione.</summary>
    [ObservableProperty]
    public partial string? ImportMessage { get; set; }

    /// <summary>Indica se l'ultima importazione ha avuto errori.</summary>
    [ObservableProperty]
    public partial bool HasImportErrors { get; set; }

    /// <summary>Elenco degli errori di importazione.</summary>
    public ObservableCollection<string> ImportErrors { get; } = [];

    /// <summary>Righe della tabella articoli della scheda.</summary>
    public ObservableCollection<HardwareSheetItemRow> ArticleRows { get; } = [];

    /// <summary>Descrizione testuale della scheda selezionata.</summary>
    public string SheetInfo
    {
        get
        {
            var s = SelectedItem;
            if (s is null) return "";
            var info = $"{s.Items.Count} articoli";
            if (s.LastImportFileName is not null && s.LastImportedAtUtc is not null)
            {
                var local = s.LastImportedAtUtc.Value.ToLocalTime();
                info += $" · ultimo file: {s.LastImportFileName} · importato il {local:dd/MM/yyyy HH:mm}";
            }
            else
            {
                info += " · Nessun file importato.";
            }
            return info;
        }
    }

    partial void OnSelectedItemChanged(HardwareSheet? value)
    {
        if (value is null)
        {
            ClearForm();
            return;
        }

        Code = value.Code;
        Name = value.Name;
        ProviderName = value.ProviderName;
        Address = value.Address;
        ExternalCode = value.ExternalCode;
        AccessKey = value.AccessKey;
        ConnectionKind = value.ConnectionKind;
        SelectedSystem = ProfileSystems.FirstOrDefault(p => p.Id == value.SystemId);
        ErrorMessage = null;
        ImportMessage = null;
        HasImportErrors = false;
        ImportErrors.Clear();
        RebuildArticleRows(value);
        OnPropertyChanged(nameof(SheetInfo));
    }

    /// <summary>Carica le tipologie, i sistemi e le schede ferramenta.</summary>
    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct)
    {
        ErrorMessage = null;
        try
        {
            var openingTypes = await openingTypeService.ListAsync(true, ct);
            openingNames = openingTypes.ToDictionary(o => o.Id, o => o.Name);

            var systems = await profileSystemService.ListAsync(null, true, ct);
            ProfileSystems.Clear();
            foreach (var s in systems)
                ProfileSystems.Add(s);

            var currentId = SelectedItem?.Id;
            var sheets = await service.ListAsync(ShowInactive, ct);
            Items.Clear();
            foreach (var sheet in sheets)
                Items.Add(sheet);

            SelectedItem = currentId.HasValue
                ? Items.FirstOrDefault(i => i.Id == currentId.Value)
                : null;

            // Il contesto restituisce lo stesso oggetto: aggiorna comunque la tabella degli articoli.
            if (SelectedItem is not null)
            {
                RebuildArticleRows(SelectedItem);
                OnPropertyChanged(nameof(SheetInfo));
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Crea una nuova scheda vuota.</summary>
    [RelayCommand]
    public void New()
    {
        SelectedItem = null;
        ClearForm();
    }

    /// <summary>Salva la scheda corrente (creazione o aggiornamento).</summary>
    [RelayCommand]
    public async Task SaveAsync(CancellationToken ct)
    {
        ErrorMessage = null;
        try
        {
            int savedId;
            if (SelectedItem is null)
            {
                var created = await service.CreateAsync(Code, Name, SelectedSystem?.Id, ct);
                savedId = created.Id;
            }
            else
            {
                savedId = SelectedItem.Id;
            }

            await service.UpdateAsync(
                savedId, Code, Name, SelectedSystem?.Id,
                ConnectionKind, ProviderName, Address, ExternalCode, AccessKey, ct);

            await LoadAsync(ct);
            SelectedItem = Items.FirstOrDefault(i => i.Id == savedId);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Attiva o disattiva la scheda selezionata.</summary>
    [RelayCommand]
    public async Task ToggleActiveAsync(CancellationToken ct)
    {
        if (SelectedItem is null) return;
        ErrorMessage = null;
        try
        {
            await service.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, ct);
            await LoadAsync(ct);
            SelectedItem = Items.FirstOrDefault(i => i.Id == SelectedItem.Id);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Elimina la scheda selezionata.</summary>
    [RelayCommand]
    public async Task DeleteAsync(CancellationToken ct)
    {
        if (SelectedItem is null) return;
        ErrorMessage = null;
        try
        {
            await service.DeleteAsync(SelectedItem.Id, ct);
            await LoadAsync(ct);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Rimuove il sistema profili selezionato.</summary>
    [RelayCommand]
    public void ClearSystem()
    {
        SelectedSystem = null;
    }

    /// <summary>
    /// Importa gli articoli da un file CSV nel testo e nel nome file indicati.
    /// Se nessuna scheda è selezionata ne crea una nuova.
    /// </summary>
    public async Task ImportFileAsync(string text, string fileName)
    {
        ErrorMessage = null;
        ImportMessage = null;
        HasImportErrors = false;
        ImportErrors.Clear();

        try
        {
            if (SelectedItem is null)
            {
                var baseName = Path.GetFileNameWithoutExtension(fileName);
                var code = string.IsNullOrWhiteSpace(Code)
                    ? baseName.ToUpperInvariant()[..Math.Min(20, baseName.Length)]
                    : Code;
                var name = string.IsNullOrWhiteSpace(Name)
                    ? baseName[..Math.Min(100, baseName.Length)]
                    : Name;

                var created = await service.CreateAsync(code, name, SelectedSystem?.Id, CancellationToken.None);
                await service.UpdateAsync(
                    created.Id, code, name, SelectedSystem?.Id,
                    ConnectionKind, ProviderName, Address, ExternalCode, AccessKey, CancellationToken.None);
                SelectedItem = created;
            }

            var result = await service.ImportCsvAsync(SelectedItem.Id, text, fileName, CancellationToken.None);

            if (result.Errors.Count > 0)
            {
                HasImportErrors = true;
                foreach (var error in result.Errors)
                    ImportErrors.Add(error);

                var msg = "Il file non è stato importato: correggi questi errori e riprova.";
                if (result.UnknownOpeningNames.Count > 0)
                    msg += $" Tipologie che non esistono nel programma: {string.Join(", ", result.UnknownOpeningNames)}. Creale in Tipologie con lo stesso nome oppure correggi il file.";
                ImportMessage = msg;
            }
            else
            {
                var importedId = SelectedItem.Id;
                await LoadAsync(CancellationToken.None);
                SelectedItem = Items.FirstOrDefault(i => i.Id == importedId);
                ImportMessage = $"Importati {result.Items.Count} articoli da {fileName}.";
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Testo del file CSV di esempio per la scheda ferramenta.</summary>
    public static string TemplateText => HardwareCsvParser.Template();

    private void ClearForm()
    {
        Code = "";
        Name = "";
        ProviderName = null;
        Address = null;
        ExternalCode = null;
        AccessKey = null;
        ConnectionKind = HardwareConnectionKind.CsvFile;
        SelectedSystem = null;
        ErrorMessage = null;
        ImportMessage = null;
        HasImportErrors = false;
        ImportErrors.Clear();
        ArticleRows.Clear();
        OnPropertyChanged(nameof(SheetInfo));
    }

    private void RebuildArticleRows(HardwareSheet sheet)
    {
        ArticleRows.Clear();
        var rows = sheet.Items
            .Select(item => new HardwareSheetItemRow(
                item,
                openingNames.TryGetValue(item.OpeningTypeId, out var n) ? n : "?",
                item.SashIndex is null ? "Tutte" : item.SashIndex.Value.ToString(CultureInfo.InvariantCulture)))
            .OrderBy(r => r.Opening)
            .ThenBy(r => r.Sequence);

        foreach (var row in rows)
            ArticleRows.Add(row);
    }
}

/// <summary>
/// Riga formattata della tabella degli articoli di una scheda ferramenta.
/// </summary>
public sealed class HardwareSheetItemRow
{
    /// <summary>Inizializza una nuova riga formattata.</summary>
    public HardwareSheetItemRow(
        HardwareSheetItem item,
        string opening,
        string sash)
    {
        Opening = opening;
        Sash = sash;
        Code = item.ArticleCode;
        Description = item.Description;
        Side = EnumDisplayConverter.Label(item.Side);
        Reference = EnumDisplayConverter.Label(item.Reference);
        Position = item.PositionMm.ToString("0.##", CultureInfo.CurrentCulture);
        Length1 = item.Length1Mm?.ToString("0.##", CultureInfo.CurrentCulture) ?? "";
        Length2 = item.Length2Mm?.ToString("0.##", CultureInfo.CurrentCulture) ?? "";
        Seat = EnumDisplayConverter.Label(item.Seat);
        Machining = item.Machining ?? "";
        Sequence = item.Sequence;
        Screws = string.Join(" · ", item.ScrewHoles.Select(h => $"{h.XMm:0.##} ({h.ScrewType})"));
        HandleHeight = item.HandleHeightMm?.ToString("0.##", CultureInfo.CurrentCulture) ?? "";
        Trim = item.TrimSide1Mm.HasValue && item.TrimSide2Mm.HasValue
            ? $"{item.TrimSide1Mm.Value:0.##} / {item.TrimSide2Mm.Value:0.##}"
            : "";
        Pins = item.LockingPinPositionsMm.Count > 0
            ? string.Join(" · ", item.LockingPinPositionsMm.Select(p => p.ToString("0.##", CultureInfo.CurrentCulture)))
            : "";
        Cost = item.Cost.ToString("N2", CultureInfo.CurrentCulture) + " €";
    }

    /// <summary>Nome della tipologia di apertura.</summary>
    public string Opening { get; }

    /// <summary>Anta (o "Tutte").</summary>
    public string Sash { get; }

    /// <summary>Codice articolo.</summary>
    public string Code { get; }

    /// <summary>Descrizione articolo.</summary>
    public string Description { get; }

    /// <summary>Lato di posizionamento.</summary>
    public string Side { get; }

    /// <summary>Riferimento di posizionamento.</summary>
    public string Reference { get; }

    /// <summary>Posizione in millimetri.</summary>
    public string Position { get; }

    /// <summary>Prima lunghezza.</summary>
    public string Length1 { get; }

    /// <summary>Seconda lunghezza.</summary>
    public string Length2 { get; }

    /// <summary>Sede della ferramenta.</summary>
    public string Seat { get; }

    /// <summary>Lavorazione.</summary>
    public string Machining { get; }

    /// <summary>Sequenza.</summary>
    public int Sequence { get; }

    /// <summary>Fori per le viti.</summary>
    public string Screws { get; }

    /// <summary>Altezza maniglia.</summary>
    public string HandleHeight { get; }

    /// <summary>Rasabilità.</summary>
    public string Trim { get; }

    /// <summary>Posizioni dei nottolini.</summary>
    public string Pins { get; }

    /// <summary>Costo formattato.</summary>
    public string Cost { get; }
}
