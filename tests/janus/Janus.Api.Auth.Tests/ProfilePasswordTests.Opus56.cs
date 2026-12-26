/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс ProfileController на API, поднятом в памяти.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Пароль меняется только по верному текущему паролю и по правилам Janus, новый должен отличаться от текущего.
 * 2. Неверные текущие пароли ведут к временной блокировке, верный сбрасывает счётчик.
 * 3. После смены адреса на новый адрес приходит письмо со ссылкой на сервер авторизации.
 * 4. Письмо можно запросить повторно, пока не исчерпан лимит.
 */

using System.Net;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Accounts;
using Dtoriki.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Janus.Api.Auth.Tests;

public partial class ProfilePasswordTests
{
    private const string PASSWORD_URI = "/api/profile/password";
    private const string CONFIRMATION_URI = "/api/profile/email-confirmation";
    private const string NEW_PASSWORD = "AnotherHorseBattery2!";
    private const string NEW_EMAIL = "new@example.test";
    private const int MAX_FAILED_ATTEMPTS = 5;

    /*
     * Этот тест проверяет ответ на смену пароля.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(AuthApiFixture.PASSWORD, NEW_PASSWORD, HttpStatusCode.NoContent)]
    [InlineData("wrong", NEW_PASSWORD, HttpStatusCode.BadRequest)]
    [InlineData(AuthApiFixture.PASSWORD, "weak", HttpStatusCode.BadRequest)]
    [InlineData("", NEW_PASSWORD, HttpStatusCode.BadRequest)]
    [InlineData(AuthApiFixture.PASSWORD, AuthApiFixture.PASSWORD, HttpStatusCode.BadRequest)]
    public async Task ChangePassword_ReturnsStatus(string currentPassword, string newPassword, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        HttpStatusCode status = await ChangePasswordAsync(api, currentPassword, newPassword, cancellationToken);

        // Assert
        Assert.Equal(expected, status);
    }

    /*
     * Этот тест проверяет, какой пароль действует после попытки его сменить.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(AuthApiFixture.PASSWORD, NEW_PASSWORD)]
    [InlineData("wrong", AuthApiFixture.PASSWORD)]
    public async Task ChangePassword_ReplacesPassword_OnlyWhenCurrentIsCorrect(string currentPassword, string expectedPassword)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        await ChangePasswordAsync(api, currentPassword, NEW_PASSWORD, cancellationToken);

        // Act
        bool isValid = await ExecuteAsync(api, (manager, user) => manager.CheckPasswordAsync(user, expectedPassword));

        // Assert
        Assert.True(isValid);
    }

    /*
     * Этот тест проверяет, что после серии неверных паролей не принимается и верный.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ChangePassword_ReturnsLocked_WhenAttemptsAreExhausted()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        for (int index = 0; index < MAX_FAILED_ATTEMPTS; index++)
        {
            await ChangePasswordAsync(api, "wrong", NEW_PASSWORD, cancellationToken);
        }

        // Act
        HttpStatusCode status = await ChangePasswordAsync(api, AuthApiFixture.PASSWORD, NEW_PASSWORD, cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Locked, status);
    }

    /*
     * Этот тест проверяет, что успешная смена пароля сбрасывает счётчик неверных.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ChangePassword_ResetsFailedAttempts_WhenSucceeded()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        await ChangePasswordAsync(api, "wrong", NEW_PASSWORD, cancellationToken);
        await ChangePasswordAsync(api, AuthApiFixture.PASSWORD, NEW_PASSWORD, cancellationToken);

        // Act
        int failedCount = await ExecuteAsync(api, (manager, user) => manager.GetAccessFailedCountAsync(user));

        // Assert
        Assert.Equal(0, failedCount);
    }

    /*
     * Этот тест проверяет, что письмо после смены адреса уходит на новый адрес.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task UpdateProfile_SendsLetterToNewEmail()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        await ChangeEmailAsync(api, cancellationToken);

        // Assert
        Assert.Equal([NEW_EMAIL], api.MailQueue.Letters.Select(letter => letter.To));
    }

    /*
     * Этот тест проверяет, что приложение отправляет письма в оформлении Janus.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Letter_UsesJanusLayout()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        await ChangeEmailAsync(api, cancellationToken);

        // Assert
        Assert.Contains(">Ins</span>", api.MailQueue.Letters.Single().HtmlBody);
    }

    /*
     * Этот тест проверяет, что ссылка из письма API ведёт на сервер авторизации и подтверждает новый адрес.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task UpdateProfile_SendsWorkingLink()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        await ChangeEmailAsync(api, cancellationToken);
        MailLetter letter = api.MailQueue.Letters.Single();
        (Guid userId, string code) = CapturingMailQueue.ReadLink(letter);

        // Act
        bool isConfirmed = letter.TextBody.Contains($"{AuthApiFixture.ISSUER}confirm-email?")
            && await api.ExecuteAsync(provider => provider
                .GetRequiredService<IEmailConfirmationService>()
                .ConfirmAsync(userId, code, cancellationToken));

        // Assert
        Assert.True(isConfirmed);
    }

    /*
     * Этот тест проверяет ответ на повторный запрос письма.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(0, HttpStatusCode.Accepted)]
    [InlineData(3, HttpStatusCode.TooManyRequests)]
    public async Task EmailConfirmation_IsLimited(int previousRequests, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        for (int index = 0; index < previousRequests; index++)
        {
            using HttpResponseMessage _ = await api.SendAsUserAsync(HttpMethod.Post, CONFIRMATION_URI, cancellationToken);
        }

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(HttpMethod.Post, CONFIRMATION_URI, cancellationToken);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task<HttpStatusCode> ChangePasswordAsync(
        AuthApiFixture api,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await api.SendAsUserAsync(
            HttpMethod.Put,
            PASSWORD_URI,
            cancellationToken,
            new { currentPassword, newPassword });

        return response.StatusCode;
    }

    private static async Task ChangeEmailAsync(AuthApiFixture api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await api.SendAsUserAsync(
            HttpMethod.Put,
            "/api/profile",
            cancellationToken,
            new { email = NEW_EMAIL });

        response.EnsureSuccessStatusCode();
    }

    private static Task<TResult> ExecuteAsync<TResult>(
        AuthApiFixture api,
        Func<UserManager<IdentityUserEntity>, IdentityUserEntity, Task<TResult>> action)
    {
        return api.ExecuteAsync(async provider =>
        {
            UserManager<IdentityUserEntity> manager = provider.GetRequiredService<UserManager<IdentityUserEntity>>();

            return await action(manager, (await manager.FindByNameAsync(AuthApiFixture.USER_NAME))!);
        });
    }
}
