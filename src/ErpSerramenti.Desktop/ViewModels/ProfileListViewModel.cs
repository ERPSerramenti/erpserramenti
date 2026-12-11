using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei profili di un sistema.
/// </summary>
public partial class ProfileListViewModel : ViewModelBase
{
    private readonly ProfileService service;
    private readonly int systemId;
    private readonly CostRuleService costRuleService;

    /// <summary>
    /// Ruoli profilo disponibili.
    /// </summary>
    public static IReadOnlyList<ProfileRole> Roles { get; } = Enum.GetValues<ProfileRole>();

    /// <summary>
    /// Collezione dei profili visualizzati.
    /// </summary>
    public ObservableCollection<Profile> Items { get; } = [];

    /// <summary>
    /// Profilo selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private Profile? selectedItem;

    /// <summary>
    /// Indica se mostrare anche i profili disattivi.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice del profilo in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Descrizione del profilo in modifica.
    /// </summary>
    [ObservableProperty]
    private string description = string.Empty;

    /// <summary>
    /// Ruolo del profilo.
    /// </summary>
    [ObservableProperty]
    private ProfileRole role;

    /// <summary>
    /// Larghezza faccia del profilo in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? faceWidth;

    /// <summary>
    /// Profondità del profilo in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? depth;

    /// <summary>
    /// Sovrapposizione del profilo in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? overlap;

    /// <summary>
    /// Battuta del profilo in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? rebate;

    /// <summary>
    /// Profondità di vetrata in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? glazingDepth;

    /// <summary>
    /// Gioco di montaggio in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? clearance;

    /// <summary>
    /// Peso per metro lineare in kg.
    /// </summary>
    [ObservableProperty]
    private decimal? weightKgPerMeter;

    /// <summary>
    /// Lunghezza barra in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? barLengthMm;

    /// <summary>
    /// Tolleranza di saldatura in mm.
    /// </summary>
    [ObservableProperty]
    private decimal? weldAllowanceMm;

    /// <summary>Canale ferramenta dell'anta in mm (distanza dall'esterno anta).</summary>
    [ObservableProperty]
    private decimal? hardwareChannelMm;

    /// <summary>Battuta interna del telaio in mm.</summary>
    [ObservableProperty]
    private decimal? frameInnerRebateMm;

    /// <summary>Sormonto centrale dell'anta in mm.</summary>
    [ObservableProperty]
    private decimal? meetingOverlapMm;

    /// <summary>
    /// Elenco delle giunzioni angoli disponibili per il profilo.
    /// </summary>
    public static IReadOnlyList<CornerJoint> CornerJoints { get; } = Enum.GetValues<CornerJoint>();

    [ObservableProperty]
    private CornerJoint cornerJoint;


    /// <summary>
    /// Nome del file di sezione allegato.
    /// </summary>
    [ObservableProperty]
    private string? sectionFileName;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un profilo esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Informazioni sulla sezione importata (ingombro, entità, avvisi).
    /// </summary>
    [ObservableProperty]
    private string? sectionInfo;

    /// <summary>
    /// ViewModel delle regole di costo per il profilo selezionato.
    /// </summary>
    [ObservableProperty]
    private CostRulesViewModel? costRules;

    /// <summary>
    /// Costruttore del ViewModel lista profili.
    /// </summary>
    /// <param name="service">Servizio applicativo profili.</param>
    /// <param name="systemId">Identificativo del sistema di appartenenza.</param>
    /// <param name="costRules">Servizio applicativo regole di costo.</param>
    public ProfileListViewModel(ProfileService service, int systemId, CostRuleService costRules)
    {
        this.service = service;
        this.systemId = systemId;
        this.costRuleService = costRules;
    }

    /// <summary>
    /// Ricarica la lista dei profili del sistema.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        var list = await service.ListBySystemAsync(systemId, ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in list)
        {
            Items.Add(item);
        }
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnSelectedItemChanged(Profile? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Description = value.Description;
            Role = value.Role;
            FaceWidth = value.Dimensions.FaceWidth;
            Depth = value.Dimensions.Depth;
            Overlap = value.Dimensions.Overlap;
            Rebate = value.Dimensions.Rebate;
            GlazingDepth = value.Dimensions.GlazingDepth;
            Clearance = value.Dimensions.Clearance;
            WeightKgPerMeter = value.WeightKgPerMeter;
            BarLengthMm = value.BarLengthMm;
            WeldAllowanceMm = value.WeldAllowanceMm;
            HardwareChannelMm = value.HardwareChannelMm;
            FrameInnerRebateMm = value.FrameInnerRebateMm;
            MeetingOverlapMm = value.MeetingOverlapMm;
            CornerJoint = value.CornerJoint;
            SectionFileName = value.SectionFileName;
            IsEditingExisting = true;

            CostRules = new CostRulesViewModel(costRuleService, CostItemKind.Profile, value.Id);
            _ = CostRules.LoadCommand.ExecuteAsync(null);
        }
        else
        {
            CostRules = null;
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo profilo.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Description = string.Empty;
        Role = ProfileRole.Frame;
        FaceWidth = null;
        Depth = null;
        Overlap = 0m;
        Rebate = 0m;
        GlazingDepth = 0m;
        Clearance = 0m;
        WeightKgPerMeter = 0m;
        BarLengthMm = 6000m;
        WeldAllowanceMm = 0m;
        HardwareChannelMm = null;
        FrameInnerRebateMm = null;
        MeetingOverlapMm = null;
        CornerJoint = CornerJoint.Miter45;
        SectionFileName = null;
        SectionInfo = null;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Salva il profilo (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var dimensions = new ProfileDimensions(
                FaceWidth ?? 0m,
                Depth ?? 0m,
                Overlap ?? 0m,
                Rebate ?? 0m,
                GlazingDepth ?? 0m,
                Clearance ?? 0m);

            var input = new ProfileInput(
                Code,
                Description,
                Role,
                dimensions,
                WeightKgPerMeter ?? 0m,
                (int)(BarLengthMm ?? 6000m),
                WeldAllowanceMm ?? 0m,
                HardwareChannelMm,
                FrameInnerRebateMm,
                MeetingOverlapMm,
                CornerJoint);

            int savedId;

            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(SelectedItem.Id, input, CancellationToken.None);
                savedId = SelectedItem.Id;
            }
            else
            {
                var created = await service.CreateAsync(systemId, input, CancellationToken.None);
                savedId = created.Id;
            }

            await LoadAsync();
            SelectedItem = Items.FirstOrDefault(p => p.Id == savedId);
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
    /// Attiva o disattiva il profilo selezionato.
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
    /// Allega il file di sezione al profilo selezionato.
    /// </summary>
    /// <param name="fileName">Nome del file da allegare.</param>
    /// <param name="content">Contenuto binario del file.</param>
    public async Task AttachSectionAsync(string fileName, byte[] content)
    {
        if (SelectedItem is null)
        {
            return;
        }

        try
        {
            var result = await service.AttachSectionAsync(SelectedItem.Id, fileName, content, CancellationToken.None);

            var info = $"Ingombro {result.Width:N2} × {result.Height:N2} mm, {result.EntityCount} entità";
            if (result.Warnings.Count > 0)
            {
                info += ", " + string.Join("; ", result.Warnings);
            }

            SectionInfo = info;

            await LoadAsync();
            SelectedItem = Items.FirstOrDefault(p => p.Id == SelectedItem.Id);
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
