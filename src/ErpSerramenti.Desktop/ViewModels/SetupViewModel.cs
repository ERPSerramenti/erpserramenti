using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la creazione del primo utente amministratore (setup iniziale).
/// </summary>
public partial class SetupViewModel : ViewModelBase
{
    private readonly AuthService _auth;
    private readonly Action _onCompleted;

    /// <summary>
    /// Il nome utente del nuovo amministratore.
    /// </summary>
    [ObservableProperty]
    public partial string Username { get; set; } = "admin";

    /// <summary>
    /// Il nome visualizzato del nuovo amministratore.
    /// </summary>
    [ObservableProperty]
    public partial string DisplayName { get; set; } = "Amministratore";

    /// <summary>
    /// La password del nuovo amministratore.
    /// </summary>
    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    /// <summary>
    /// La conferma della password.
    /// </summary>
    [ObservableProperty]
    public partial string ConfirmPassword { get; set; } = string.Empty;

    /// <summary>
    /// Il messaggio di errore eventuale.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="SetupViewModel"/>.
    /// </summary>
    /// <param name="auth">Servizio di autenticazione.</param>
    /// <param name="onCompleted">Callback da invocare al completamento del setup.</param>
    public SetupViewModel(AuthService auth, Action onCompleted)
    {
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _onCompleted = onCompleted ?? throw new ArgumentNullException(nameof(onCompleted));
    }

    /// <summary>
    /// Crea il primo utente amministratore del sistema.
    /// </summary>
    [RelayCommand]
    private async Task CreateAsync()
    {
        ErrorMessage = null;

        if (Password != ConfirmPassword)
        {
            ErrorMessage = "Le password non coincidono.";
            return;
        }

        try
        {
            await _auth.CreateInitialAdministratorAsync(
                Username, DisplayName, Password, CancellationToken.None).ConfigureAwait(false);
            _onCompleted();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
