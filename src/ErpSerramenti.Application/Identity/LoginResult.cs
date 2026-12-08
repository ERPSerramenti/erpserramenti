using ErpSerramenti.Domain.Identity;

namespace ErpSerramenti.Application.Identity;

/// <summary>
/// Risultato di un tentativo di autenticazione.
/// </summary>
/// <param name="Succeeded">Indica se l'autenticazione è riuscita.</param>
/// <param name="User">L'utente autenticato, oppure null se fallita.</param>
/// <param name="Error">Il messaggio di errore, oppure null se riuscita.</param>
public sealed record LoginResult(bool Succeeded, User? User, string? Error)
{
    /// <summary>
    /// Crea un risultato di autenticazione riuscita.
    /// </summary>
    /// <param name="user">L'utente autenticato.</param>
    /// <returns>Un <see cref="LoginResult"/> riuscito.</returns>
    public static LoginResult Success(User user) => new(true, user, null);

    /// <summary>
    /// Crea un risultato di autenticazione fallita.
    /// </summary>
    /// <param name="error">Il messaggio di errore.</param>
    /// <returns>Un <see cref="LoginResult"/> fallito.</returns>
    public static LoginResult Failure(string error) => new(false, null, error);
}
