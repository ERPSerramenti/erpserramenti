using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Identity;
using ErpSerramenti.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Persistence;

/// <summary>
/// DbContext principale dell'applicazione ErpSerramenti.
/// Espone i DbSet per le entità del dominio e applica automaticamente
/// la concorrenza ottimistica tramite la proprietà Version.
/// </summary>
public sealed class ErpDbContext : DbContext
{
    /// <summary>
    /// Inizializza una nuova istanza del DbContext con le opzioni specificate.
    /// </summary>
    /// <param name="options">Le opzioni di configurazione del DbContext.</param>
    public ErpDbContext(DbContextOptions<ErpDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Insieme di entità per gli utenti del sistema.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Insieme di entità per i profili aziendali.
    /// </summary>
    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();

    /// <summary>
    /// Configura il modello applicando tutte le configurazioni di entità
    /// presenti nell'assembly corrente.
    /// </summary>
    /// <param name="modelBuilder">Il builder del modello da configurare.</param>
    /// <summary>
    /// Registra l'intercettore che esegue un comando alla volta sulla connessione:
    /// l'app desktop usa un solo contesto e i caricamenti asincroni possono sovrapporsi.
    /// </summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new SerializingCommandInterceptor());
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpDbContext).Assembly);
    }

    /// <summary>
    /// Salva le modifiche al database, incrementando la Versione
    /// delle entità modificate e impostandola a 1 per quelle nuove.
    /// </summary>
    /// <param name="acceptAllChangesOnSuccess">Se accettare automaticamente le modifiche al successo.</param>
    /// <returns>Il numero di righe interessate dal salvataggio.</returns>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyVersioning();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>
    /// Salva asincronamente le modifiche al database, incrementando la Versione
    /// delle entità modificate e impostandola a 1 per quelle nuove.
    /// </summary>
    /// <param name="acceptAllChangesOnSuccess">Se accettare automaticamente le modifiche al successo.</param>
    /// <param name="cancellationToken">Token di annullamento dell'operazione.</param>
    /// <returns>Il numero di righe interessate dal salvataggio.</returns>
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyVersioning();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyVersioning()
    {
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.Version = 1;
                    break;
                case EntityState.Modified:
                    entry.Entity.Version = unchecked(entry.Entity.Version + 1);
                    break;
            }
        }
    }
}
