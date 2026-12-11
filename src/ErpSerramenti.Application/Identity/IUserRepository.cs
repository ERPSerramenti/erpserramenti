using ErpSerramenti.Domain.Identity;

namespace ErpSerramenti.Application.Identity;

/// <summary>
/// Repository per l'accesso ai dati degli utenti.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Cerca un utente per nome utente.
    /// </summary>
    /// <param name="username">Il nome utente da cercare.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'utente trovato oppure null.</returns>
    Task<User?> FindByUsernameAsync(string username, CancellationToken ct);

    /// <summary>
    /// Cerca un utente per identificativo.
    /// </summary>
    /// <param name="id">L'identificativo dell'utente.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'utente trovato oppure null.</returns>
    Task<User?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Verifica se esiste almeno un utente nel sistema.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>true se esiste almeno un utente.</returns>
    Task<bool> AnyAsync(CancellationToken ct);

    /// <summary>
    /// Elenca tutti gli utenti ordinati per nome utente.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La lista degli utenti.</returns>
    Task<IReadOnlyList<User>> ListAsync(CancellationToken ct);

    /// <summary>
    /// Aggiunge un nuovo utente al repository.
    /// </summary>
    /// <param name="user">L'utente da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(User user, CancellationToken ct);

    /// <summary>
    /// Salva le modifiche pendenti.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
