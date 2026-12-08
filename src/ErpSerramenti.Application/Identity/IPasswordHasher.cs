namespace ErpSerramenti.Application.Identity;

/// <summary>
/// Fornisce servizi di hash e verifica delle password.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Calcola l'hash della password specificata.
    /// </summary>
    /// <param name="password">La password in chiaro da hashare.</param>
    /// <returns>L'hash della password.</returns>
    string Hash(string password);

    /// <summary>
    /// Verifica che la password corrisponda all'hash specificato.
    /// </summary>
    /// <param name="password">La password in chiaro da verificare.</param>
    /// <param name="hash">L'hash con cui confrontare.</param>
    /// <returns>true se la password corrisponde, false altrimenti.</returns>
    bool Verify(string password, string hash);
}
