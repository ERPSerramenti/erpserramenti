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
    /// Inizializza una nuova istanza di <see cref="MainViewModel"/>.
    /// </summary>
    /// <param name="currentUser">La sessione corrente.</param>
    /// <param name="onLogout">Callback da invocare al logout.</param>
    public MainViewModel(ICurrentUser currentUser, Action onLogout)
    {
        _onLogout = onLogout ?? throw new ArgumentNullException(nameof(onLogout));
        UserDisplayName = currentUser.User?.DisplayName ?? string.Empty;

        Modules = new List<ModuleItem>
        {
            new("Anagrafiche", "Clienti, fornitori e produttori di sistemi"),
            new("Profili e sistemi", "Produttori, serie e profili importati da DXF/DWG"),
            new("Materiali e costi", "Costi di profili, vetri, ferramenta e accessori"),
            new("Catalogo tecnico", "Tipologie di apertura, ferramenta, kit, opzioni e accessori"),
            new("Listini di vendita", "Listini tabellari e maggiorazioni"),
            new("Preventivi e ordini", "Documenti a posizioni configurate"),
            new("Impostazioni", "Azienda, utenti e numeratori"),
        };

        SelectedModule = Modules[0];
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
