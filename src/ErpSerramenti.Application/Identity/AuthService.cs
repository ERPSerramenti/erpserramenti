using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Identity;

namespace ErpSerramenti.Application.Identity;

/// <summary>
/// Servizio di autenticazione per login, logout e setup iniziale.
/// </summary>
public sealed class AuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    private string? _dummyHash;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="AuthService"/>.
    /// </summary>
    /// <param name="users">Repository degli utenti.</param>
    /// <param name="hasher">Servizio di hash password.</param>
    /// <param name="currentUser">Sessione corrente.</param>
    /// <param name="clock">Orologio di sistema.</param>
    public AuthService(
        IUserRepository users,
        IPasswordHasher hasher,
        ICurrentUser currentUser,
        IClock clock)
    {
        _users = users ?? throw new ArgumentNullException(nameof(users));
        _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Esegue il login con le credenziali specificate.
    /// </summary>
    /// <param name="username">Il nome utente.</param>
    /// <param name="password">La password in chiaro.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il risultato del login.</returns>
    public async Task<LoginResult> LoginAsync(string username, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return LoginResult.Failure("Inserire nome utente e password.");
        }

        var normalized = username.Trim().ToLowerInvariant();
        var user = await _users.FindByUsernameAsync(normalized, ct).ConfigureAwait(false);

        if (user is null)
        {
            // Dummy hash per tempi di risposta uniformi
            _ = _hasher.Verify(password, GetDummyHash());
            return LoginResult.Failure("Nome utente o password non validi.");
        }

        if (!user.IsActive)
        {
            _ = _hasher.Verify(password, GetDummyHash());
            return LoginResult.Failure("Nome utente o password non validi.");
        }

        if (!_hasher.Verify(password, user.PasswordHash))
        {
            return LoginResult.Failure("Nome utente o password non validi.");
        }

        user.RegisterLogin(_clock.Now);
        await _users.SaveChangesAsync(ct).ConfigureAwait(false);
        _currentUser.SignIn(user);

        return LoginResult.Success(user);
    }

    /// <summary>
    /// Verifica se è necessario il setup iniziale (nessun utente presente).
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>true se non esistono utenti nel sistema.</returns>
    public async Task<bool> NeedsInitialSetupAsync(CancellationToken ct)
    {
        return !await _users.AnyAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Crea il primo utente amministratore del sistema.
    /// </summary>
    /// <param name="username">Il nome utente.</param>
    /// <param name="displayName">Il nome visualizzato.</param>
    /// <param name="password">La password in chiaro (almeno 8 caratteri).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'utente amministratore creato.</returns>
    /// <exception cref="InvalidOperationException">Se esistono già utenti nel sistema.</exception>
    /// <exception cref="DomainException">Se la password non satisfy i requisiti minimi.</exception>
    public async Task<User> CreateInitialAdministratorAsync(
        string username,
        string displayName,
        string password,
        CancellationToken ct)
    {
        if (await _users.AnyAsync(ct).ConfigureAwait(false))
        {
            throw new InvalidOperationException("Il sistema è già stato configurato.");
        }

        if (password.Length < 8)
        {
            throw new DomainException("La password deve avere almeno 8 caratteri.");
        }

        var hash = _hasher.Hash(password);
        var user = new User(username, displayName, hash, UserRole.Administrator);

        await _users.AddAsync(user, ct).ConfigureAwait(false);
        await _users.SaveChangesAsync(ct).ConfigureAwait(false);

        return user;
    }

    /// <summary>
    /// Effettua il logout dell'utente corrente.
    /// </summary>
    public void Logout()
    {
        _currentUser.SignOut();
    }

    private string GetDummyHash()
    {
        return _dummyHash ??= _hasher.Hash("dummy-password");
    }
}
