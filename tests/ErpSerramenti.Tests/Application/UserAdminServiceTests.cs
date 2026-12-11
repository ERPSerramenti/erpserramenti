using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Identity;
using ErpSerramenti.Infrastructure.Identity;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Tests.Infrastructure;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test per <see cref="UserAdminService"/>.
/// </summary>
public class UserAdminServiceTests : IDisposable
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
    public UserAdminServiceTests()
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
    /// Verifica che un utente non-amministratore non possa gestire gli utenti.
    /// </summary>
    [Fact]
    public async Task NonAdministrator_CannotManageUsers()
    {
        // Arrange
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);
        await _authService.LoginAsync("admin", "Password1", CancellationToken.None);

        var adminUser = _currentUser.User!;
        var officeUser = new User("office", "Office User", _hasher.Hash("OfficePass1"), UserRole.Office);
        await _userRepository.AddAsync(officeUser, CancellationToken.None);
        await _userRepository.SaveChangesAsync(CancellationToken.None);

        var officeCurrentUser = new CurrentUser();
        officeCurrentUser.SignIn(officeUser);

        var svc = new UserAdminService(_userRepository, _hasher, officeCurrentUser);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<DomainException>(() => svc.ListAsync(CancellationToken.None));
        Assert.Contains("Solo l'amministratore", ex.Message);
    }

    /// <summary>
    /// Verifica che un utente creato possa effettuare il login con la password impostata.
    /// </summary>
    [Fact]
    public async Task Create_ThenLoginWithNewPassword()
    {
        // Arrange
        var (svc, _) = await AdminAsync();

        // Act
        await svc.CreateAsync("mario", "Mario Rossi", null, UserRole.Office, "password123", CancellationToken.None);

        var loginResult = await _authService.LoginAsync("mario", "password123", CancellationToken.None);

        // Assert
        Assert.True(loginResult.Succeeded);
    }

    /// <summary>
    /// Verifica che la creazione di un utente con username duplicato lanci DomainException.
    /// </summary>
    [Fact]
    public async Task Create_DuplicateUsername_Throws()
    {
        // Arrange
        var (svc, _) = await AdminAsync();
        await svc.CreateAsync("mario", "Mario Rossi", null, UserRole.Office, "password123", CancellationToken.None);

        // Act & Assert
        await Assert.ThrowsAsync<DomainException>(
            () => svc.CreateAsync("mario", "Mario Duplicato", null, UserRole.Office, "password456", CancellationToken.None));
    }

    /// <summary>
    /// Verifica che la creazione di un utente con password troppo corta lanci DomainException.
    /// </summary>
    [Fact]
    public async Task Create_ShortPassword_Throws()
    {
        // Arrange
        var (svc, _) = await AdminAsync();

        // Act & Assert
        await Assert.ThrowsAsync<DomainException>(
            () => svc.CreateAsync("mario", "Mario Rossi", null, UserRole.Office, "corta", CancellationToken.None));
    }

    /// <summary>
    /// Verifica che dopo il reset della password la vecchia non funzioni più e la nuova sì.
    /// </summary>
    [Fact]
    public async Task ResetPassword_OldPasswordNoLongerWorks()
    {
        // Arrange
        var (svc, _) = await AdminAsync();
        var created = await svc.CreateAsync("mario", "Mario Rossi", null, UserRole.Office, "password123", CancellationToken.None);

        // Act
        await svc.ResetPasswordAsync(created.Id, "nuovapass99", CancellationToken.None);

        // Assert – vecchia password fallisce
        var oldResult = await _authService.LoginAsync("mario", "password123", CancellationToken.None);
        Assert.False(oldResult.Succeeded);

        // Assert – nuova password riesce
        var newResult = await _authService.LoginAsync("mario", "nuovapass99", CancellationToken.None);
        Assert.True(newResult.Succeeded);
    }

    /// <summary>
    /// Verifica che un utente disattivato non possa effettuare il login.
    /// </summary>
    [Fact]
    public async Task Deactivate_UserCannotLogin()
    {
        // Arrange
        var (svc, _) = await AdminAsync();
        var created = await svc.CreateAsync("mario", "Mario Rossi", null, UserRole.Office, "password123", CancellationToken.None);

        // Act
        await svc.SetActiveAsync(created.Id, false, CancellationToken.None);

        var result = await _authService.LoginAsync("mario", "password123", CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
    }

    /// <summary>
    /// Verifica che un amministratore non possa disattivare se stesso.
    /// </summary>
    [Fact]
    public async Task CannotDeactivateYourself()
    {
        // Arrange
        var (svc, admin) = await AdminAsync();

        // Act & Assert
        await Assert.ThrowsAsync<DomainException>(
            () => svc.SetActiveAsync(admin.Id, false, CancellationToken.None));
    }

    /// <summary>
    /// Verifica che l'ultimo amministratore non possa essere degradato.
    /// </summary>
    [Fact]
    public async Task LastAdministrator_CannotBeDemoted()
    {
        // Arrange
        var (svc, admin) = await AdminAsync();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<DomainException>(
            () => svc.UpdateAsync(admin.Id, "Admin", null, UserRole.Office, CancellationToken.None));
        Assert.Contains("almeno un amministratore", ex.Message);
    }

    /// <summary>
    /// Helper privato: crea l'amministratore iniziale, esegue il login e restituisce
    /// un'istanza di <see cref="UserAdminService"/> con il CurrentUser autenticato.
    /// </summary>
    private async Task<(UserAdminService svc, User admin)> AdminAsync()
    {
        await _authService.CreateInitialAdministratorAsync("admin", "Amministratore", "Password1", CancellationToken.None);
        await _authService.LoginAsync("admin", "Password1", CancellationToken.None);

        var admin = _currentUser.User!;
        var svc = new UserAdminService(_userRepository, _hasher, _currentUser);
        return (svc, admin);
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
