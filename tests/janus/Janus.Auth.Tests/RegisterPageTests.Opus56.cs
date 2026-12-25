/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется страница Register.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Страница содержит рамку Janus, заголовок формы, все поля и пояснение к паролю.
 * 2. Обе кнопки показа пароля доступны с клавиатуры.
 * 3. Ссылка на вход передаёт адрес возврата.
 */

using System.Net;
using System.Text.RegularExpressions;

namespace Janus.Auth.Tests;

public partial class RegisterPageTests
{
    /*
     * Этот тест проверяет, что страница регистрации содержит каждую из своих частей.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("<h1[^>]*>Janus</h1>")]
    [InlineData("<h2[^>]*>Регистрация</h2>")]
    [InlineData("<input[^>]*autocomplete=\"username\"")]
    [InlineData("<input[^>]*autocomplete=\"email\"")]
    [InlineData("Не менее 12 символов")]
    public async Task Register_ContainsPart_WhenPageIsOpened(string expectedPattern)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, "/register", cancellationToken);

        // Assert
        Assert.Matches(expectedPattern, html);
    }

    /*
     * Этот тест проверяет, что у пароля и его повтора есть кнопки показа, доступные с клавиатуры.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Register_KeepsPasswordButtonsInTabOrder_WhenPageIsOpened()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, "/register", cancellationToken);
        int reachableButtons = Regex.Matches(html, "<button[^>]*aria-label=\"Показать пароль\"[^>]*>")
            .Count(match => !match.Value.Contains("tabindex=\"-1\""));

        // Assert
        Assert.Equal(2, reachableButtons);
    }

    /*
     * Этот тест проверяет, что ссылка на вход сохраняет адрес возврата, если он задан.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("/register", "href=\"/login\"")]
    [InlineData("/register?returnUrl=%2Fconnect%2Fauthorize%3Fa%3D1%26b%3D2", "href=\"/login?returnUrl=%2Fconnect%2Fauthorize%3Fa%3D1%26b%3D2\"")]
    public async Task Register_LinksToLogin_WithReturnUrl(string path, string expectedLink)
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
