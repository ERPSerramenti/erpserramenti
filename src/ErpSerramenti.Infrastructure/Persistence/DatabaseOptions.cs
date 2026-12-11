namespace ErpSerramenti.Infrastructure.Persistence;

/// <summary>
/// Opzioni di configurazione del database.
/// </summary>
public sealed class DatabaseOptions
{
    /// <summary>
    /// Nome della sezione di configurazione nel file di appsettings.
    /// </summary>
    public const string SectionName = "Database";

    /// <summary>
    /// Assembly che contiene le migrazioni per SQLite (quelle per PostgreSQL sono in Infrastructure).
    /// </summary>
    public const string SqliteMigrationsAssembly = "ErpSerramenti.Infrastructure.SqliteMigrations";

    /// <summary>
    /// Il provider di database da utilizzare.
    /// </summary>
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSql;

    /// <summary>
    /// La stringa di connessione al database.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
}
