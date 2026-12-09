using System.Collections.ObjectModel;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione delle tipologie di apertura.
/// </summary>
public partial class OpeningTypesViewModel : ViewModelBase, ILoadablePage
{
    private readonly OpeningTypeService service;

    /// <summary>
    /// Collezione delle tipologie di apertura visualizzate.
    /// </summary>
    public ObservableCollection<OpeningType> Items { get; } = [];

    /// <summary>
    /// Tipologia di apertura selezionata nella lista.
    /// </summary>
    [ObservableProperty]
    private OpeningType? selectedItem;

    /// <summary>
    /// Indica se mostrare anche le tipologie disattivate.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice della tipologia in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome della tipologia in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Tipo di apertura selezionato.
    /// </summary>
    [ObservableProperty]
    private OpeningKind selectedKind;

    /// <summary>
    /// Numero di ante della tipologia.
    /// </summary>
    [ObservableProperty]
    private decimal? sashCount;

    /// <summary>
    /// Larghezza minima in millimetri.
    /// </summary>
    [ObservableProperty]
    private decimal? minWidthMm;

    /// <summary>
    /// Larghezza massima in millimetri.
    /// </summary>
    [ObservableProperty]
    private decimal? maxWidthMm;

    /// <summary>
    /// Altezza minima in millimetri.
    /// </summary>
    [ObservableProperty]
    private decimal? minHeightMm;

    /// <summary>
    /// Altezza massima in millimetri.
    /// </summary>
    [ObservableProperty]
    private decimal? maxHeightMm;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando una tipologia esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Lista dei valori dell'enum OpeningKind per la ComboBox.
    /// </summary>
    public IReadOnlyList<OpeningKind> OpeningKinds { get; } =
        [.. Enum.GetValues<OpeningKind>()];

    /// <summary>
    /// Lista dei valori dell'enum HandSide per la ComboBox varianti.
    /// </summary>
    public IReadOnlyList<HandSide> HandSides { get; } =
        [.. Enum.GetValues<HandSide>()];

    /// <summary>
    /// Variante selezionata nella lista delle varianti.
    /// </summary>
    [ObservableProperty]
    private OpeningLayout? selectedLayout;

    /// <summary>
    /// Codice della nuova variante.
    /// </summary>
    [ObservableProperty]
    private string layoutCode = string.Empty;

    /// <summary>
    /// Nome della nuova variante.
    /// </summary>
    [ObservableProperty]
    private string layoutName = string.Empty;

    /// <summary>
    /// Fianco dell'anta principale della nuova variante.
    /// </summary>
    [ObservableProperty]
    private HandSide layoutMainSashSide;

    /// <summary>
    /// Indica se la nuova variante ha la maniglia.
    /// </summary>
    [ObservableProperty]
    private bool layoutWithHandle;

    /// <summary>
    /// Costruttore del ViewModel tipologie di apertura.
    /// </summary>
    /// <param name="service">Servizio applicativo tipologie di apertura.</param>
    public OpeningTypesViewModel(OpeningTypeService service)
    {
        this.service = service;
    }

    /// <summary>
    /// Ricarica la lista delle tipologie di apertura.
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

    partial void OnSelectedItemChanged(OpeningType? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            SelectedKind = value.Kind;
            SashCount = value.SashCount;
            MinWidthMm = value.MinWidthMm;
            MaxWidthMm = value.MaxWidthMm;
            MinHeightMm = value.MinHeightMm;
            MaxHeightMm = value.MaxHeightMm;
            IsEditingExisting = true;
        }
        else
        {
            IsEditingExisting = false;
        }
    }

    /// <summary>
    /// Prepara la creazione di una nuova tipologia di apertura.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        SelectedKind = OpeningKind.Fixed;
        SashCount = 1m;
        MinWidthMm = 0m;
        MaxWidthMm = 0m;
        MinHeightMm = 0m;
        MaxHeightMm = 0m;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Salva la tipologia di apertura (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var sash = (int)(SashCount ?? 1m);
            var minW = (int)(MinWidthMm ?? 0m);
            var maxW = (int)(MaxWidthMm ?? 0m);
            var minH = (int)(MinHeightMm ?? 0m);
            var maxH = (int)(MaxHeightMm ?? 0m);

            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(
                    SelectedItem.Id, Code, Name, SelectedKind, sash,
                    minW, maxW, minH, maxH, CancellationToken.None);
            }
            else
            {
                await service.CreateAsync(
                    Code, Name, SelectedKind, sash,
                    minW, maxW, minH, maxH, CancellationToken.None);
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
    /// Attiva o disattiva la tipologia di apertura selezionata.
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
    /// Elimina la tipologia di apertura selezionata.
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
    /// Aggiunge una nuova variante alla tipologia selezionata.
    /// </summary>
    [RelayCommand]
    private async Task AddLayoutAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        try
        {
            var id = SelectedItem.Id;
            var code = LayoutCode;
            var name = LayoutName;
            var side = LayoutMainSashSide;
            var handle = LayoutWithHandle;

            await service.EditAsync(id, t => t.AddLayout(code, name, side, handle), CancellationToken.None);
            await ReloadSelectedAsync(id);

            LayoutCode = string.Empty;
            LayoutName = string.Empty;
            LayoutMainSashSide = HandSide.None;
            LayoutWithHandle = false;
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
    /// Rimuove la variante selezionata dalla tipologia.
    /// </summary>
    [RelayCommand]
    private async Task RemoveLayoutAsync()
    {
        if (SelectedItem is null || SelectedLayout is null)
        {
            return;
        }

        try
        {
            var id = SelectedItem.Id;
            var layoutId = SelectedLayout.Id;

            await service.EditAsync(id, t => t.RemoveLayout(layoutId), CancellationToken.None);
            await ReloadSelectedAsync(id);

            SelectedLayout = null;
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

    private async Task ReloadSelectedAsync(int id)
    {
        var updated = await service.GetAsync(id, CancellationToken.None);
        if (updated is not null)
        {
            var index = Items.IndexOf(Items.First(i => i.Id == id));
            if (index >= 0)
            {
                Items[index] = updated;
            }

            SelectedItem = updated;
        }
    }
}
