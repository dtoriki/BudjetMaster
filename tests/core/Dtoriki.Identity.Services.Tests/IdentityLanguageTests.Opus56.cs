/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются тексты служб Identity на разных языках.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Причина отказа читается на языке, который действует в момент чтения.
 */

using System.Globalization;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Dtoriki.Identity.Services.Sign;

namespace Dtoriki.Identity.Services.Tests;

public partial class IdentityLanguageTests : IDisposable
{
    private readonly IdentityServicesFixture _fixture = new();

    public void Dispose()
    {
        _fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    /*
     * Этот тест проверяет, что отказ во входе, полученный на русском языке, после смены языка читается на английском.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task SignInReason_FollowsLanguage_WhenItIsChangedLater()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
        SignInOperationResult<Guid> result = await _fixture.ExecuteAsync((ISignService service) =>
            service.ValidateCredentialsAsync("nobody", "wrong", rememberMe: false, cancellationToken));

        // Act
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

        // Assert
        Assert.StartsWith("Incorrect username or password.", result.Reason);
    }

    /*
     * Этот тест проверяет, что ошибка Identity с подставленным числом тоже читается на новом языке.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RegistrationReasons_FollowLanguage_WhenItIsChangedLater()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
        OperationResult<string> result = await _fixture.ExecuteAsync((ISelfRegistrationService service) =>
            service.RegisterAsync("alice", "alice@example.test", "aB1!", clientAddress: null, cancellationToken));

        // Act
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

        // Assert
        Assert.Equal(["Minimum password length: 6."], result.Reasons);
    }
}
