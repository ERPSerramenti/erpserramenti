using ErpSerramenti.Domain.Identity;

namespace ErpSerramenti.Application.Identity;

/// <summary>
/// Implementazione in memoria della sessione corrente dell'utente.
/// </summary>
public sealed class CurrentUser : ICurrentUser
{
    /// <inheritdoc />
    public User? User { get; private set; }

    /// <inheritdoc />
    public bool IsAuthenticated => User is not null;

    /// <inheritdoc />
    public void SignIn(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        User = user;
    }

    /// <inheritdoc />
    public void SignOut()
    {
        User = null;
    }

    /// <inheritdoc />
    public bool IsInRole(params UserRole[] roles)
    {
        if (User is null)
        {
            return false;
        }

        if (User.Role == UserRole.Administrator)
        {
            return true;
        }

        return roles.Contains(User.Role);
    }
}
