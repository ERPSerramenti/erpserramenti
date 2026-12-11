using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ErpSerramenti.Infrastructure.SqliteMigrations;

/// <summary>
/// Factory usata solo da <c>dotnet ef</c> per generare le migrazioni SQLite in questo progetto.
/// </summary>
public sealed class SqliteDesignTimeFactory : IDesignTimeDbContextFactory<ErpDbContext>
{
    /// <inheritdoc />
    public ErpDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlite("Data Source=design.db", x => x.MigrationsAssembly(DatabaseOptions.SqliteMigrationsAssembly))
            .Options);
}
