using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Identity;

namespace ErpSerramenti.Application.Identity;

/// <summary>
/// Servizio di amministrazione utenti per creazione, modifica, reset password e attivazione/disattivazione.
/// </summary>
public sealed class UserAdminService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Inizializza una nuova istanza di <see cref="UserAdminService"/>.
    /// </summary>
    /// <param name="users">Repository degli utenti.</param>
    /// <param name="hasher">Servizio di hash password.</param>
    /// <param name="currentUser">Sessione corrente.</param>
    public UserAdminService(
        IUserRepository users,
        IPasswordHasher hasher,
        ICurrentUser currentUser)
    {
        _users = users ?? throw new ArgumentNullException(nameof(users));
        _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    /// <summary>
    /// Elenca tutti gli utenti ordinati per nome utente.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La lista degli utenti.</returns>
    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken ct)
    {
        EnsureAdministrator();
        return await _users.ListAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Crea un nuovo utente nel sistema.
    /// </summary>
    /// <param name="username">Il nome utente.</param>
    /// <param name="displayName">Il nome visualizzato.</param>
    /// <param name="email">L'indirizzo email (opzionale).</param>
    /// <param name="role">Il ruolo da assegnare.</param>
    /// <param name="password">La password in chiaro (almeno 8 caratteri).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'utente creato.</returns>
    /// <exception cref="DomainException">Se la password non satisfy i requisiti minimi o il nome utente è già usato.</exception>
    public async Task<User> CreateAsync(
        string username,
        string displayName,
        string? email,
        UserRole role,
        string password,
        CancellationToken ct)
    {
        EnsureAdministrator();
        ValidatePassword(password);

        var normalized = username.Trim().ToLowerInvariant();

        var existing = await _users.FindByUsernameAsync(normalized, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            throw new DomainException("Il nome utente è già usato.");
        }

        var hash = _hasher.Hash(password);
        var user = new User(username, displayName, hash, role);

        if (!string.IsNullOrWhiteSpace(email))
        {
            user.Email = email.Trim();
        }

        await _users.AddAsync(user, ct).ConfigureAwait(false);
        await _users.SaveChangesAsync(ct).ConfigureAwait(false);

        return user;
    }

    /// <summary>
    /// Aggiorna i dati di un utente esistente.
    /// </summary>
    /// <param name="id">L'identificativo dell'utente.</param>
    /// <param name="displayName">Il nuovo nome visualizzato.</param>
    /// <param name="email">Il nuovo indirizzo email (opzionale).</param>
    /// <param name="role">Il nuovo ruolo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'utente aggiornato.</returns>
    /// <exception cref="DomainException">Se l'utente non viene trovato o la modifica violerebbe vincoli di sistema.</exception>
    public async Task<User> UpdateAsync(
        int id,
        string displayName,
        string? email,
        UserRole role,
        CancellationToken ct)
    {
        EnsureAdministrator();

        var user = await _users.GetAsync(id, ct).ConfigureAwait(false);
        if (user is null)
        {
            throw new DomainException("Utente non trovato.");
        }

        if (user.Role == UserRole.Administrator
            && role != UserRole.Administrator
            && user.IsActive)
        {
            await EnsureAnotherActiveAdministratorAsync(user, ct).ConfigureAwait(false);
        }

        user.Rename(displayName);
        user.Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        user.ChangeRole(role);

        await _users.SaveChangesAsync(ct).ConfigureAwait(false);

        return user;
    }

    /// <summary>
    /// Reimposta la password di un utente.
    /// </summary>
    /// <param name="id">L'identificativo dell'utente.</param>
    /// <param name="newPassword">La nuova password in chiaro (almeno 8 caratteri).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se la password non satisfy i requisiti minimi o l'utente non viene trovato.</exception>
    public async Task ResetPasswordAsync(int id, string newPassword, CancellationToken ct)
    {
        EnsureAdministrator();
        ValidatePassword(newPassword);

        var user = await _users.GetAsync(id, ct).ConfigureAwait(false);
        if (user is null)
        {
            throw new DomainException("Utente non trovato.");
        }

        user.SetPasswordHash(_hasher.Hash(newPassword));
        await _users.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Attiva o disattiva un utente.
    /// </summary>
    /// <param name="id">L'identificativo dell'utente.</param>
    /// <param name="active">true per attivare, false per disattivare.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se l'utente non viene trovato o l'operazione violerebbe vincoli di sistema.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        EnsureAdministrator();

        var user = await _users.GetAsync(id, ct).ConfigureAwait(false);
        if (user is null)
        {
            throw new DomainException("Utente non trovato.");
        }

        if (!active)
        {
            if (user.Id == _currentUser.User?.Id)
            {
                throw new DomainException("Non puoi disattivare il tuo utente.");
            }

            if (user.Role == UserRole.Administrator)
            {
                await EnsureAnotherActiveAdministratorAsync(user, ct).ConfigureAwait(false);
            }

            user.Deactivate();
        }
        else
        {
            user.Activate();
        }

        await _users.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private void EnsureAdministrator()
    {
        if (!_currentUser.IsInRole(UserRole.Administrator))
        {
            throw new DomainException("Solo l'amministratore può gestire gli utenti.");
        }
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            throw new DomainException("La password deve avere almeno 8 caratteri.");
        }
    }

    private async Task EnsureAnotherActiveAdministratorAsync(User user, CancellationToken ct)
    {
        var all = await _users.ListAsync(ct).ConfigureAwait(false);

        var hasOther = all.Any(u =>
            u.Id != user.Id
            && u.Role == UserRole.Administrator
            && u.IsActive);

        if (!hasOther)
        {
            throw new DomainException("Deve restare almeno un amministratore attivo.");
        }
    }
}
