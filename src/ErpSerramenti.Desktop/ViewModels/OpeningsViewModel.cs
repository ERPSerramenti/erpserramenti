using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Desktop.Converters;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel della pagina Aperture del catalogo tecnico.
/// </summary>
public partial class OpeningsViewModel : ViewModelBase, ILoadablePage
{
    private readonly OpeningService service;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="OpeningsViewModel"/>.
    /// </summary>
    public OpeningsViewModel(OpeningService service)
    {
        this.service = service;
        Categories = new ObservableCollection<OpeningCategory>(
            Enum.GetValues<OpeningCategory>());
        Movements = new ObservableCollection<OpeningMovement>(
            Enum.GetValues<OpeningMovement>());
        Sides = new ObservableCollection<SashSide>(
            Enum.GetValues<SashSide>());
    }

    /// <summary>
    /// Lista delle aperture caricate.
    /// </summary>
    public ObservableCollection<Opening> Items { get; } = [];

    /// <summary>
    /// Apertura selezionata nella lista.
    /// </summary>
    [ObservableProperty]
    private Opening? selectedItem;

    /// <summary>
    /// Se vero, mostra anche le aperture disattivate.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private bool showInactive;

    /// <summary>
    /// Codice dell'apertura in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Nome dell'apertura in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Categoria dell'apertura (finestra o porta-finestra).
    /// </summary>
    [ObservableProperty]
    private OpeningCategory category;

    /// <summary>
    /// Movimento dell'anta.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private OpeningMovement movement = OpeningMovement.TiltTurn;

    /// <summary>
    /// Se l'anta ha la maniglia.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private bool hasHandle = true;

    /// <summary>
    /// Lato della maniglia.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private SashSide handleSide = SashSide.Left;

    /// <summary>
    /// Lato delle cerniere.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private SashSide hingeSide = SashSide.Right;

    /// <summary>
    /// Messaggio di errore da mostrare.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Messaggio di stato da mostrare.
    /// </summary>
    [ObservableProperty]
    private string? statusMessage;

    /// <summary>
    /// Se true si sta modificando un'apertura esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Lista delle categorie disponibili.
    /// </summary>
    public ObservableCollection<OpeningCategory> Categories { get; }

    /// <summary>
    /// Lista dei movimenti disponibili.
    /// </summary>
    public ObservableCollection<OpeningMovement> Movements { get; }

    /// <summary>
    /// Lista dei lati disponibili.
    /// </summary>
    public ObservableCollection<SashSide> Sides { get; }

    /// <summary>
    /// Descrizione sintetica dell'anta in modifica.
    /// </summary>
    public string Summary
    {
        get
        {
            var parts = new List<string>();
            parts.Add(ToDisplay(Movement));
            parts.Add($"cerniere a {ToDisplay(HingeSide).ToLowerInvariant()}");
            if (HasHandle)
                parts.Add($"maniglia a {ToDisplay(HandleSide).ToLowerInvariant()}");
            else
                parts.Add("senza maniglia");
            return string.Join(", ", parts);
        }
    }

    partial void OnShowInactiveChanged(bool value) => _ = LoadAsync();

    partial void OnSelectedItemChanged(Opening? value)
    {
        if (value is null)
        {
            IsEditingExisting = false;
            return;
        }

        IsEditingExisting = true;
        Code = value.Code;
        Name = value.Name;
        Category = value.Category;
        Movement = value.Movement;
        HasHandle = value.HasHandle;
        HandleSide = value.HandleSide ?? SashSide.Left;
        HingeSide = value.HingeSide;
    }

    partial void OnMovementChanged(OpeningMovement value)
    {
        if (value == OpeningMovement.Fixed)
            HasHandle = false;
        else if (value == OpeningMovement.Tilt)
        {
            HingeSide = SashSide.Bottom;
            HandleSide = SashSide.Top;
        }
    }

    /// <summary>
    /// Carica la lista delle aperture.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            ErrorMessage = null;
            var list = await service.ListAsync(ShowInactive, CancellationToken.None);
            Items.Clear();
            foreach (var item in list)
                Items.Add(item);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Svuota i campi per creare una nuova apertura.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        SelectedItem = null;
        IsEditingExisting = false;
        Code = string.Empty;
        Name = string.Empty;
        Category = OpeningCategory.Window;
        Movement = OpeningMovement.TiltTurn;
        HasHandle = true;
        HandleSide = SashSide.Left;
        HingeSide = SashSide.Right;
        ErrorMessage = null;
        StatusMessage = null;
    }

    /// <summary>
    /// Salva l'apertura (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            var handleSideValue = HasHandle ? HandleSide : (SashSide?)null;

            Opening saved;
            if (IsEditingExisting && SelectedItem is not null)
            {
                saved = await service.UpdateAsync(
                    SelectedItem.Id, Code, Name, Category, Movement,
                    HasHandle, handleSideValue, HingeSide, CancellationToken.None);
            }
            else
            {
                saved = await service.CreateAsync(
                    Code, Name, Category, Movement,
                    HasHandle, handleSideValue, HingeSide, CancellationToken.None);
            }

            await LoadAsync();
            SelectedItem = Items.FirstOrDefault(i => i.Id == saved.Id);
            StatusMessage = "Apertura salvata.";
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
    /// Attiva o disattiva l'apertura selezionata.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is not { } item) return;

        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            await service.SetActiveAsync(item.Id, !item.IsActive, CancellationToken.None);
            await LoadAsync();
            SelectedItem = Items.FirstOrDefault(i => i.Id == item.Id);
            StatusMessage = SelectedItem?.IsActive ?? !item.IsActive
                ? "Apertura attivata."
                : "Apertura disattivata.";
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
    /// Elimina l'apertura selezionata.
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem is null) return;

        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            await service.DeleteAsync(SelectedItem.Id, CancellationToken.None);
            await LoadAsync();
            SelectedItem = null;
            StatusMessage = "Apertura eliminata.";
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

    private static string ToDisplay(object value) =>
        EnumDisplayConverter.Instance.Convert(value, typeof(string), null, CultureInfo.CurrentCulture)?.ToString()
        ?? value.ToString()!;
}
