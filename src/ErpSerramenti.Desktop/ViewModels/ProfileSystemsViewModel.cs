using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Profiles;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei sistemi di profilati.
/// </summary>
public partial class ProfileSystemsViewModel : ViewModelBase, ILoadablePage
{
    private readonly ProfileSystemService _systems;
    private readonly ProfileService _profiles;
    private readonly PartyService _parties;
    private readonly CostRuleService _costRules;

    /// <summary>Enum dei materiali disponibili.</summary>
    public static IReadOnlyList<ProfileMaterial> Materials { get; } = Enum.GetValues<ProfileMaterial>();

    /// <summary>Collezione dei sistemi di profilati caricati.</summary>
    public ObservableCollection<ProfileSystem> Items { get; } = [];

    /// <summary>Collezione dei produttori caricati.</summary>
    public ObservableCollection<Party> Manufacturers { get; } = [];

    /// <summary>Indica se mostrare anche i sistemi disattivati.</summary>
    [ObservableProperty]
    private bool _showInactive;

    /// <summary>Nome del sistema in modifica.</summary>
    [ObservableProperty]
    private string _systemName = string.Empty;

    /// <summary>Produttore selezionato.</summary>
    [ObservableProperty]
    private Party? _selectedManufacturer;

    /// <summary>Materiale del sistema.</summary>
    [ObservableProperty]
    private ProfileMaterial _material;

    /// <summary>Note del sistema.</summary>
    [ObservableProperty]
    private string? _notes;

    /// <summary>Messaggio di errore da mostrare.</summary>
    [ObservableProperty]
    private string _errorMessage = string.Empty;

    /// <summary>True se si sta modificando un sistema esistente.</summary>
    [ObservableProperty]
    private bool _isEditingExisting;

    /// <summary>ViewModel della lista profili per il sistema selezionato.</summary>
    [ObservableProperty]
    private ProfileListViewModel? _profileList;

    private ProfileSystem? _selectedItem;

    /// <summary>Sistema selezionato nella lista.</summary>
    public ProfileSystem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (SetProperty(ref _selectedItem, value))
                OnSelectedItemChanged(value);
        }
    }

    /// <summary>Crea una nuova istanza di <see cref="ProfileSystemsViewModel"/>.</summary>
    public ProfileSystemsViewModel(ProfileSystemService systems, ProfileService profiles, PartyService parties, CostRuleService costRules)
    {
        _systems = systems;
        _profiles = profiles;
        _parties = parties;
        _costRules = costRules;
    }

    /// <summary>Carica produttori e sistemi di profilati.</summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct)
    {
        try
        {
            ErrorMessage = string.Empty;

            var manufacturers = await _parties.SearchAsync(null, PartyRoleFilter.SystemManufacturers, false, ct);
            Manufacturers.Clear();
            foreach (var m in manufacturers)
                Manufacturers.Add(m);

            var items = await _systems.ListAsync(null, ShowInactive, ct);
            Items.Clear();
            foreach (var item in items)
                Items.Add(item);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Errore nel caricamento: {ex.Message}";
        }
    }

    private void OnSelectedItemChanged(ProfileSystem? value)
    {
        if (value is not null)
        {
            SystemName = value.Name;
            Material = value.Material;
            Notes = value.Notes;
            SelectedManufacturer = Manufacturers.FirstOrDefault(m => m.Id == value.ManufacturerId);
            IsEditingExisting = true;
            ProfileList = new ProfileListViewModel(_profiles, value.Id, _costRules);
            _ = ProfileList.LoadCommand.ExecuteAsync(null);
        }
        else
        {
            ProfileList = null;
        }
    }

    /// <summary>Crea un nuovo sistema vuoto.</summary>
    [RelayCommand]
    private void New()
    {
        SelectedItem = null;
        SystemName = string.Empty;
        Material = Materials[0];
        Notes = null;
        SelectedManufacturer = null;
        IsEditingExisting = false;
        ErrorMessage = string.Empty;
    }

    /// <summary>Salva il sistema corrente (creazione o aggiornamento).</summary>
    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            ErrorMessage = string.Empty;

            if (SelectedManufacturer is null)
            {
                ErrorMessage = "Scegliere il produttore.";
                return;
            }

            if (IsEditingExisting && SelectedItem is not null)
            {
                await _systems.UpdateAsync(
                    SelectedItem.Id,
                    SelectedManufacturer.Id,
                    SystemName,
                    Material,
                    Notes,
                    ct);
            }
            else
            {
                var created = await _systems.CreateAsync(
                    SelectedManufacturer.Id,
                    SystemName,
                    Material,
                    Notes,
                    ct);
                Items.Add(created);
                SelectedItem = created;
            }

            await LoadAsync(ct);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            ErrorMessage = "Conflitto di concorrenza: il record è stato modificato da un altro utente.";
        }
    }

    /// <summary>Attiva o disattiva il sistema selezionato.</summary>
    [RelayCommand]
    private async Task ToggleActiveAsync(CancellationToken ct)
    {
        if (SelectedItem is null) return;

        try
        {
            ErrorMessage = string.Empty;
            await _systems.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, ct);
            await LoadAsync(ct);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
