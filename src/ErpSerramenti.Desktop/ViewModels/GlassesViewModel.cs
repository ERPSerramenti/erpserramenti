using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei vetri di catalogo.
/// </summary>
public partial class GlassesViewModel : ViewModelBase, ILoadablePage
{
    private readonly GlassService service;
    private readonly CostRuleService costRuleService;

    /// <summary>
    /// Collezione dei vetri visualizzati.
    /// </summary>
    public ObservableCollection<Glass> Items { get; } = [];

    /// <summary>
    /// Vetro selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private Glass? selectedItem;

    /// <summary>
    /// Indica se mostrare anche i vetri disattivati.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice del vetro in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Descrizione del vetro in modifica.
    /// </summary>
    [ObservableProperty]
    private string description = string.Empty;

    /// <summary>
    /// Spessore del vetro in decimi di millimetro.
    /// </summary>
    [ObservableProperty]
    private decimal? thicknessMm;

    /// <summary>
    /// Composizione del vetro (es. 4+16+4).
    /// </summary>
    [ObservableProperty]
    private string? composition;

    /// <summary>
    /// Indica se il vetro è un vetrocamera.
    /// </summary>
    [ObservableProperty]
    private bool isInsulatedUnit;

    /// <summary>
    /// Trasmittanza termica del vetro.
    /// </summary>
    [ObservableProperty]
    private decimal? ug;

    /// <summary>
    /// Fattore g solare.
    /// </summary>
    [ObservableProperty]
    private decimal? g;

    /// <summary>
    /// Abbattimento acustico in dB.
    /// </summary>
    [ObservableProperty]
    private decimal? rw;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un vetro esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// ViewModel delle regole di costo per il vetro selezionato.
    /// </summary>
    [ObservableProperty]
    private CostRulesViewModel? costRules;

    /// <summary>
    /// Costruttore del ViewModel vetri.
    /// </summary>
    /// <param name="service">Servizio applicativo vetri.</param>
    /// <param name="costRules">Servizio applicativo regole di costo.</param>
    public GlassesViewModel(GlassService service, CostRuleService costRules)
    {
        this.service = service;
        this.costRuleService = costRules;
    }

    /// <summary>
    /// Ricarica la lista dei vetri.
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

    partial void OnSelectedItemChanged(Glass? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Description = value.Description;
            ThicknessMm = value.ThicknessMm;
            Composition = value.Composition;
            IsInsulatedUnit = value.IsInsulatedUnit;
            Ug = value.Ug;
            G = value.G;
            Rw = value.Rw;
            IsEditingExisting = true;

            CostRules = new CostRulesViewModel(costRuleService, CostItemKind.Glass, value.Id);
            _ = CostRules.LoadCommand.ExecuteAsync(null);
        }
        else
        {
            CostRules = null;
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo vetro.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Description = string.Empty;
        ThicknessMm = 0m;
        Composition = null;
        IsInsulatedUnit = false;
        Ug = null;
        G = null;
        Rw = null;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Salva il vetro (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var input = new GlassInput(
                Code,
                Description,
                ThicknessMm ?? 0m,
                Composition,
                IsInsulatedUnit,
                Ug,
                G,
                Rw is null ? null : (int)Rw,
                null);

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
    /// Attiva o disattiva il vetro selezionato.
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
