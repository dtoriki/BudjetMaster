/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется страница Login и разметка _Host, общая для всех страниц.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Сообщение о непредвиденной ошибке скрыто, пока его не покажет Blazor.
 * 2. Страница содержит рамку Janus, заголовок формы и доступную кнопку показа пароля.
 * 3. Ссылка на регистрацию передаёт адрес возврата.
 * 4. Тема применяется до загрузки стилей.
 */

using System.Net;

namespace Janus.Auth.Tests;

public partial class LoginPageTests
{
    /*
     * Этот тест проверяет, что сообщение о непредвиденной ошибке скрыто на только что открытой странице.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Host_HidesErrorMessage_WhenPageIsOpened()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, "/login", cancellationToken);

        // Assert
        Assert.Contains("<div id=\"blazor-error-ui\" style=\"display: none\">", html);
    }

    /*
     * Этот тест проверяет, что скрипт темы стоит в разметке раньше стилей:
     * иначе страница успела бы показаться в другой теме.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Host_LoadsThemeScriptBeforeStyles_WhenPageIsOpened()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, "/login", cancellationToken);

        // Assert
        Assert.Matches("(?s)<script src=\"_content/Janus.Mud/janus-theme.js.*<link rel=\"stylesheet\"", html);
    }

    /*
     * Этот тест проверяет, что страница входа содержит каждую из своих частей.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("<h1[^>]*>Janus</h1>")]
    [InlineData("<h2[^>]*>Вход в систему</h2>")]
    [InlineData("<button[^>]*aria-label=\"Показать пароль\"")]
    public async Task Login_ContainsPart_WhenPageIsOpened(string expectedPattern)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, "/login", cancellationToken);

        // Assert
        Assert.Matches(expectedPattern, html);
    }

    /*
     * Этот тест проверяет, что кнопка показа пароля доступна с клавиатуры.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Login_KeepsPasswordButtonInTabOrder_WhenPageIsOpened()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, "/login", cancellationToken);

        // Assert
        Assert.DoesNotMatch("<button(?=[^>]*aria-label=\"Показать пароль\")[^>]*tabindex=\"-1\"", html);
    }

    /*
     * Этот тест проверяет, что ссылка на регистрацию сохраняет адрес возврата, если он задан.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("/login", "href=\"/register\"")]
    [InlineData("/login?returnUrl=%2Fconnect%2Fauthorize%3Fa%3D1%26b%3D2", "href=\"/register?returnUrl=%2Fconnect%2Fauthorize%3Fa%3D1%26b%3D2\"")]
    public async Task Login_LinksToRegistration_WithReturnUrl(string path, string expectedLink)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, path, cancellationToken);

        // Assert
        Assert.Contains(expectedLink, html);
    }

    private static async Task<string> GetHtmlAsync(AuthServerFixture server, string path, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await server.GetAsync(path, cancellationToken);

        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
