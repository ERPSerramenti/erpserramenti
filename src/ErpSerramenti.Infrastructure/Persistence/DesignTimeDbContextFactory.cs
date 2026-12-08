using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ErpSerramenti.Infrastructure.Persistence;

/// <summary>
/// Factory di design-time per la generazione delle migrazioni EF Core.
/// Utilizzata esclusivamente dal tool <c>dotnet ef</c>; non deve essere usata a runtime.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ErpDbContext>
{
    private const string FallbackConnection =
        "Host=localhost;Port=5432;Database=erpserramenti;Username=erp;Password=erp";

    /// <summary>
    /// Crea le opzioni del contesto leggendo la stringa di connessione
    /// dalla variabile d'ambiente <c>ERP_DB_CONNECTION</c>; se assente
    /// utilizza una connessione di fallback locale a PostgreSQL.
    /// </summary>
    public ErpDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ERP_DB_CONNECTION") ?? FallbackConnection;

        var options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ErpDbContext(options);
    }
}
