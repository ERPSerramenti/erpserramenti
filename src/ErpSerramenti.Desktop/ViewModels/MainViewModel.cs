using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Identity;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel dell'area principale dell'applicazione dopo il login.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly Action _onLogout;
    private readonly Func<string, ViewModelBase?> _pageFactory;

    /// <summary>
    /// Il nome visualizzato dell'utente autenticato.
    /// </summary>
    public string UserDisplayName { get; }

    /// <summary>
    /// L'elenco dei moduli disponibili nell'applicazione.
    /// </summary>
    public IReadOnlyList<ModuleItem> Modules { get; }

    /// <summary>
    /// Il modulo attualmente selezionato.
    /// </summary>
    [ObservableProperty]
    public partial ModuleItem? SelectedModule { get; set; }

    /// <summary>
    /// La pagina corrente del modulo selezionato.
    /// </summary>
    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="MainViewModel"/>.
    /// </summary>
    /// <param name="currentUser">La sessione corrente.</param>
    /// <param name="onLogout">Callback da invocare al logout.</param>
    /// <param name="pageFactory">Factory che crea la pagina per una chiave di modulo.</param>
    public MainViewModel(ICurrentUser currentUser, Action onLogout, Func<string, ViewModelBase?> pageFactory)
    {
        _onLogout = onLogout ?? throw new ArgumentNullException(nameof(onLogout));
        _pageFactory = pageFactory ?? throw new ArgumentNullException(nameof(pageFactory));
        UserDisplayName = currentUser.User?.DisplayName ?? string.Empty;

        Modules = new List<ModuleItem>
        {
            new("chat", "Assistente", "Chiedi all'AI: clienti, preventivi, listini, tipologie, profili"),
            new("parties", "Anagrafiche", "Clienti, fornitori e produttori di sistemi"),
            new("profiles", "Profili e sistemi", "Produttori, serie e profili importati da DXF/DWG"),
            new("materials", "Materiali e costi", "Costi di profili, vetri, ferramenta e accessori"),
            new("catalog", "Catalogo tecnico", "Tipologie di apertura, ferramenta, kit, opzioni e accessori"),
            new("pricelists", "Listini di vendita", "Listini tabellari e maggiorazioni"),
            new("documents", "Preventivi e ordini", "Documenti a posizioni configurate"),
            new("production", "Produzione", "Stampe e file di lavorazione degli ordini"),
            new("settings", "Impostazioni", "Azienda, utenti e numeratori"),
            new("ai", "Assistente AI", "Scelta dell'AI: Qwen locale, ChatGPT o Claude"),
        };

        SelectedModule = Modules[0];
    }

    /// <summary>
    /// Apre il modulo con la chiave indicata; restituisce false se non esiste.
    /// </summary>
    /// <param name="key">Chiave del modulo (es. "parties").</param>
    public bool OpenModule(string key)
    {
        var module = Modules.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase));
        if (module is null)
            return false;
        SelectedModule = module;
        return true;
    }

    partial void OnSelectedModuleChanged(ModuleItem? value)
    {
        CurrentPage = value is null ? null : _pageFactory(value.Key);
    }

    /// <summary>
    /// Esegue il logout dell'utente corrente.
    /// </summary>
    [RelayCommand]
    private void Logout()
    {
        _onLogout();
    }
}
