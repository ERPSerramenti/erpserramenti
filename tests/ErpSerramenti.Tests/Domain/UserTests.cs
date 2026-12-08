using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Identity;

namespace ErpSerramenti.Tests.Domain;

/// <summary>
/// Test per l'entità <see cref="User"/>.
/// </summary>
public class UserTests
{
    /// <summary>
    /// Verifica che lo username venga normalizzato in minuscolo e senza spazi.
    /// </summary>
    [Fact]
    public void Constructor_ValidUsername_NormalizesToLowercaseAndTrim()
    {
        var user = new User("  Mario.Rossi ", "Mario Rossi", "hash", UserRole.Office);

        Assert.Equal("mario.rossi", user.Username);
    }

    /// <summary>
    /// Verifica che uno username troppo corto generi una DomainException.
    /// </summary>
    [Fact]
    public void Constructor_TooShortUsername_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new User("ab", "Nome", "hash", UserRole.Office));
    }

    /// <summary>
    /// Verifica che uno username con spazi generi una DomainException.
    /// </summary>
    [Fact]
    public void Constructor_UsernameWithSpaces_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new User("con spazio", "Nome", "hash", UserRole.Office));
    }

    /// <summary>
    /// Verifica che uno username di 51 caratteri generi una DomainException.
    /// </summary>
    [Fact]
    public void Constructor_UsernameTooLong_ThrowsDomainException()
    {
        var longUsername = new string('a', 51);

        Assert.Throws<DomainException>(() =>
            new User(longUsername, "Nome", "hash", UserRole.Office));
    }

    /// <summary>
    /// Verifica che un displayName vuoto generi una DomainException.
    /// </summary>
    [Fact]
    public void Constructor_EmptyDisplayName_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new User("validuser", "", "hash", UserRole.Office));
    }
}
