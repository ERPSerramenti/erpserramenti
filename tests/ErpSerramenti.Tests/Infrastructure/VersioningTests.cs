using ErpSerramenti.Domain.Identity;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Test per il versioning concorrente (optimistic concurrency) su <see cref="User"/>.
/// </summary>
public class VersioningTests : IDisposable
{
    private readonly SqliteTestDatabase _database;

    /// <summary>
    /// Inizializza il database di test.
    /// </summary>
    public VersioningTests()
    {
        _database = new SqliteTestDatabase();
    }

    /// <summary>
    /// Rilascia le risorse del database.
    /// </summary>
    public void Dispose()
    {
        _database.Dispose();
    }

    /// <summary>
    /// Verifica che un nuovo utente abbia Version == 1 dopo il salvataggio.
    /// </summary>
    [Fact]
    public async Task NewUser_AfterSave_VersionIsOne()
    {
        using var context = _database.CreateContext();

        var user = new User("testuser", "Test User", "hash", UserRole.Office);
        context.Users.Add(user);
        await context.SaveChangesAsync(CancellationToken.None);

        Assert.Equal(1u, user.Version);
    }

    /// <summary>
    /// Verifica che dopo una modifica e un salvataggio la Version diventi 2.
    /// </summary>
    [Fact]
    public async Task ModifiedUser_AfterSave_VersionIsTwo()
    {
        using var context = _database.CreateContext();

        var user = new User("testuser", "Test User", "hash", UserRole.Office);
        context.Users.Add(user);
        await context.SaveChangesAsync(CancellationToken.None);

        user.Rename("Nuovo Nome");
        await context.SaveChangesAsync(CancellationToken.None);

        Assert.Equal(2u, user.Version);
    }

    /// <summary>
    /// Verifica che due contesti concorrenti sullo stesso utente generino
    /// DbUpdateConcurrencyException al secondo salvataggio.
    /// </summary>
    [Fact]
    public async Task ConcurrentUpdate_SecondSave_ThrowsDbUpdateConcurrencyException()
    {
        using var context1 = _database.CreateContext();
        using var context2 = _database.CreateContext();

        var user = new User("testuser", "Test User", "hash", UserRole.Office);
        context1.Users.Add(user);
        await context1.SaveChangesAsync(CancellationToken.None);

        // Carica lo stesso utente in entrambi i contesti
        var user1 = await context1.Users.FirstAsync(u => u.Id == user.Id, CancellationToken.None);
        var user2 = await context2.Users.FirstAsync(u => u.Id == user.Id, CancellationToken.None);

        // Prima modifica
        user1.Rename("Prima modifica");
        await context1.SaveChangesAsync(CancellationToken.None);

        // Seconda modifica sullo stesso utente (versione obsoleta nel context2)
        user2.Rename("Seconda modifica");

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => context2.SaveChangesAsync(CancellationToken.None));
    }
}
