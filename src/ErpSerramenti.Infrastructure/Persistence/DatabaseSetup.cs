using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using System.Net.Sockets;
using Npgsql;

namespace ErpSerramenti.Infrastructure.Persistence;

/// <summary>
/// Configurazione e test della connessione al database.
/// </summary>
public static class DatabaseSetup
{

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = true
    };

    /// <summary>
    /// Cartella dei dati dell'utente per ErpSerramenti.
    /// </summary>
    public static string SettingsFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ErpSerramenti");

    /// <summary>
    /// Percorso completo del file di configurazione del database.
    /// </summary>
    public static string SettingsPath =>
        Path.Combine(SettingsFolder, "database.json");

    /// <summary>
    /// Percorso predefinito del file SQLite.
    /// </summary>
    public static string DefaultSqlitePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ErpSerramenti",
            "erpserramenti.db");

    /// <summary>
    /// Carica le opzioni del database dal file JSON.
    /// </summary>
    /// <param name="path">Percorso del file; se nullo usa <see cref="SettingsPath"/>.</param>
    /// <returns>Le opzioni caricate, oppure <c>null</c> se il file non esiste o non è valido.</returns>
    public static DatabaseOptions? Load(string? path = null)
    {
        try
        {
            var filePath = path ?? SettingsPath;
            if (!File.Exists(filePath))
                return null;

            var json = File.ReadAllText(filePath);
            var options = JsonSerializer.Deserialize<DatabaseOptions>(json, JsonOptions);

            if (options is null || string.IsNullOrWhiteSpace(options.ConnectionString))
                return null;

            return options;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Salva le opzioni del database nel file JSON.
    /// </summary>
    /// <param name="options">Opzioni da salvare.</param>
    /// <param name="path">Percorso del file; se nullo usa <see cref="SettingsPath"/>.</param>
    public static void Save(DatabaseOptions options, string? path = null)
    {
        var filePath = path ?? SettingsPath;
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(options, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    /// <summary>
    /// Crea la cartella del file se manca e restituisce la connection string SQLite.
    /// </summary>
    /// <param name="filePath">Percorso del file SQLite.</param>
    /// <returns>La connection string per SQLite.</returns>
    public static string SqliteConnectionString(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return new SqliteConnectionStringBuilder { DataSource = filePath }.ToString();
    }

    /// <summary>
    /// Costruisce la connection string per PostgreSQL.
    /// </summary>
    /// <param name="host">Indirizzo del server.</param>
    /// <param name="port">Porta del server.</param>
    /// <param name="database">Nome del database.</param>
    /// <param name="username">Nome utente.</param>
    /// <param name="password">Password.</param>
    /// <returns>La connection string per PostgreSQL.</returns>
    public static string PostgresConnectionString(
        string host, int port, string database, string username, string password)
    {
        return new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = database,
            Username = username,
            Password = password,
            Timeout = 5
        }.ToString();
    }

    /// <summary>
    /// Estrae i parametri di connessione PostgreSQL da una connection string.
    /// </summary>
    /// <param name="connectionString">La connection string da analizzare.</param>
    /// <returns>Una tupla con Host, Port, Database, Username e Password.</returns>
    public static (string Host, int Port, string Database, string Username, string Password) ParsePostgres(
        string connectionString)
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            return (
                string.IsNullOrEmpty(builder.Host) ? "localhost" : builder.Host,
                builder.Port == 0 ? 5432 : builder.Port,
                string.IsNullOrEmpty(builder.Database) ? "erpserramenti" : builder.Database,
                string.IsNullOrEmpty(builder.Username) ? "erp" : builder.Username,
                builder.Password ?? string.Empty
            );
        }
        catch (ArgumentException)
        {
            return ("localhost", 5432, "erpserramenti", "erp", string.Empty);
        }
    }

    /// <summary>
    /// Testa la connessione al database.
    /// </summary>
    /// <param name="options">Opzioni di connessione.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns><c>null</c> se la connessione riesce, altrimenti un messaggio di errore in italiano.</returns>
    public static async Task<string?> TestConnectionAsync(
        DatabaseOptions options, CancellationToken ct = default)
    {
        try
        {
            if (options.Provider == DatabaseProvider.Sqlite)
            {
                await using var connection = new SqliteConnection(options.ConnectionString);
                await connection.OpenAsync(ct);
                await connection.CloseAsync();
                // Su Windows la connessione tenuta nel pool blocca il file: la si libera subito
                SqliteConnection.ClearPool(connection);
                return null;
            }

            // PostgreSQL
            await using var pgConnection = new NpgsqlConnection(options.ConnectionString);
            await pgConnection.OpenAsync(ct);
            return null;
        }
        catch (PostgresException pgEx) when (pgEx.SqlState == "3D000")
        {
            // Database non esiste: riprova collegandosi al database "postgres"
            try
            {
                var (host, port, _, username, password) = ParsePostgres(options.ConnectionString);
                var retryCs = PostgresConnectionString(host, port, "postgres", username, password);
                await using var retryConnection = new NpgsqlConnection(retryCs);
                await retryConnection.OpenAsync(ct);
                return null; // Il database verrà creato automaticamente
            }
            catch (PostgresException retryEx) when (retryEx.SqlState == "28P01")
            {
                return "Nome utente o password non corretti.";
            }
            catch (Exception retryEx) when (retryEx is SocketException or TimeoutException || retryEx is NpgsqlException and not PostgresException)
            {
                return "Non trovo il server del database a questo indirizzo. Controlla l'indirizzo e che il server sia acceso.";
            }
            catch (Exception retryEx)
            {
                return "Non riesco a collegarmi al database: " + retryEx.Message;
            }
        }
        catch (PostgresException pgEx) when (pgEx.SqlState == "28P01")
        {
            return "Nome utente o password non corretti.";
        }
        catch (NpgsqlException ex) when (ex is not PostgresException)
        {
            return "Non trovo il server del database a questo indirizzo. Controlla l'indirizzo e che il server sia acceso.";
        }
        catch (Exception ex)
        {
            return "Non riesco a collegarmi al database: " + ex.Message;
        }
    }
}
