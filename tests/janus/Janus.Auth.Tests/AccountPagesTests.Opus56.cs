/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются страницы ForgotPassword, ResetPassword, ConfirmEmail и проверка метки
 * безопасности в AuthorizationController.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Каждая страница показывает свою форму, а без кода — сообщение о неполной ссылке.
 * 2. Страница входа ведёт на восстановление пароля и сохраняет адрес возврата.
 * 3. Ссылки из писем ведут на существующие страницы.
 * 4. Открытие ссылки само по себе адрес не подтверждает.
 * 5. После смены пароля прежний refresh-токен не действует.
 * 6. Письма отправляются в оформлении Janus.
 */

using System.Net;
using System.Text.Json;
using System.Web;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Janus.Auth.Tests;

public partial class AccountPagesTests
{
    private const string LINK_QUERY = "?userId=0b0f2f0e-4d53-4a55-9d0e-0a8a5f0c1d11&code=abc";
    private const string NEW_PASSWORD = "AnotherHorseBattery2!";

    /*
     * Этот тест проверяет содержимое страниц.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("/login", "href=\"/forgot-password\"")]
    [InlineData("/login?returnUrl=%2Fa%3Fb%3D1", "href=\"/forgot-password?returnUrl=%2Fa%3Fb%3D1\"")]
    [InlineData("/forgot-password", "Отправить ссылку")]
    [InlineData("/forgot-password?returnUrl=%2Fa%3Fb%3D1", "href=\"/login?returnUrl=%2Fa%3Fb%3D1\"")]
    [InlineData("/reset-password" + LINK_QUERY, "Сохранить пароль")]
    [InlineData("/reset-password" + LINK_QUERY, "Не менее 12 символов")]
    [InlineData("/reset-password", "Ссылка неполная")]
    [InlineData("/reset-password?userId=1&code=abc", "Ссылка неполная")]
    [InlineData("/confirm-email" + LINK_QUERY, "Подтвердить адрес")]
    [InlineData("/confirm-email", "Ссылка неполная")]
    public async Task Page_ContainsText(string path, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, path, cancellationToken);

        // Assert
        Assert.Contains(expected, html);
    }

    /*
     * Этот тест проверяет, что ссылки из писем ведут на адрес издателя и открывают нужную форму.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(false, "Подтвердить адрес")]
    [InlineData(true, "Сохранить пароль")]
    public async Task LetterLink_OpensForm(bool isRecovery, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        Uri link = await SendLetterAsync(server, isRecovery, cancellationToken);

        // Act
        string html = link.GetLeftPart(UriPartial.Authority) + "/" == AuthServerFixture.ISSUER
            ? await GetHtmlAsync(server, link.PathAndQuery, cancellationToken)
            : string.Empty;

        // Assert
        Assert.Contains(expected, html);
    }

    /*
     * Этот тест проверяет, что открытие ссылки без нажатия кнопки не подтверждает адрес.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ConfirmEmail_DoesNotConfirm_WhenPageIsOnlyOpened()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        Uri link = await SendLetterAsync(server, isRecovery: false, cancellationToken);

        // Act
        await GetHtmlAsync(server, link.PathAndQuery, cancellationToken);
        bool isConfirmed = await ExecuteAsync(server, (_, user) => Task.FromResult(user.EmailConfirmed));

        // Assert
        Assert.False(isConfirmed);
    }

    /*
     * Этот тест проверяет, что refresh-токен, выданный до смены пароля, перестаёт действовать.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Refresh_IsRejected_WhenPasswordWasReset(bool isReset, bool expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        string refreshToken = await IssueRefreshTokenAsync(server, cancellationToken);
        if (isReset)
        {
            Uri link = await SendLetterAsync(server, isRecovery: true, cancellationToken);
            await ResetPasswordAsync(server, link, cancellationToken);
        }

        // Act
        JsonElement response = await server.RefreshAsync(refreshToken, cancellationToken);

        // Assert
        Assert.Equal(expected, response.TryGetProperty("access_token", out _));
    }

    /*
     * Этот тест проверяет, что приложение отправляет письма в оформлении Janus.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Letter_UsesJanusLayout()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        await SendLetterAsync(server, isRecovery: false, cancellationToken);

        // Assert
        Assert.Contains(">Ins</span>", server.MailQueue.Letters.Single().HtmlBody);
    }

    private static async Task<Uri> SendLetterAsync(AuthServerFixture server, bool isRecovery, CancellationToken cancellationToken)
    {
        if (isRecovery)
        {
            await ExecuteAsync(server, async (manager, user) =>
                await manager.ConfirmEmailAsync(user, await manager.GenerateEmailConfirmationTokenAsync(user)));
            await server.ExecuteAsync(provider => provider
                .GetRequiredService<IPasswordRecoveryService>()
                .RequestAsync("tester@example.test", clientAddress: null, cancellationToken));
        }
        else
        {
            Guid userId = await ExecuteAsync(server, (_, user) => Task.FromResult(user.Id));
            await server.ExecuteAsync(provider => provider
                .GetRequiredService<IEmailConfirmationService>()
                .SendAsync(userId, cancellationToken));
        }

        return new Uri(server.MailQueue.Letters
            .Last()
            .TextBody
            .Split('\n')
            .First(line => line.StartsWith("https://", StringComparison.Ordinal)));
    }

    private static Task<bool> ResetPasswordAsync(AuthServerFixture server, Uri link, CancellationToken cancellationToken)
    {
        System.Collections.Specialized.NameValueCollection query = HttpUtility.ParseQueryString(link.Query);

        return server.ExecuteAsync(async provider => (await provider
            .GetRequiredService<IPasswordRecoveryService>()
            .ResetAsync(Guid.Parse(query["userId"]!), query["code"]!, NEW_PASSWORD, cancellationToken)).IsSuccess);
    }

    private static async Task<string> IssueRefreshTokenAsync(AuthServerFixture server, CancellationToken cancellationToken)
    {
        string authorizeUri = AuthServerFixture.BuildAuthorizeUri(scope: "openid offline_access auth-api");
        await server.SignInAsync(authorizeUri, cancellationToken);
        using HttpResponseMessage response = await server.GetAsync(authorizeUri, cancellationToken);
        string code = HttpUtility.ParseQueryString(response.Headers.Location!.Query)["code"]!;
        JsonElement tokens = await server.ExchangeCodeAsync(code, cancellationToken);

        return tokens.GetProperty("refresh_token").GetString()!;
    }

    private static Task<TResult> ExecuteAsync<TResult>(
        AuthServerFixture server,
        Func<UserManager<IdentityUserEntity>, IdentityUserEntity, Task<TResult>> action)
    {
        return server.ExecuteAsync(async provider =>
        {
            UserManager<IdentityUserEntity> manager = provider.GetRequiredService<UserManager<IdentityUserEntity>>();

            return await action(manager, (await manager.FindByNameAsync(AuthServerFixture.USER_NAME))!);
        });
    }

    private static async Task<string> GetHtmlAsync(AuthServerFixture server, string path, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await server.GetAsync(path, cancellationToken);

        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
