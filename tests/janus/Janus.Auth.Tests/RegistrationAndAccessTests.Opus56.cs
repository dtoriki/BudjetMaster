/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы AppStartup, AuthorizationController и AdministratorSeeder:
 * регистрация, адресат токена, блокировка и создание первого администратора.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Страница регистрации открывается без входа.
 * 2. Имя пользователя, похожее на адрес почты, отклоняется.
 * 3. Зарегистрированный пользователь входит и возвращается к прерванному запросу.
 * 4. Издатель токена берётся из настроек и не зависит от адреса запроса.
 * 5. Токен адресован только тому API, область которого запрошена.
 * 6. Заблокированный пользователь не получает ни код, ни новые токены.
 * 7. Администратор создаётся из конфигурации один раз и не получается из чужой учётной записи.
 */

using System.Net;
using System.Text.Json;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Janus.Auth.Options;
using Janus.Auth.Seed;
using Janus.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Janus.Auth.Tests;

public partial class RegistrationAndAccessTests
{
    private const string NEW_USER_NAME = "newcomer";
    private const string PASSWORD = "CorrectHorseBattery1!";

    /*
     * Этот тест проверяет, что страница регистрации доступна без входа.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RegisterPage_ReturnsForm_WhenUserIsNotSignedIn()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync("/register", cancellationToken);
        string html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(cancellationToken));

        // Assert
        Assert.Contains("Зарегистрироваться", html);
    }

    /*
     * Этот тест проверяет, что нельзя занять имя пользователя, совпадающее с чужим адресом почты.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("victim@example.test", false)]
    [InlineData(NEW_USER_NAME, true)]
    public async Task SelfRegistration_AcceptsOnlyNamesUnlikeEmail(string userName, bool expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        OperationResult<string> result = await RegisterAsync(server, userName, cancellationToken);

        // Assert
        Assert.Equal(expected, result.IsSuccess);
    }

    /*
     * Этот тест проверяет, что после регистрации клиент получает код без повторного ввода пароля.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task SelfRegistration_ContinuesAuthorization_WhenTokenIsExchanged()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        OperationResult<string> result = await RegisterAsync(server, NEW_USER_NAME, cancellationToken);
        using HttpResponseMessage login = await server.GetAsync(
            $"/account/perform-login?token={result.Value}&returnUrl={Uri.EscapeDataString(AuthServerFixture.BuildAuthorizeUri())}",
            cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(login.Headers.Location!.OriginalString, cancellationToken);

        // Assert
        Assert.StartsWith(AuthServerFixture.REDIRECT_URI + "?code=", response.Headers.Location?.OriginalString);
    }

    /*
     * Этот тест проверяет, что издатель токена не зависит от адреса, по которому открыт сервер:
     * другие приложения сверяют его с единственным значением из своих настроек.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task AccessToken_ContainsConfiguredIssuer()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        JsonElement tokens = await IssueTokensAsync(server, "openid auth-api", cancellationToken);

        // Assert
        JsonWebToken accessToken = new(tokens.GetProperty("access_token").GetString());
        Assert.Equal(AuthServerFixture.ISSUER, accessToken.Issuer);
    }

    /*
     * Этот тест проверяет, что токен для одного API не подходит другому.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("budget-api", "test-api")]
    [InlineData("auth-api", "test-auth-api")]
    public async Task AccessToken_IsAddressedToRequestedApi(string scope, string expectedAudience)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        JsonElement tokens = await IssueTokensAsync(server, $"openid {scope}", cancellationToken);

        // Assert
        JsonWebToken accessToken = new(tokens.GetProperty("access_token").GetString());
        Assert.Equal([expectedAudience], accessToken.Audiences);
    }

    /*
     * Этот тест проверяет, что заблокированный пользователь с действующей сессией не получает код.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Authorize_ReturnsAccessDenied_WhenUserIsBlocked()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        await server.SignInAsync("/", cancellationToken);
        await BlockAsync(server);

        // Act
        using HttpResponseMessage response = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri(), cancellationToken);

        // Assert
        Assert.Equal("access_denied", QueryHelpers.ParseQuery(response.Headers.Location!.Query)["error"].ToString());
    }

    /*
     * Этот тест проверяет, что refresh-токен перестаёт действовать после блокировки пользователя.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Refresh_IssuesTokenOnlyToActiveUser(bool isBlocked, bool expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        JsonElement tokens = await IssueTokensAsync(server, "openid offline_access auth-api", cancellationToken);
        if (isBlocked)
        {
            await BlockAsync(server);
        }

        // Act
        JsonElement response = await server.RefreshAsync(tokens.GetProperty("refresh_token").GetString()!, cancellationToken);

        // Assert
        Assert.Equal(expected, response.TryGetProperty("access_token", out _));
    }

    /*
     * Этот тест проверяет, что администратор создаётся новой учётной записью, а существующая роль не получает.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("root", "root@example.test", 1)]
    [InlineData(AuthServerFixture.USER_NAME, "root@example.test", 0)]
    [InlineData("root", "tester@example.test", 0)]
    [InlineData("", "", 0)]
    public async Task AdministratorSeeder_CreatesOnlyNewAccount(string userName, string email, int expectedCount)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        await SeedAdministratorAsync(server, userName, email, cancellationToken);

        // Assert
        Assert.Equal(expectedCount, await CountAdministratorsAsync(server));
    }

    /*
     * Этот тест проверяет, что при наличии администратора второй из конфигурации не создаётся.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task AdministratorSeeder_CreatesNothing_WhenAdministratorExists()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        await SeedAdministratorAsync(server, "root", "root@example.test", cancellationToken);

        // Act
        await SeedAdministratorAsync(server, "second", "second@example.test", cancellationToken);

        // Assert
        Assert.Equal(1, await CountAdministratorsAsync(server));
    }

    private static Task<OperationResult<string>> RegisterAsync(AuthServerFixture server, string userName, CancellationToken cancellationToken)
    {
        return server.ExecuteAsync(provider => provider
            .GetRequiredService<ISelfRegistrationService>()
            .RegisterAsync(userName, "newcomer@example.test", PASSWORD, clientAddress: null, cancellationToken));
    }

    private static async Task<JsonElement> IssueTokensAsync(AuthServerFixture server, string scope, CancellationToken cancellationToken)
    {
        string authorizeUri = await server.SignInAsync(AuthServerFixture.BuildAuthorizeUri(scope: scope), cancellationToken);
        using HttpResponseMessage authorization = await server.GetAsync(authorizeUri, cancellationToken);
        string code = QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"].ToString();

        return await server.ExchangeCodeAsync(code, cancellationToken);
    }

    private static Task<IdentityResult> BlockAsync(AuthServerFixture server)
    {
        return server.ExecuteAsync(async provider =>
        {
            UserManager<IdentityUserEntity> manager = provider.GetRequiredService<UserManager<IdentityUserEntity>>();

            return await manager.BlockAsync((await manager.FindByNameAsync(AuthServerFixture.USER_NAME))!);
        });
    }

    private static Task<bool> SeedAdministratorAsync(AuthServerFixture server, string userName, string email, CancellationToken cancellationToken)
    {
        AuthServerOptions options = new()
        {
            Administrator = new AdministratorOptions() { UserName = userName, Email = email, Password = PASSWORD },
        };

        AdministratorSeeder seeder = new(
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<AdministratorSeeder>.Instance);

        return server.ExecuteAsync(async provider =>
        {
            await seeder.SeedAsync(provider, cancellationToken);

            return true;
        });
    }

    private static Task<int> CountAdministratorsAsync(AuthServerFixture server)
    {
        return server.ExecuteAsync(async provider => (await provider
            .GetRequiredService<UserManager<IdentityUserEntity>>()
            .GetUsersInRoleAsync(JanusRoles.ADMINISTRATOR)).Count);
    }
}
