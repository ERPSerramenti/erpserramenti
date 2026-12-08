using System.Security.Cryptography;
using ErpSerramenti.Application.Identity;

namespace ErpSerramenti.Infrastructure.Identity;

/// <summary>
/// Hasher di password basato su PBKDF2 con SHA-512.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 210_000;
    private const string Prefix = "pbkdf2-sha512";

    /// <summary>
    /// Calcola l'hash della password specificata.
    /// </summary>
    /// <param name="password">La password in chiaro da hashare.</param>
    /// <returns>L'hash della password nel formato "pbkdf2-sha512$iterazioni$salt_base64$hash_base64".</returns>
    /// <exception cref="ArgumentNullException">Se <paramref name="password"/> è null.</exception>
    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA512,
            HashSize);

        return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    /// <summary>
    /// Verifica che la password corrisponda all'hash specificato.
    /// </summary>
    /// <param name="password">La password in chiaro da verificare.</param>
    /// <param name="hash">L'hash con cui confrontare.</param>
    /// <returns>true se la password corrisponde, false altrimenti.</returns>
    /// <exception cref="ArgumentNullException">Se <paramref name="password"/> è null.</exception>
    public bool Verify(string password, string hash)
    {
        ArgumentNullException.ThrowIfNull(password);

        try
        {
            string[] parts = hash.Split('$');
            if (parts.Length != 4 || parts[0] != Prefix)
            {
                return false;
            }

            if (!int.TryParse(parts[1], out int iterations) || iterations <= 0)
            {
                return false;
            }

            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expectedHash = Convert.FromBase64String(parts[3]);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA512,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch
        {
            return false;
        }
    }
}
