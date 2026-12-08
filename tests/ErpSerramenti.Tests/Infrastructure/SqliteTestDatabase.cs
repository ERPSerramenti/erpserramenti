using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Database SQLite in memoria per i test. Mantiene la connessione aperta
/// per garantire la persistenza dei dati durante la sessione di test.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    /// <summary>
    /// Opzioni del DbContext configurate per il database in memoria.
    /// </summary>
    public DbContextOptions<ErpDbContext> Options { get; }

    /// <summary>
    /// Crea una nuova istanza di <see cref="SqliteTestDatabase"/>,
    /// apre la connessione e crea lo schema del database.
    /// </summary>
    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        Options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    /// <summary>
    /// Crea una nuova istanza di <see cref="ErpDbContext"/> associata al database in memoria.
    /// </summary>
    /// <returns>Un nuovo <see cref="ErpDbContext"/>.</returns>
    public ErpDbContext CreateContext()
    {
        return new ErpDbContext(Options);
    }

    /// <summary>
    /// Chiude la connessione SQLite e rilascia le risorse.
    /// </summary>
    public void Dispose()
    {
        _connection.Dispose();
    }
}
