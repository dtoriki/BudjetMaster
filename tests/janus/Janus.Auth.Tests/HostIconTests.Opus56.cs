/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются значки страницы, подключённые в разметке _Host.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Разметка ссылается на каждый значок.
 * 2. Сервер отдаёт значок по адресу из разметки с нужным типом содержимого.
 */

using System.Net;
using System.Text.RegularExpressions;

namespace Janus.Auth.Tests;

public partial class HostIconTests
{
    /*
     * Этот тест проверяет, что разметка страницы ссылается на каждый значок.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("<link rel=\"icon\" type=\"image/png\" sizes=\"32x32\" href=\"_content/Janus.Mud/favicon-32.png")]
    [InlineData("<link rel=\"icon\" type=\"image/svg+xml\" href=\"_content/Janus.Mud/favicon.svg")]
    [InlineData("<link rel=\"apple-touch-icon\" href=\"_content/Janus.Mud/apple-touch-icon.png")]
    public async Task Host_LinksIcon_WhenPageIsOpened(string expectedLink)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, cancellationToken);

        // Assert
        Assert.Contains(expectedLink, html);
    }

    /*
     * Этот тест проверяет, что по адресу значка из разметки сервер отдаёт картинку нужного типа.
     * При ответе с ошибкой тип содержимого не задан, и тест падает.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("favicon-32.png", "image/png")]
    [InlineData("favicon.svg", "image/svg+xml")]
    [InlineData("apple-touch-icon.png", "image/png")]
    public async Task Host_ServesIcon_WhenLinkIsFollowed(string fileName, string expectedMediaType)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        string html = await GetHtmlAsync(server, cancellationToken);
        string path = Regex.Match(html, $"href=\"(_content/Janus.Mud/{Regex.Escape(fileName)}[^\"]*)\"").Groups[1].Value;

        // Act
        using HttpResponseMessage response = await server.GetAsync($"/{path}", cancellationToken);

        // Assert
        Assert.Equal(expectedMediaType, response.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<string> GetHtmlAsync(AuthServerFixture server, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await server.GetAsync("/login", cancellationToken);

        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
