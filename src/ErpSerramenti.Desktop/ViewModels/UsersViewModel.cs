using System.Collections.ObjectModel;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Identity;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione degli utenti.
/// </summary>
public partial class UsersViewModel : ViewModelBase, ILoadablePage
{
    private readonly UserAdminService service;

    /// <summary>
    /// Ruoli utente disponibili.
    /// </summary>
    public static IReadOnlyList<UserRole> Roles { get; } = Enum.GetValues<UserRole>();

    /// <summary>
    /// Collezione degli utenti visualizzati.
    /// </summary>
    public ObservableCollection<User> Items { get; } = [];

    /// <summary>
    /// Utente selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private User? selectedItem;

    /// <summary>
    /// Nome utente in modifica.
    /// </summary>
    [ObservableProperty]
    private string username = string.Empty;

    /// <summary>
    /// Nome e cognome dell'utente in modifica.
    /// </summary>
    [ObservableProperty]
    private string displayName = string.Empty;

    /// <summary>
    /// Email dell'utente in modifica.
    /// </summary>
    [ObservableProperty]
    private string email = string.Empty;

    /// <summary>
    /// Ruolo selezionato per l'utente in modifica.
    /// </summary>
    [ObservableProperty]
    private UserRole selectedRole;

    /// <summary>
    /// Password per la creazione o il cambio password.
    /// </summary>
    [ObservableProperty]
    private string password = string.Empty;

    /// <summary>
    /// Conferma della password.
    /// </summary>
    [ObservableProperty]
    private string confirmPassword = string.Empty;

    /// <summary>
    /// Indica se si sta modificando un utente esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Messaggio informativo da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? infoMessage;

    /// <summary>
    /// Titolo dinamico per il campo password.
    /// </summary>
    public string PasswordTitle => IsEditingExisting
        ? "Nuova password (lascia vuoto per non cambiarla)"
        : "Password (almeno 8 caratteri)";

    /// <summary>
    /// Costruttore del ViewModel utenti.
    /// </summary>
    /// <param name="service">Servizio applicativo amministrazione utenti.</param>
    public UsersViewModel(UserAdminService service)
    {
        this.service = service;
    }

    /// <summary>
    /// Ricarica la lista degli utenti.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            var list = await service.ListAsync(CancellationToken.None);
            Items.Clear();
            foreach (var item in list)
            {
                Items.Add(item);
            }
        }
        catch (DomainException ex)
        {
            Items.Clear();
            ErrorMessage = ex.Message;
        }
    }

    partial void OnIsEditingExistingChanged(bool value) => OnPropertyChanged(nameof(PasswordTitle));

    partial void OnSelectedItemChanged(User? value)
    {
        if (value is not null)
        {
            Username = value.Username;
            DisplayName = value.DisplayName;
            Email = value.Email ?? string.Empty;
            SelectedRole = value.Role;
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            IsEditingExisting = true;
        }
    }

    /// <summary>
    /// Prepara la creazione di un nuovo utente.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Username = string.Empty;
        DisplayName = string.Empty;
        Email = string.Empty;
        SelectedRole = UserRole.Office;
        Password = string.Empty;
        ConfirmPassword = string.Empty;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
        InfoMessage = null;
    }

    /// <summary>
    /// Salva l'utente (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        InfoMessage = null;

        if (!string.IsNullOrEmpty(Password) && Password != ConfirmPassword)
        {
            ErrorMessage = "Le due password non coincidono.";
            return;
        }

        try
        {
            if (IsEditingExisting && SelectedItem is not null)
            {
                int id = SelectedItem.Id;
                await service.UpdateAsync(id, DisplayName, Email, SelectedRole, CancellationToken.None);

                if (!string.IsNullOrEmpty(Password))
                {
                    await service.ResetPasswordAsync(id, Password, CancellationToken.None);
                    InfoMessage = "Utente salvato e password cambiata.";
                }
                else
                {
                    InfoMessage = "Utente salvato.";
                }

                await LoadAsync();
                SelectedItem = Items.FirstOrDefault(u => u.Id == id);
                Password = string.Empty;
                ConfirmPassword = string.Empty;
            }
            else
            {
                await service.CreateAsync(Username, DisplayName, Email, SelectedRole, Password ?? string.Empty, CancellationToken.None);
                InfoMessage = "Utente salvato.";
                await LoadAsync();
                Password = string.Empty;
                ConfirmPassword = string.Empty;
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Attiva o disattiva l'utente selezionato.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        try
        {
            bool newState = !SelectedItem.IsActive;
            await service.SetActiveAsync(SelectedItem.Id, newState, CancellationToken.None);
            await LoadAsync();
            InfoMessage = newState ? "Utente attivato." : "Utente disattivato.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
