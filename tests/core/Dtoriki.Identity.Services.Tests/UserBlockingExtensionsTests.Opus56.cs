/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс UserBlockingExtensions.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Заблокированный пользователь не может войти даже с верным паролем.
 * 2. Разблокированный пользователь снова может войти.
 * 3. Временная блокировка после неверных паролей не считается бессрочной.
 */

using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Sign;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Tests;

public partial class UserBlockingExtensionsTests : IAsyncLifetime
{
    private const string USER_NAME = "alice";

    private readonly IdentityServicesFixture _fixture = new();

    public async ValueTask InitializeAsync()
    {
        await _fixture.ExecuteAsync((IUserRegisterService service) => service.RegisterAsync(
            USER_NAME,
            "alice@example.test",
            IdentityServicesFixture.PASSWORD,
            [],
            TestContext.Current.CancellationToken));
    }

    public ValueTask DisposeAsync()
    {
        _fixture.Dispose();

        return ValueTask.CompletedTask;
    }

    /*
     * Этот тест проверяет, что верный пароль не помогает войти после блокировки.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task BlockAsync_PreventsSignIn()
    {
        // Arrange
        await BlockAsync();

        // Act
        SignInStatus status = await SignInAsync(IdentityServicesFixture.PASSWORD);

        // Assert
        Assert.Equal(SignInStatus.LockedOut, status);
    }

    /*
     * Этот тест проверяет, что признак блокировки сохраняется в базе.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task IsBlocked_ReturnsTrue_WhenUserIsBlocked()
    {
        // Arrange
        await BlockAsync();

        // Act
        bool isBlocked = await IsBlockedAsync();

        // Assert
        Assert.True(isBlocked);
    }

    /*
     * Этот тест проверяет, что после снятия блокировки вход снова возможен.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task UnblockAsync_AllowsSignIn()
    {
        // Arrange
        await BlockAsync();
        await _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
            await manager.UnblockAsync((await manager.FindByNameAsync(USER_NAME))!));

        // Act
        SignInStatus status = await SignInAsync(IdentityServicesFixture.PASSWORD);

        // Assert
        Assert.Equal(SignInStatus.Success, status);
    }

    /*
     * Этот тест проверяет, что блокировка за неверные пароли остаётся временной.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task IsBlocked_ReturnsFalse_WhenUserIsLockedOutByWrongPasswords()
    {
        // Arrange
        for (int attempt = 0; attempt < IdentityServicesFixture.MAX_FAILED_ATTEMPTS; attempt++)
        {
            await SignInAsync("wrong");
        }

        // Act
        bool isBlocked = await IsBlockedAsync();

        // Assert
        Assert.False(isBlocked);
    }

    private Task<IdentityResult> BlockAsync()
    {
        return _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
            await manager.BlockAsync((await manager.FindByNameAsync(USER_NAME))!));
    }

    private Task<bool> IsBlockedAsync()
    {
        return _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
            (await manager.FindByNameAsync(USER_NAME))!.IsBlocked);
    }

    private Task<SignInStatus> SignInAsync(string password)
    {
        return _fixture.ExecuteAsync(async (ISignService service) =>
            (await service.ValidateCredentialsAsync(USER_NAME, password, rememberMe: false, TestContext.Current.CancellationToken)).Status);
    }
}
