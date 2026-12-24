/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс SignService.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Успешный вход и сброс счётчика неудачных попыток.
 * 2. Блокировка учётной записи после серии неверных паролей.
 * 3. Отказ во входе по одному паролю при включённом втором факторе.
 * 4. Одинаковый текст отказа для неизвестной и заблокированной учётной записи.
 */

using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Dtoriki.Identity.Services.Sign;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.Identity.Services.Tests;

public partial class SignServiceTests : IAsyncLifetime
{
    private const string USER_NAME = "alice";
    private const string WRONG_PASSWORD = "wrong";

    private readonly IdentityServicesFixture _fixture = new();

    public async ValueTask InitializeAsync()
    {
        OperationResult<UserRegisterSuccessObject> result = await _fixture.ExecuteAsync((IUserRegisterService service) =>
            service.RegisterAsync(USER_NAME, "alice@example.test", IdentityServicesFixture.PASSWORD, [], TestContext.Current.CancellationToken));

        _ = result.Value;
    }

    public ValueTask DisposeAsync()
    {
        _fixture.Dispose();

        return ValueTask.CompletedTask;
    }

    /*
     * Этот тест проверяет, что верный пароль принимается.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ValidateCredentialsAsync_ReturnsSuccess_WhenPasswordIsValid()
    {
        // Arrange & Act
        SignInStatus status = await SignInAsync(IdentityServicesFixture.PASSWORD);

        // Assert
        Assert.Equal(SignInStatus.Success, status);
    }

    /*
     * Этот тест проверяет, что после исчерпания попыток не принимается даже верный пароль.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ValidateCredentialsAsync_ReturnsLockedOut_WhenAttemptsAreExhausted()
    {
        // Arrange
        await FailSignInAsync(IdentityServicesFixture.MAX_FAILED_ATTEMPTS);

        // Act
        SignInStatus status = await SignInAsync(IdentityServicesFixture.PASSWORD);

        // Assert
        Assert.Equal(SignInStatus.LockedOut, status);
    }

    /*
     * Этот тест проверяет, что попытка, исчерпавшая лимит, сразу сообщает о блокировке.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ValidateCredentialsAsync_ReturnsLockedOut_WhenAttemptReachesLimit()
    {
        // Arrange
        await FailSignInAsync(IdentityServicesFixture.MAX_FAILED_ATTEMPTS - 1);

        // Act
        SignInStatus status = await SignInAsync(WRONG_PASSWORD);

        // Assert
        Assert.Equal(SignInStatus.LockedOut, status);
    }

    /*
     * Этот тест проверяет, что успешный вход сбрасывает счётчик неудачных попыток.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ValidateCredentialsAsync_ResetsFailedCount_WhenPasswordIsValid()
    {
        // Arrange
        await FailSignInAsync(IdentityServicesFixture.MAX_FAILED_ATTEMPTS - 1);

        // Act
        await SignInAsync(IdentityServicesFixture.PASSWORD);

        // Assert
        await using TestIdentityContext context = _fixture.CreateContext();
        Assert.Equal(0, await context.Users.Select(user => user.AccessFailedCount).SingleAsync(TestContext.Current.CancellationToken));
    }

    /*
     * Этот тест проверяет, что при включённом втором факторе одного пароля недостаточно.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ValidateCredentialsAsync_ReturnsRequiresTwoFactor_WhenTwoFactorIsEnabled()
    {
        // Arrange
        await _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
        {
            IdentityUserEntity? user = await manager.FindByNameAsync(USER_NAME);

            return await manager.SetTwoFactorEnabledAsync(user!, true);
        });

        // Act
        SignInStatus status = await SignInAsync(IdentityServicesFixture.PASSWORD);

        // Assert
        Assert.Equal(SignInStatus.RequiresTwoFactor, status);
    }

    /*
     * Этот тест проверяет, что текст отказа не выдаёт существование заблокированной учётной записи.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ValidateCredentialsAsync_ReturnsSameReason_WhenUserIsLockedOutOrUnknown()
    {
        // Arrange
        await FailSignInAsync(IdentityServicesFixture.MAX_FAILED_ATTEMPTS);
        string unknownReason = await GetReasonAsync("nobody");

        // Act
        string lockedOutReason = await GetReasonAsync(USER_NAME);

        // Assert
        Assert.Equal(unknownReason, lockedOutReason);
    }

    private Task<string> GetReasonAsync(string userName)
    {
        return _fixture.ExecuteAsync(async (ISignService service) =>
        {
            SignInOperationResult<Guid> result = await service.ValidateCredentialsAsync(userName, WRONG_PASSWORD, rememberMe: false, TestContext.Current.CancellationToken);

            return result.Reason;
        });
    }

    private Task<SignInStatus> SignInAsync(string password)
    {
        return _fixture.ExecuteAsync(async (ISignService service) =>
        {
            SignInOperationResult<Guid> result = await service.ValidateCredentialsAsync(USER_NAME, password, rememberMe: false, TestContext.Current.CancellationToken);

            return result.Status;
        });
    }

    private async Task FailSignInAsync(int attempts)
    {
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            await SignInAsync(WRONG_PASSWORD);
        }
    }
}
