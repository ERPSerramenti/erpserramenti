using ErpSerramenti.Infrastructure.Identity;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Test per <see cref="Pbkdf2PasswordHasher"/>.
/// </summary>
public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    /// <summary>
    /// Verifica che l'hash generato sia corretto e verificabile.
    /// </summary>
    [Fact]
    public void Hash_And_Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("MySecurePassword123");

        Assert.False(string.IsNullOrEmpty(hash));
        Assert.True(_hasher.Verify("MySecurePassword123", hash));
    }

    /// <summary>
    /// Verifica che una password errata restituisca false.
    /// </summary>
    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("CorrectPassword");

        Assert.False(_hasher.Verify("WrongPassword", hash));
    }

    /// <summary>
    /// Verifica che due hash della stessa password siano diversi (salt casuale).
    /// </summary>
    [Fact]
    public void Hash_SamePassword_ProducesDifferentHashes()
    {
        var hash1 = _hasher.Hash("SamePassword");
        var hash2 = _hasher.Hash("SamePassword");

        Assert.NotEqual(hash1, hash2);
        Assert.True(_hasher.Verify("SamePassword", hash1));
        Assert.True(_hasher.Verify("SamePassword", hash2));
    }

    /// <summary>
    /// Verifica che un hash malformato non generi eccezioni e restituisca false.
    /// </summary>
    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("pbkdf2-sha512$x$y$z")]
    public void Verify_MalformedHash_ReturnsFalseWithoutException(string malformedHash)
    {
        Assert.False(_hasher.Verify("any-password", malformedHash));
    }
}
