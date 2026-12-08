using ErpSerramenti.Domain.Identity;

namespace ErpSerramenti.Application.Identity;

/// <summary>
/// Rappresenta la sessione corrente dell'utente autenticato.
/// </summary>
public interface ICurrentUser
{
    /// <summary>
    /// L'utente autenticato nella sessione corrente, oppure null se non autenticato.
    /// </summary>
    User? User { get; }

    /// <summary>
    /// Indica se è presente un utente autenticato.
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Avvia la sessione per l'utente specificato.
    /// </summary>
    /// <param name="user">L'utente da autenticare.</param>
    void SignIn(User user);

    /// <summary>
    /// Termina la sessione corrente.
    /// </summary>
    void SignOut();

    /// <summary>
    /// Verifica se l'utente autenticato ha uno dei ruoli specificati.
    /// Restituisce true se l'utente è Administrator indipendentemente dai ruoli richiesti.
    /// </summary>
    /// <param name="roles">I ruoli da verificare.</param>
    /// <returns>true se autenticato e il ruolo corrisponde, false altrimenti.</returns>
    bool IsInRole(params UserRole[] roles);
}
