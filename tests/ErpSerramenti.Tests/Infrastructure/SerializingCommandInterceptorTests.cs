using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Verifica che <see cref="SerializingCommandInterceptor"/> impedisca
/// l'esecuzione concorrente di comandi sulla stessa connessione.
/// </summary>
public sealed class SerializingCommandInterceptorTests
{
    /// <summary>
    /// Crea tre entità Party nel database di test.
    /// </summary>
    private static async Task SeedAsync(ErpDbContext ctx)
    {
        ctx.Set<Party>().Add(new Party("C1", "Uno", true, false, false));
        ctx.Set<Party>().Add(new Party("C2", "Due", true, false, false));
        ctx.Set<Party>().Add(new Party("C3", "Tre", true, false, false));
        await ctx.SaveChangesAsync();
    }

    /// <summary>
    /// Verifica che un secondo comando asincrono non completi finché
    /// il primo reader non viene eliminato, dimostrando la serializzazione.
    /// </summary>
    [Fact]
    public async Task ReaderExecuting_SerializesCommands()
    {
        using var db = new SqliteTestDatabase();

        // Fase di seed: usa un contesto dedicato
        await using (var seedCtx = db.CreateContext())
        {
            await SeedAsync(seedCtx);
        }

        // Usa lo stesso contesto di test (l'interceptor è registrato in OnConfiguring)
        await using var ctx = db.CreateContext();

        // Avvia il primo reader (es. AsNoTracking + AsAsyncEnumerable)
        await using var enumerator = ctx.Set<Party>()
            .AsNoTracking()
            .AsAsyncEnumerable()
            .GetAsyncEnumerator();

        Assert.True(await enumerator.MoveNextAsync());

        // Avvia un secondo comando asincrono: non dovrebbe completarsi
        // finché il reader non viene eliminato
        var second = ctx.Set<Party>().AsNoTracking().CountAsync();

        await Task.Delay(200);
        Assert.False(second.IsCompleted);

        // Elimina il reader per rilasciare il semaforo
        await enumerator.DisposeAsync();

        // Ora il secondo comando dovrebbe completarsi
        Assert.Equal(3, await second.WaitAsync(TimeSpan.FromSeconds(5)));
    }
}
