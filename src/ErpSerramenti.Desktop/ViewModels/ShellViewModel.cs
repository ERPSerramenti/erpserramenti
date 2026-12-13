using CommunityToolkit.Mvvm.ComponentModel;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel principale della shell dell'applicazione.
/// Gestisce la navigazione tra le pagine di autenticazione, setup e area principale.
/// </summary>
public partial class ShellViewModel : ViewModelBase
{
    private readonly AuthService _auth;
    private readonly ICurrentUser _currentUser;
    private readonly IServiceProvider _services;

    // La chat resta la stessa finché l'utente non esce, così la conversazione non si perde cambiando pagina.
    private ViewModelBase? _chatPage;

    /// <summary>
    /// La pagina corrente visualizzata nella shell.
    /// </summary>
    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="ShellViewModel"/>.
    /// </summary>
    /// <param name="auth">Servizio di autenticazione.</param>
    /// <param name="currentUser">Sessione corrente.</param>
    /// <param name="services">Provider dei servizi per la risoluzione delle dipendenze.</param>
    public ShellViewModel(AuthService auth, ICurrentUser currentUser, IServiceProvider services)
    {
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>
    /// Inizializza la shell determinando quale pagina mostrare all'avvio.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            if (await _auth.NeedsInitialSetupAsync(CancellationToken.None).ConfigureAwait(false))
            {
                CurrentPage = new SetupViewModel(_auth, ShowLogin);
            }
            else
            {
                ShowLogin();
            }
        }
        catch (Exception ex)
        {
            CurrentPage = new ErrorViewModel("Impossibile collegarsi al database: " + ex.Message);
        }
    }

    private void ShowLogin()
    {
        CurrentPage = new LoginViewModel(_auth, OnLoggedIn);
    }

    private void OnLoggedIn()
    {
        _chatPage = null;
        var main = new MainViewModel(_currentUser, Logout, CreatePage);
        _services.GetRequiredService<AssistantNavigator>().Handler = main.OpenModule;
        CurrentPage = main;
    }

    private void Logout()
    {
        _services.GetRequiredService<AssistantNavigator>().Handler = null;
        _chatPage = null;
        _auth.Logout();
        ShowLogin();
    }

    private ViewModelBase? CreatePage(string key)
    {
        return key switch
        {
            "chat" => _chatPage ??= CreatePage<ChatViewModel>(),
            "parties" => CreatePage<PartiesViewModel>(),
            "profiles" => CreatePage<ProfileSystemsViewModel>(),
            "materials" => CreatePage<MaterialsViewModel>(),
            "pricelists" => CreatePage<PriceListsViewModel>(),
            "documents" => CreatePage<SalesDocumentsViewModel>(),
            "production" => CreatePage<ProductionViewModel>(),
            "catalog" => CreatePage<TechnicalCatalogViewModel>(),
            "settings" => CreatePage<UsersViewModel>(),
            "ai" => CreatePage<AiSettingsViewModel>(),
            _ => null,
        };
    }

    private ViewModelBase CreatePage<T>() where T : ViewModelBase, ILoadablePage
    {
        var vm = _services.GetRequiredService<T>();
        _ = vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }
}
