/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы AppStartup и AuthorizationController: вход клиента
 * по потоку Authorization Code + PKCE на сервере, поднятом в памяти.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Пользователь без сессии попадает на форму входа, а не получает 401.
 * 2. Вход проходит целиком: форма, код авторизации, токены.
 * 3. prompt=login и max_age=0 требуют войти заново ровно один раз и не зацикливаются.
 * 4. Повторный вход нельзя пропустить, вернувшись к запросу со старой сессией.
 * 5. prompt=none без сессии возвращает клиенту ошибку login_required.
 * 6. CORS открыт для адресов зарегистрированных клиентов и закрыт для остальных.
 */

using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace Dtoriki.BudjetMaster.Auth.Tests;

public partial class AuthorizationCodeFlowTests
{
    private const string LOGIN_PAGE_PREFIX = "https://auth.test/login?ReturnUrl=";

    /*
     * Этот тест проверяет, что запрос авторизации без сессии перенаправляет на форму входа.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Authorize_RedirectsToLogin_WhenUserIsNotSignedIn()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri(), cancellationToken);

        // Assert
        Assert.Equal((HttpStatusCode.Redirect, true), (response.StatusCode, IsLoginPage(response)));
    }

    /*
     * Этот тест проверяет, что клиент получает токены после входа через форму.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("access_token")]
    [InlineData("id_token")]
    public async Task SignIn_IssuesToken_WhenFlowIsCompleted(string tokenName)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        using HttpResponseMessage challenge = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri(), cancellationToken);
        string authorizeUri = await server.SignInAsync(GetReturnUrl(challenge), cancellationToken);
        using HttpResponseMessage authorization = await server.GetAsync(authorizeUri, cancellationToken);

        // Act
        JsonElement tokens = await server.ExchangeCodeAsync(GetCallbackParameter(authorization, "code"), cancellationToken);

        // Assert
        Assert.True(tokens.TryGetProperty(tokenName, out _), tokens.ToString());
    }

    /*
     * Этот тест проверяет, что требование войти заново отправляет на форму даже при действующей сессии.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("&prompt=login")]
    [InlineData("&max_age=0")]
    public async Task Authorize_RedirectsToLogin_WhenReauthenticationIsRequested(string extraQuery)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        await server.SignInAsync("/", cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri(extraQuery), cancellationToken);

        // Assert
        Assert.Equal((HttpStatusCode.Redirect, true), (response.StatusCode, IsLoginPage(response)));
    }

    /*
     * Этот тест проверяет, что после повторного входа выдаётся код, а не новое перенаправление на форму.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("&prompt=login", true)]
    [InlineData("&prompt=login", false)]
    [InlineData("&max_age=0", true)]
    [InlineData("&max_age=0", false)]
    public async Task Authorize_IssuesCode_WhenUserReauthenticated(string extraQuery, bool hasSession)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        if (hasSession)
        {
            await server.SignInAsync("/", cancellationToken);
        }

        using HttpResponseMessage challenge = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri(extraQuery), cancellationToken);
        string authorizeUri = await server.SignInAsync(GetReturnUrl(challenge), cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(authorizeUri, cancellationToken);

        // Assert
        Assert.StartsWith(AuthServerFixture.REDIRECT_URI + "?code=", response.Headers.Location?.OriginalString);
    }

    /*
     * Этот тест проверяет, что возврат к запросу без повторного входа снова ведёт на форму.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Authorize_RedirectsToLogin_WhenReauthenticationIsSkipped()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        await server.SignInAsync("/", cancellationToken);
        using HttpResponseMessage challenge = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri("&prompt=login"), cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(GetReturnUrl(challenge), cancellationToken);

        // Assert
        Assert.Equal((HttpStatusCode.Redirect, true), (response.StatusCode, IsLoginPage(response)));
    }

    /*
     * Этот тест проверяет, что повторный вход засчитывается только тому запросу, который его потребовал.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Authorize_RedirectsToLogin_WhenAnotherRequestRequiresReauthentication()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        using HttpResponseMessage challenge = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri("&prompt=login"), cancellationToken);
        await server.SignInAsync(GetReturnUrl(challenge), cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(
            AuthServerFixture.BuildAuthorizeUri("&prompt=login&nonce=another"),
            cancellationToken);

        // Assert
        Assert.Equal((HttpStatusCode.Redirect, true), (response.StatusCode, IsLoginPage(response)));
    }

    /*
     * Этот тест проверяет, что при prompt=none клиент получает ошибку вместо формы входа.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Authorize_ReturnsLoginRequired_WhenPromptIsNoneAndUserIsNotSignedIn()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(AuthServerFixture.BuildAuthorizeUri("&prompt=none"), cancellationToken);

        // Assert
        Assert.Equal("login_required", GetCallbackParameter(response, "error"));
    }

    /*
     * Этот тест проверяет, что браузер разрешает чтение ответов только странице зарегистрированного клиента.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("/.well-known/openid-configuration", AuthServerFixture.CLIENT_ORIGIN, AuthServerFixture.CLIENT_ORIGIN)]
    [InlineData("/.well-known/jwks", AuthServerFixture.CLIENT_ORIGIN, AuthServerFixture.CLIENT_ORIGIN)]
    [InlineData("/connect/userinfo", AuthServerFixture.CLIENT_ORIGIN, AuthServerFixture.CLIENT_ORIGIN)]
    [InlineData("/.well-known/openid-configuration", "https://evil.test", null)]
    public async Task Cors_AllowsOnlyClientOrigins(string path, string origin, string? expectedOrigin)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        HttpRequestMessage request = new(HttpMethod.Get, path);
        request.Headers.Add("Origin", origin);

        // Act
        using HttpResponseMessage response = await server.SendAsync(request, cancellationToken);

        // Assert
        Assert.Equal(expectedOrigin, GetAllowedOrigin(response));
    }

    /*
     * Этот тест проверяет, что предварительный запрос к эндпоинту токенов с заголовком Authorization разрешён.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Cors_AllowsPreflight_WhenClientRequestsToken()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        HttpRequestMessage request = new(HttpMethod.Options, "/connect/token");
        request.Headers.Add("Origin", AuthServerFixture.CLIENT_ORIGIN);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        // Act
        using HttpResponseMessage response = await server.SendAsync(request, cancellationToken);

        // Assert
        Assert.Equal(AuthServerFixture.CLIENT_ORIGIN, GetAllowedOrigin(response));
    }

    private static bool IsLoginPage(HttpResponseMessage response)
    {
        return response.Headers.Location?.OriginalString.StartsWith(LOGIN_PAGE_PREFIX, StringComparison.Ordinal) is true;
    }

    private static string GetReturnUrl(HttpResponseMessage response)
    {
        return QueryHelpers.ParseQuery(response.Headers.Location!.Query)["ReturnUrl"].ToString();
    }

    private static string GetCallbackParameter(HttpResponseMessage response, string name)
    {
        return QueryHelpers.ParseQuery(response.Headers.Location!.Query)[name].ToString();
    }

    private static string? GetAllowedOrigin(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values)
            ? values.Single()
            : null;
    }
}
