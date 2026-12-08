using System.Text.RegularExpressions;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Identity;

/// <summary>
/// Rappresenta un utente del sistema con credenziali e ruolo.
/// </summary>
public class User : Entity
{
    private static readonly Regex UsernameRegex = new(
        @"^[a-z0-9._-]{3,50}$",
        RegexOptions.Compiled | RegexOptions.ExplicitCapture);

    /// <summary>
    /// Nome utente univoco, salvato in minuscolo.
    /// </summary>
    public string Username { get; private set; } = string.Empty;

    /// <summary>
    /// Nome visualizzato dell'utente.
    /// </summary>
    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>
    /// Indirizzo email dell'utente (opzionale).
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Hash della password di autenticazione.
    /// </summary>
    public string PasswordHash { get; private set; } = string.Empty;

    /// <summary>
    /// Ruolo assegnato all'utente.
    /// </summary>
    public UserRole Role { get; private set; }

    /// <summary>
    /// Indica se l'utente è attivo nel sistema.
    /// </summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>
    /// Data e ora dell'ultimo accesso (opzionale).
    /// </summary>
    public DateTimeOffset? LastLoginAt { get; private set; }

    /// <summary>
    /// Costruttore privato senza parametri richiesto da EF Core.
    /// </summary>
    private User()
    {
    }

    /// <summary>
    /// Crea un nuovo utente con le credenziali e il ruolo specificati.
    /// </summary>
    /// <param name="username">Nome utente (3-50 caratteri, solo lettere minuscole, cifre, punto, trattino, underscore).</param>
    /// <param name="displayName">Nome visualizzato dell'utente.</param>
    /// <param name="passwordHash">Hash della password.</param>
    /// <param name="role">Ruolo da assegnare.</param>
    /// <exception cref="DomainException">Se username o displayName non sono validi.</exception>
    /// <exception cref="ArgumentException">Se passwordHash è vuoto.</exception>
    public User(string username, string displayName, string passwordHash, UserRole role)
    {
        var normalized = username.Trim().ToLowerInvariant();

        if (!UsernameRegex.IsMatch(normalized))
        {
            throw new DomainException(
                "Il nome utente deve contenere da 3 a 50 caratteri e può contenere solo lettere minuscole, cifre, punto, trattino e underscore.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("Il nome visualizzato è obbligatorio.");
        }

        if (string.IsNullOrEmpty(passwordHash))
        {
            throw new ArgumentException("L'hash della password è obbligatorio.", nameof(passwordHash));
        }

        Username = normalized;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        Role = role;
    }

    /// <summary>
    /// Imposta un nuovo hash della password.
    /// </summary>
    /// <param name="hash">Il nuovo hash della password.</param>
    /// <exception cref="ArgumentException">Se hash è vuoto o nullo.</exception>
    public void SetPasswordHash(string hash)
    {
        if (string.IsNullOrEmpty(hash))
        {
            throw new ArgumentException("L'hash della password è obbligatorio.", nameof(hash));
        }

        PasswordHash = hash;
    }

    /// <summary>
    /// Rinomina l'utente aggiornando il nome visualizzato.
    /// </summary>
    /// <param name="displayName">Il nuovo nome visualizzato.</param>
    /// <exception cref="DomainException">Se il nome visualizzato è vuoto.</exception>
    public void Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("Il nome visualizzato è obbligatorio.");
        }

        DisplayName = displayName;
    }

    /// <summary>
    /// Cambia il ruolo dell'utente.
    /// </summary>
    /// <param name="role">Il nuovo ruolo.</param>
    public void ChangeRole(UserRole role)
    {
        Role = role;
    }

    /// <summary>
    /// Disattiva l'utente impedendo l'accesso al sistema.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Riattiva l'utente consentendo l'accesso al sistema.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Registra la data e ora dell'ultimo accesso.
    /// </summary>
    /// <param name="at">Il momento dell'accesso.</param>
    public void RegisterLogin(DateTimeOffset at)
    {
        LastLoginAt = at;
    }
}
