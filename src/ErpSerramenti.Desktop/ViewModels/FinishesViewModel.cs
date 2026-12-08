using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione delle finiture.
/// </summary>
public partial class FinishesViewModel : ViewModelBase, ILoadablePage
{
    private readonly FinishService service;

    /// <summary>
    /// Tipi di finitura disponibili.
    /// </summary>
    public static IReadOnlyList<FinishType> Types { get; } = Enum.GetValues<FinishType>();

    /// <summary>
    /// Lat di applicazione finitura disponibili.
    /// </summary>
    public static IReadOnlyList<FinishSide> Sides { get; } = Enum.GetValues<FinishSide>();

    /// <summary>
    /// Unità di costo disponibili.
    /// </summary>
    public static IReadOnlyList<CostUnit> CostUnits { get; } = [CostUnit.PerMeter, CostUnit.PerKilogram];

    /// <summary>
    /// Collezione delle finiture visualizzate.
    /// </summary>
    public ObservableCollection<Finish> Items { get; } = [];

    /// <summary>
    /// Finitura selezionata nella lista.
    /// </summary>
    [ObservableProperty]
    private Finish? selectedItem;

    /// <summary>
    /// Indica se mostrare anche le finiture disattivate.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice della finitura in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome della finitura in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Riferimento colore (RAL o codice pellicola).
    /// </summary>
    [ObservableProperty]
    private string? colorReference;

    /// <summary>
    /// Tipologia di finitura.
    /// </summary>
    [ObservableProperty]
    private FinishType type;

    /// <summary>
    /// Lato di applicazione della finitura.
    /// </summary>
    [ObservableProperty]
    private FinishSide side;

    /// <summary>
    /// Unità di misura del costo.
    /// </summary>
    [ObservableProperty]
    private CostUnit costUnit = CostUnit.PerMeter;

    /// <summary>
    /// Importo del costo.
    /// </summary>
    [ObservableProperty]
    private decimal? costAmount;

    /// <summary>
    /// Percentuale di maggiorazione per la vendita.
    /// </summary>
    [ObservableProperty]
    private decimal? salesSurchargePercent;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando una finitura esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Costruttore del ViewModel finiture.
    /// </summary>
    /// <param name="service">Servizio applicativo finiture.</param>
    public FinishesViewModel(FinishService service)
    {
        this.service = service;
    }

    /// <summary>
    /// Ricarica la lista delle finiture.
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
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnSelectedItemChanged(Finish? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            ColorReference = value.ColorReference;
            Type = value.Type;
            Side = value.Side;
            CostUnit = value.CostUnit;
            CostAmount = value.CostAmount;
            SalesSurchargePercent = value.SalesSurchargePercent;
            IsEditingExisting = true;
        }
    }

    /// <summary>
    /// Prepara la creazione di una nuova finitura.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        ColorReference = null;
        Type = FinishType.Painted;
        Side = FinishSide.Both;
        CostUnit = CostUnit.PerMeter;
        CostAmount = 0m;
        SalesSurchargePercent = 0m;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Salva la finitura (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var input = new FinishInput(
                Code,
                Name,
                Type,
                Side,
                ColorReference,
                CostUnit,
                CostAmount ?? 0m,
                SalesSurchargePercent ?? 0m);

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
    /// Attiva o disattiva la finitura selezionata.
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
