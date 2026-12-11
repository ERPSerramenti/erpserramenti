using ErpSerramenti.Infrastructure.Persistence;
using Xunit;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Test per la classe <see cref="DatabaseSetup"/>.
/// </summary>
public sealed class DatabaseSetupTests : IDisposable
{
    // Cartella temporanea unica per ogni istanza di test
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Costruttore: crea la cartella temporanea.
    /// </summary>
    public DatabaseSetupTests()
    {
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>
    /// Distruttore: cancella la cartella temporanea e tutto il suo contenuto.
    /// </summary>
    public void Dispose()
    {
        // Su Windows SQLite tiene aperto il file finché il pool non viene svuotato
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    /// <summary>
    /// Se il file non esiste, Load restituisce null.
    /// </summary>
    [Fact]
    public void Load_MissingFile_ReturnsNull()
    {
        // Arrange
        var filePath = Path.Combine(_tempDir, "inesistente.json");

        // Act
        var result = DatabaseSetup.Load(filePath);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    /// Se il file contiene JSON non valido, Load restituisce null.
    /// </summary>
    [Fact]
    public void Load_InvalidJson_ReturnsNull()
    {
        // Arrange
        var filePath = Path.Combine(_tempDir, "brutto.json");
        File.WriteAllText(filePath, "{ non json");

        // Act
        var result = DatabaseSetup.Load(filePath);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    /// Dopo il salvataggio, il caricamento restituisce le stesse impostazioni.
    /// Il file viene creato anche in una sottocartella inesistente.
    /// </summary>
    [Fact]
    public void SaveThenLoad_KeepsProviderAndConnection()
    {
        // Arrange
        var filePath = Path.Combine(_tempDir, "a", "b", "database.json");
        var options = new DatabaseOptions
        {
            Provider = DatabaseProvider.Sqlite,
            ConnectionString = "Data Source=test.db"
        };

        // Act
        DatabaseSetup.Save(options, filePath);
        var loaded = DatabaseSetup.Load(filePath);

        // Assert
        Assert.NotNull(loaded);
        Assert.Equal(DatabaseProvider.Sqlite, loaded.Provider);
        Assert.Equal("Data Source=test.db", loaded.ConnectionString);
    }

    /// <summary>
    /// La connection string Postgres generata viene parsata correttamente.
    /// </summary>
    [Fact]
    public void PostgresConnectionString_ParsesBack()
    {
        // Arrange
        const string host = "srv01";
        const int port = 5433;
        const string database = "erp_db";
        const string username = "mario";
        const string password = "segreta";

        // Act
        var cs = DatabaseSetup.PostgresConnectionString(host, port, database, username, password);
        var parsed = DatabaseSetup.ParsePostgres(cs);

        // Assert
        Assert.Equal(host, parsed.Host);
        Assert.Equal(port, parsed.Port);
        Assert.Equal(database, parsed.Database);
        Assert.Equal(username, parsed.Username);
        Assert.Equal(password, parsed.Password);
    }

    /// <summary>
    /// ParsePostgres con stringa vuota restituisce i valori predefiniti.
    /// </summary>
    [Fact]
    public void ParsePostgres_EmptyString_ReturnsDefaults()
    {
        // Act
        var parsed = DatabaseSetup.ParsePostgres("");

        // Assert
        Assert.Equal("localhost", parsed.Host);
        Assert.Equal(5432, parsed.Port);
        Assert.Equal("erpserramenti", parsed.Database);
        Assert.Equal("erp", parsed.Username);
        Assert.Equal("", parsed.Password);
    }

    /// <summary>
    /// TestConnectionAsync su un nuovo file SQLite restituisce null (connessione riuscita).
    /// </summary>
    [Fact]
    public async Task TestConnectionAsync_Sqlite_NewFile_ReturnsNull()
    {
        // Arrange
        var dbPath = Path.Combine(_tempDir, "x", "dati.db");
        var options = new DatabaseOptions
        {
            Provider = DatabaseProvider.Sqlite,
            ConnectionString = DatabaseSetup.SqliteConnectionString(dbPath)
        };

        // Act
        var result = await DatabaseSetup.TestConnectionAsync(options, CancellationToken.None);

        // Assert
        Assert.Null(result);
    }
}
