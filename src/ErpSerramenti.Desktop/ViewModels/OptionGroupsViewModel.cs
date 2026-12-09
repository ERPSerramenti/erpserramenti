using System.Collections.ObjectModel;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei gruppi di opzioni.
/// </summary>
public partial class OptionGroupsViewModel : ViewModelBase, ILoadablePage
{
    private readonly OptionGroupService service;

    /// <summary>
    /// Collezione dei gruppi di opzioni visualizzati.
    /// </summary>
    public ObservableCollection<OptionGroup> Items { get; } = [];

    /// <summary>
    /// Gruppo selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private OptionGroup? selectedItem;

    /// <summary>
    /// Indica se mostrare anche i gruppi disattivati.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice del gruppo in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome del gruppo in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Indica se il gruppo è obbligatorio.
    /// </summary>
    [ObservableProperty]
    private bool isRequired;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un gruppo esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Valori del gruppo selezionato.
    /// </summary>
    public ObservableCollection<OptionValue> Values { get; } = [];

    /// <summary>
    /// Valore selezionato nella lista dei valori.
    /// </summary>
    [ObservableProperty]
    private OptionValue? selectedValue;

    /// <summary>
    /// Codice del nuovo valore.
    /// </summary>
    [ObservableProperty]
    private string valueCode = string.Empty;

    /// <summary>
    /// Nome del nuovo valore.
    /// </summary>
    [ObservableProperty]
    private string valueName = string.Empty;

    /// <summary>
    /// Costruttore del ViewModel gruppi di opzioni.
    /// </summary>
    /// <param name="service">Servizio applicativo gruppi di opzioni.</param>
    public OptionGroupsViewModel(OptionGroupService service)
    {
        this.service = service;
    }

    /// <summary>
    /// Ricarica la lista dei gruppi di opzioni.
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

    partial void OnSelectedItemChanged(OptionGroup? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            IsRequired = value.IsRequired;
            IsEditingExisting = true;
            RefreshValues(value);
        }
        else
        {
            Values.Clear();
        }
    }

    private void RefreshValues(OptionGroup group)
    {
        Values.Clear();
        foreach (var v in group.Values)
        {
            Values.Add(v);
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo gruppo.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        IsRequired = false;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
        Values.Clear();
        SelectedValue = null;
        ValueCode = string.Empty;
        ValueName = string.Empty;
    }

    /// <summary>
    /// Salva il gruppo (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(SelectedItem.Id, Code, Name, IsRequired, CancellationToken.None);
            }
            else
            {
                await service.CreateAsync(Code, Name, IsRequired, CancellationToken.None);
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
    /// Attiva o disattiva il gruppo selezionato.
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
    /// Elimina il gruppo selezionato.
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
            SelectedItem = null;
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
    /// Aggiunge un valore al gruppo selezionato.
    /// </summary>
    [RelayCommand]
    private async Task AddValueAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        try
        {
            var groupId = SelectedItem.Id;
            var vCode = ValueCode;
            var vName = ValueName;
            await service.EditAsync(groupId, g => g.AddValue(vCode, vName), CancellationToken.None);
            ValueCode = string.Empty;
            ValueName = string.Empty;
            await ReloadSelectedGroupAsync();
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
    /// Rimuove il valore selezionato dal gruppo.
    /// </summary>
    [RelayCommand]
    private async Task RemoveValueAsync()
    {
        if (SelectedItem is null || SelectedValue is null)
        {
            return;
        }

        try
        {
            var groupId = SelectedItem.Id;
            var valueId = SelectedValue.Id;
            await service.EditAsync(groupId, g => g.RemoveValue(valueId), CancellationToken.None);
            SelectedValue = null;
            await ReloadSelectedGroupAsync();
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

    private async Task ReloadSelectedGroupAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        var updated = await service.GetAsync(SelectedItem.Id, CancellationToken.None);
        if (updated is not null)
        {
            RefreshValues(updated);
        }
    }
}
