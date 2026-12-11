using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Infrastructure.Persistence;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la procedura guidata di scelta del database al primo avvio.
/// </summary>
public partial class DatabaseChoiceViewModel : ViewModelBase
{
    [ObservableProperty]
    private bool _isLocal = true;

    [ObservableProperty]
    private bool _isNetwork;

    [ObservableProperty]
    private string _host = "localhost";

    [ObservableProperty]
    private decimal? _port = 5432;

    [ObservableProperty]
    private string _database = "erpserramenti";

    [ObservableProperty]
    private string _username = "erp";

    [ObservableProperty]
    private string _password = "";

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _successMessage;

    [ObservableProperty]
    private bool _isBusy;

    /// <summary>Opzioni database scelte dall'utente, valorizzate dopo il completamento.</summary>
    public DatabaseOptions? Result { get; private set; }

    /// <summary>Evento sollevato quando l'utente ha completato la scelta.</summary>
    public event EventHandler? Completed;

    /// <summary>Percorso locale dove verranno salvati i dati in modalità SQLite.</summary>
    public string LocalPathText => "I dati saranno salvati in: " + DatabaseSetup.DefaultSqlitePath;

    /// <summary>
    /// Crea una nuova istanza del ViewModel.
    /// </summary>
    /// <param name="suggested">Opzioni suggerite, se presenti.</param>
    public DatabaseChoiceViewModel(DatabaseOptions? suggested)
    {
        if (suggested is { Provider: DatabaseProvider.PostgreSql } &&
            !string.IsNullOrWhiteSpace(suggested.ConnectionString))
        {
            var (host, port, database, username, password) =
                DatabaseSetup.ParsePostgres(suggested.ConnectionString);
            _host = host;
            _port = port;
            _database = database;
            _username = username;
            _password = password;
            _isLocal = false;
            _isNetwork = true;
        }
        else
        {
            _isLocal = true;
        }
    }

    partial void OnIsLocalChanged(bool value)
    {
        if (value)
        {
            IsNetwork = false;
            ErrorMessage = null;
            SuccessMessage = null;
        }
    }

    partial void OnIsNetworkChanged(bool value)
    {
        if (value)
        {
            IsLocal = false;
            ErrorMessage = null;
            SuccessMessage = null;
        }
    }

    private DatabaseOptions BuildOptions()
    {
        if (IsLocal)
        {
            return new DatabaseOptions
            {
                Provider = DatabaseProvider.Sqlite,
                ConnectionString = DatabaseSetup.SqliteConnectionString(DatabaseSetup.DefaultSqlitePath)
            };
        }

        return new DatabaseOptions
        {
            Provider = DatabaseProvider.PostgreSql,
            ConnectionString = DatabaseSetup.PostgresConnectionString(
                Host.Trim(),
                (int)(Port ?? 5432),
                Database.Trim(),
                Username.Trim(),
                Password)
        };
    }

    private string? Validate()
    {
        if (IsNetwork)
        {
            if (string.IsNullOrWhiteSpace(Host) ||
                string.IsNullOrWhiteSpace(Database) ||
                string.IsNullOrWhiteSpace(Username))
            {
                return "Scrivi l'indirizzo del server, il nome del database e l'utente.";
            }
        }

        return null;
    }

    [RelayCommand]
    private async Task TestAsync()
    {
        var validationError = Validate();
        if (validationError is not null)
        {
            ErrorMessage = validationError;
            return;
        }

        IsBusy = true;
        try
        {
            var err = await DatabaseSetup.TestConnectionAsync(BuildOptions());
            ErrorMessage = err;
            SuccessMessage = err is null ? "Collegamento riuscito." : null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ContinueAsync()
    {
        var validationError = Validate();
        if (validationError is not null)
        {
            ErrorMessage = validationError;
            return;
        }

        IsBusy = true;
        try
        {
            var opts = BuildOptions();
            var err = await DatabaseSetup.TestConnectionAsync(opts);
            if (err is not null)
            {
                ErrorMessage = err;
                return;
            }

            DatabaseSetup.Save(opts);
            Result = opts;
            Completed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ErrorMessage = "Non riesco a salvare la scelta: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
