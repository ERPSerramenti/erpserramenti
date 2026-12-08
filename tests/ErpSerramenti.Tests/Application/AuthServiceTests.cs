using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Identity;
using ErpSerramenti.Infrastructure.Identity;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Tests.Infrastructure;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test per <see cref="AuthService"/>.
/// </summary>
public class AuthServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _database;
    private readonly UserRepository _userRepository;
    private readonly Pbkdf2PasswordHasher _hasher;
    private readonly CurrentUser _currentUser;
    private readonly FakeClock _clock;
    private readonly AuthService _authService;

    /// <summary>
    /// Inizializza il database e i servizi necessari ai test.
    /// </summary>
    public AuthServiceTests()
    {
        _database = new SqliteTestDatabase();
        var context = _database.CreateContext();
        _userRepository = new UserRepository(context);
        _hasher = new Pbkdf2PasswordHasher();
        _currentUser = new CurrentUser();
        _clock = new FakeClock();
        _authService = new AuthService(_userRepository, _hasher, _currentUser, _clock);
    }

    /// <summary>
    /// Rilascia le risorse del database.
    /// </summary>
    public void Dispose()
    {
        _database.Dispose();
    }

    /// <summary>
    /// Verifica che NeedsInitialSetupAsync restituisca true con database vuoto.
    /// </summary>
    [Fact]
    public async Task NeedsInitialSetupAsync_EmptyDb_ReturnsTrue()
    {
        var result = await _authService.NeedsInitialSetupAsync(CancellationToken.None);

        Assert.True(result);
    }

    /// <summary>
    /// Verifica che NeedsInitialSetupAsync restituisca false dopo la creazione del primo utente.
    /// </summary>
    [Fact]
    public async Task NeedsInitialSetupAsync_AfterCreateAdmin_ReturnsFalse()
    {
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);

        var result = await _authService.NeedsInitialSetupAsync(CancellationToken.None);

        Assert.False(result);
    }

    /// <summary>
    /// Verifica che la creazione di un secondo amministratore lanci InvalidOperationException.
    /// </summary>
    [Fact]
    public async Task CreateInitialAdministratorAsync_SecondCall_ThrowsInvalidOperationException()
    {
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.CreateInitialAdministratorAsync("admin2", "Admin2", "Password2", CancellationToken.None));
    }

    /// <summary>
    /// Verifica che una password troppo corta lanci DomainException.
    /// </summary>
    [Fact]
    public async Task CreateInitialAdministratorAsync_ShortPassword_ThrowsDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(
            () => _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "short", CancellationToken.None));
    }

    /// <summary>
    /// Verifica che il login con credenziali corrette (username maiuscolo) abbia successo.
    /// </summary>
    [Fact]
    public async Task LoginAsync_CorrectCredentials_ReturnsSuccess()
    {
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);

        var result = await _authService.LoginAsync("ADMIN", "Password1", CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.True(_currentUser.IsAuthenticated);
        Assert.NotNull(_currentUser.User);
        Assert.Equal(_clock.Now, _currentUser.User!.LastLoginAt);
    }

    /// <summary>
    /// Verifica che il login con password errata fallisca con il messaggio corretto.
    /// </summary>
    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsFailure()
    {
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);

        var result = await _authService.LoginAsync("admin", "WrongPassword", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("Nome utente o password non validi.", result.Error);
    }

    /// <summary>
    /// Verifica che il login con utente inesistente fallisca con il messaggio corretto.
    /// </summary>
    [Fact]
    public async Task LoginAsync_NonExistentUser_ReturnsFailure()
    {
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);

        var result = await _authService.LoginAsync("nonexistent", "Password1", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("Nome utente o password non validi.", result.Error);
    }

    /// <summary>
    /// Verifica che il login di un utente disattivato fallisca con il messaggio corretto.
    /// </summary>
    [Fact]
    public async Task LoginAsync_DeactivatedUser_ReturnsFailure()
    {
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);

        // Disattiva l'utente direttamente dal repository
        var context = _database.CreateContext();
        var user = await _userRepository.FindByUsernameAsync("admin", CancellationToken.None);
        Assert.NotNull(user);
        user!.Deactivate();
        await _userRepository.SaveChangesAsync(CancellationToken.None);

        var result = await _authService.LoginAsync("admin", "Password1", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("Nome utente o password non validi.", result.Error);
    }

    /// <summary>
    /// Verifica che il login con campi vuoti restituisca il messaggio di errore corretto.
    /// </summary>
    [Fact]
    public async Task LoginAsync_EmptyFields_ReturnsValidationError()
    {
        var result = await _authService.LoginAsync("", "", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("Inserire nome utente e password.", result.Error);
    }

    /// <summary>
    /// Orologio finto con data fissa per test deterministici.
    /// </summary>
    private sealed class FakeClock : IClock
    {
        /// <inheritdoc />
        public DateTimeOffset Now => new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
    }
}
