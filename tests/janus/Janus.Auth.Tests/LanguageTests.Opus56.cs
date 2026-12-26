/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется выбор языка страниц и писем сервера авторизации.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Язык берётся из cookie, без неё — из браузера, а если он не подходит, используется русский.
 * 2. Заголовок страницы переведён и у каждой страницы свой.
 * 3. Письмо создаётся на языке того, кто его запросил.
 * 4. Скрипт выбора языка доступен.
 */

using System.Globalization;
using System.Net;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Mail;
using Microsoft.Extensions.DependencyInjection;

namespace Janus.Auth.Tests;

public partial class LanguageTests
{
    private const string ENGLISH_COOKIE = ".AspNetCore.Culture=c%3Den%7Cuic%3Den";

    /*
     * Этот тест проверяет, на каком языке открывается страница.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(null, null, "<html lang=\"ru\">")]
    [InlineData("en-US,en;q=0.9", null, "<html lang=\"en\">")]
    [InlineData("ru-RU,en;q=0.5", null, "<html lang=\"ru\">")]
    [InlineData("de-DE", null, "<html lang=\"ru\">")]
    [InlineData("ru", ENGLISH_COOKIE, "<html lang=\"en\">")]
    [InlineData("en", null, "<title>Sign in — Janus Ins & Outs</title>")]
    [InlineData("ru", null, "<title>Вход — Janus Ins & Outs</title>")]
    [InlineData("en", null, "Forgot your password?")]
    [InlineData("en", null, "aria-label=\"Show password\"")]
    public async Task Login_ContainsText_InRequestedLanguage(string? acceptLanguage, string? cookie, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, "/login", acceptLanguage, cookie, cancellationToken);

        // Assert
        Assert.Contains(expected, html);
    }

    /*
     * Этот тест проверяет, что у каждой страницы свой переведённый заголовок.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("/register", "Create an account")]
    [InlineData("/forgot-password", "Reset your password")]
    [InlineData("/reset-password", "New password")]
    [InlineData("/confirm-email", "Confirm your email")]
    [InlineData("/access-denied", "Access denied")]
    [InlineData("/error", "Error")]
    public async Task Page_HasEnglishTitle_WhenLanguageIsEnglish(string path, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        string html = await GetHtmlAsync(server, path, "en", cookie: null, cancellationToken);

        // Assert
        Assert.Contains($"<title>{expected} — Janus Ins & Outs</title>", html);
    }

    /*
     * Этот тест проверяет, что тема, текст и оформление письма созданы на языке запроса.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("en", "Confirm your email — Janus Ins & Outs")]
    [InlineData("en", "The link is valid for 3 days")]
    [InlineData("en", "<html lang=\"en\">")]
    [InlineData("en", "If the button doesn't work")]
    [InlineData("ru", "Подтвердите адрес — Janus Ins & Outs")]
    [InlineData("ru", "<html lang=\"ru\">")]
    public async Task ConfirmationLetter_ContainsText_InRequestedLanguage(string language, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        // Act
        await server.ExecuteAsync(provider => provider
            .GetRequiredService<ISelfRegistrationService>()
            .RegisterAsync("reader", "reader@example.test", "CorrectHorseBattery1!", clientAddress: null, cancellationToken));

        // Assert
        MailLetter letter = server.MailQueue.Letters.Single();
        Assert.Contains(expected, WebUtility.HtmlDecode($"{letter.Subject}\n{letter.TextBody}\n{letter.HtmlBody}"));
    }

    /*
     * Этот тест проверяет, что скрипт, который запоминает выбор языка, отдаётся сервером.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task LanguageScript_IsServed()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync("/_content/Dtoriki.Blazor.Localization/language.js", cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<string> GetHtmlAsync(
        AuthServerFixture server,
        string path,
        string? acceptLanguage,
        string? cookie,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, path);
        if (acceptLanguage is not null)
        {
            request.Headers.Add("Accept-Language", acceptLanguage);
        }

        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        using HttpResponseMessage response = await server.SendAsync(request, cancellationToken);

        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
