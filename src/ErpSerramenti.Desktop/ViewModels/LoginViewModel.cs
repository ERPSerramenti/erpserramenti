using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Identity;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la pagina di login.
/// </summary>
public partial class LoginViewModel : ViewModelBase
{
    private readonly AuthService _auth;
    private readonly Action _onLoggedIn;

    /// <summary>
    /// Il nome utente inserito.
    /// </summary>
    [ObservableProperty]
    public partial string Username { get; set; } = string.Empty;

    /// <summary>
    /// La password inserita.
    /// </summary>
    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    /// <summary>
    /// Il messaggio di errore eventuale.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>
    /// Indica se un'operazione di login è in corso.
    /// </summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="LoginViewModel"/>.
    /// </summary>
    /// <param name="auth">Servizio di autenticazione.</param>
    /// <param name="onLoggedIn">Callback da invocare al login riuscito.</param>
    public LoginViewModel(AuthService auth, Action onLoggedIn)
    {
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _onLoggedIn = onLoggedIn ?? throw new ArgumentNullException(nameof(onLoggedIn));
    }

    /// <summary>
    /// Esegue il login con le credenziali inserite.
    /// </summary>
    [RelayCommand]
    private async Task LoginAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _auth.LoginAsync(Username, Password, CancellationToken.None).ConfigureAwait(false);
            if (result.Succeeded)
            {
                Password = string.Empty;
                _onLoggedIn();
            }
            else
            {
                ErrorMessage = result.Error;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
