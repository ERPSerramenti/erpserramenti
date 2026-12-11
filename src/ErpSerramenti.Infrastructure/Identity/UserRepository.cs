using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Infrastructure.Identity;

/// <summary>
/// Repository per l'accesso ai dati degli utenti tramite EF Core.
/// </summary>
public sealed class UserRepository : IUserRepository
{
    private readonly ErpDbContext _db;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="UserRepository"/>.
    /// </summary>
    /// <param name="db">Il contesto database.</param>
    public UserRepository(ErpDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Cerca un utente per nome utente.
    /// </summary>
    /// <param name="username">Il nome utente da cercare.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'utente trovato oppure null.</returns>
    public async Task<User?> FindByUsernameAsync(string username, CancellationToken ct)
    {
        return await _db.Users
            .FirstOrDefaultAsync(u => u.Username == username, ct);
    }

    /// <summary>
    /// Cerca un utente per identificativo.
    /// </summary>
    /// <param name="id">L'identificativo dell'utente.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'utente trovato oppure null.</returns>
    public async Task<User?> GetAsync(int id, CancellationToken ct)
    {
        return await _db.Users
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    /// <summary>
    /// Verifica se esiste almeno un utente nel sistema.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>true se esiste almeno un utente.</returns>
    public async Task<bool> AnyAsync(CancellationToken ct)
    {
        return await _db.Users.AnyAsync(ct);
    }

    /// <summary>
    /// Elenca tutti gli utenti ordinati per nome utente.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La lista degli utenti.</returns>
    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken ct)
    {
        return await _db.Users
            .OrderBy(u => u.Username)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Aggiunge un nuovo utente al repository.
    /// </summary>
    /// <param name="user">L'utente da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task AddAsync(User user, CancellationToken ct)
    {
        await _db.Users.AddAsync(user, ct);
    }

    /// <summary>
    /// Salva le modifiche pendenti.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
