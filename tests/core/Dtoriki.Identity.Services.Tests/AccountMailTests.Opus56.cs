/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы EmailConfirmationService, PasswordRecoveryService и SelfRegistrationService.
 *
 * Тесты покрывают следующие аспекты:
 * 1. После регистрации приходит письмо, а отказ очереди регистрацию не отменяет.
 * 2. Ссылка из письма подтверждает адрес, а испорченная, чужая и устаревшая после смены адреса — нет.
 * 3. Письмо для восстановления получает только действующий пользователь с подтверждённым адресом.
 * 4. Ответ на запрос восстановления не зависит от того, есть ли такой адрес.
 * 5. Ссылка для восстановления действует один раз и снимает временную блокировку.
 * 6. Текущий пароль нельзя задать повторно, и ссылка после отказа остаётся действительной.
 * 7. Число писем одному пользователю и запросов с одного адреса ограничено.
 */

using System.Net;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Accounts;
using Dtoriki.Identity.Services.Blocking;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Dtoriki.Identity.Services.Sign;
using Dtoriki.Mail;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Tests;

public partial class AccountMailTests : IDisposable
{
    private const string USER_NAME = "alice";
    private const string EMAIL = "alice@example.test";
    private const string NEW_PASSWORD = "AnotherHorseBattery2!";

    private readonly IdentityServicesFixture _fixture = new();

    public void Dispose()
    {
        _fixture.Dispose();
    }

    /*
     * Этот тест проверяет, что после регистрации письмо отправлено на указанный адрес.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Register_SendsConfirmationLetter()
    {
        // Arrange & Act
        await RegisterAsync();

        // Assert
        Assert.Equal([EMAIL], _fixture.MailQueue.Letters.Select(letter => letter.To));
    }

    /*
     * Этот тест проверяет, что регистрация успешна, даже если письмо не принято в очередь.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Register_Succeeds_WhenMailQueueIsUnavailable()
    {
        // Arrange
        _fixture.MailQueue.IsUnavailable = true;

        // Act
        OperationResult<string> result = await RegisterAsync();

        // Assert
        Assert.True(result.IsSuccess);
    }

    /*
     * Этот тест проверяет, что ссылка ведёт на адрес из настроек, а название в разметке экранировано.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(false, IdentityServicesFixture.BASE_URL + "/confirm-email?userId=")]
    [InlineData(true, "href=\"" + IdentityServicesFixture.BASE_URL + "/confirm-email?userId=")]
    [InlineData(true, "Test &amp; Co")]
    public async Task ConfirmationLetter_ContainsPart(bool isHtml, string expected)
    {
        // Arrange
        await RegisterAsync();
        MailLetter letter = _fixture.MailQueue.Letters.Single();

        // Act
        string body = isHtml ? letter.HtmlBody : letter.TextBody;

        // Assert
        Assert.Contains(expected, body);
    }

    /*
     * Этот тест проверяет, что адрес подтверждает только неизменённая ссылка своего пользователя.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("valid", true)]
    [InlineData("damaged", false)]
    [InlineData("not-base64", false)]
    [InlineData("other-user", false)]
    [InlineData("email-changed", false)]
    [InlineData("blocked", false)]
    public async Task Confirm_AcceptsOnlyValidLink(string scenario, bool expected)
    {
        // Arrange
        await RegisterAsync();
        (Guid userId, string code) = CapturingMailQueue.ReadLink(_fixture.MailQueue.Letters.Single());

        switch (scenario)
        {
            case "damaged":
                code = "AAAA" + code[4..];
                break;
            case "not-base64":
                code = "*";
                break;
            case "other-user":
                await RegisterAsync("bob");
                userId = (await FindUserAsync("bob")).Id;
                break;
            case "email-changed":
                await ChangeUserAsync((manager, user) => manager.SetEmailAsync(user, "new@example.test"));
                break;
            case "blocked":
                await ChangeUserAsync((manager, user) => manager.BlockAsync(user));
                break;
        }

        // Act
        bool isConfirmed = await _fixture.ExecuteAsync((IEmailConfirmationService service) =>
            service.ConfirmAsync(userId, code, TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(expected, isConfirmed);
    }

    /*
     * Этот тест проверяет, что код восстановления нельзя заменить кодом подтверждения адреса.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Reset_RejectsConfirmationCode()
    {
        // Arrange
        await RegisterAsync();
        (Guid userId, string code) = CapturingMailQueue.ReadLink(_fixture.MailQueue.Letters.Single());
        await ConfirmEmailAsync();

        // Act
        OperationResult<string> result = await ResetAsync(userId, code);

        // Assert
        Assert.False(result.IsSuccess);
    }

    /*
     * Этот тест проверяет итог повторного запроса письма для подтверждения.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("unconfirmed", ConfirmationLetterStatus.Queued)]
    [InlineData("confirmed", ConfirmationLetterStatus.NotRequired)]
    [InlineData("limit", ConfirmationLetterStatus.LimitExceeded)]
    [InlineData("queue-unavailable", ConfirmationLetterStatus.Unavailable)]
    public async Task SendConfirmation_ReturnsStatus(string scenario, ConfirmationLetterStatus expected)
    {
        // Arrange
        await RegisterAsync();
        Guid userId = (await FindUserAsync(USER_NAME)).Id;

        switch (scenario)
        {
            case "confirmed":
                await ConfirmEmailAsync();
                break;
            case "limit":
                await SendConfirmationAsync(userId);
                break;
            case "queue-unavailable":
                _fixture.MailQueue.IsUnavailable = true;
                break;
        }

        // Act
        ConfirmationLetterStatus status = await SendConfirmationAsync(userId);

        // Assert
        Assert.Equal(expected, status);
    }

    /*
     * Этот тест проверяет, кому отправляется письмо для восстановления пароля.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("confirmed", EMAIL, 1)]
    [InlineData("confirmed", " ALICE@example.test ", 1)]
    [InlineData("confirmed", "unknown@example.test", 0)]
    [InlineData("unconfirmed", EMAIL, 0)]
    [InlineData("blocked", EMAIL, 0)]
    public async Task RequestRecovery_SendsLetterOnlyToConfirmedUser(string scenario, string email, int expectedLetters)
    {
        // Arrange
        await PrepareUserAsync(scenario);

        // Act
        await RequestRecoveryAsync(email);

        // Assert
        Assert.Equal(expectedLetters, _fixture.MailQueue.Letters.Count(IsRecoveryLetter));
    }

    /*
     * Этот тест проверяет, что ответ одинаков для любого адреса.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("confirmed", EMAIL)]
    [InlineData("confirmed", "unknown@example.test")]
    [InlineData("unconfirmed", EMAIL)]
    [InlineData("blocked", EMAIL)]
    public async Task RequestRecovery_ReturnsSameAnswer(string scenario, string email)
    {
        // Arrange
        await PrepareUserAsync(scenario);

        // Act
        bool isAccepted = await RequestRecoveryAsync(email);

        // Assert
        Assert.True(isAccepted);
    }

    /*
     * Этот тест проверяет, что число писем одному пользователю ограничено.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RequestRecovery_LimitsLettersPerUser()
    {
        // Arrange
        await PrepareUserAsync("confirmed");

        // Act
        for (int index = 0; index <= IdentityServicesFixture.LETTER_LIMIT; index++)
        {
            await RequestRecoveryAsync(EMAIL, $"203.0.113.{index}");
        }

        // Assert
        Assert.Equal(IdentityServicesFixture.LETTER_LIMIT, _fixture.MailQueue.Letters.Count(IsRecoveryLetter));
    }

    /*
     * Этот тест проверяет, что после исчерпания лимита запросы с того же адреса отклоняются, а с другого проходят.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("203.0.113.7", false)]
    [InlineData("203.0.113.8", true)]
    public async Task RequestRecovery_LimitsRequestsPerAddress(string address, bool expected)
    {
        // Arrange
        int limit = new AccountMailOptions().AddressPermitLimit;
        for (int index = 0; index < limit; index++)
        {
            await RequestRecoveryAsync("unknown@example.test");
        }

        // Act
        bool isAccepted = await RequestRecoveryAsync("unknown@example.test", address);

        // Assert
        Assert.Equal(expected, isAccepted);
    }

    /*
     * Этот тест проверяет, что после восстановления подходит новый пароль, даже если вход был временно заблокирован.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(NEW_PASSWORD, true)]
    [InlineData(IdentityServicesFixture.PASSWORD, false)]
    public async Task Reset_ReplacesPassword_WhenUserIsLockedOut(string password, bool expected)
    {
        // Arrange
        await PrepareUserAsync("confirmed");
        for (int index = 0; index < IdentityServicesFixture.MAX_FAILED_ATTEMPTS; index++)
        {
            await SignInAsync("wrong");
        }

        await RequestRecoveryAsync(EMAIL);
        (Guid userId, string code) = CapturingMailQueue.ReadLink(_fixture.MailQueue.Letters.Last());
        await ResetAsync(userId, code);

        // Act
        SignInOperationResult<Guid> result = await SignInAsync(password);

        // Assert
        Assert.Equal(expected, result.IsSuccess);
    }

    /*
     * Этот тест проверяет, что ссылка для восстановления действует один раз и перестаёт действовать при блокировке.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("used")]
    [InlineData("blocked")]
    [InlineData("damaged")]
    public async Task Reset_ReturnsSameReason_WhenLinkIsInvalid(string scenario)
    {
        // Arrange
        await PrepareUserAsync("confirmed");
        await RequestRecoveryAsync(EMAIL);
        (Guid userId, string code) = CapturingMailQueue.ReadLink(_fixture.MailQueue.Letters.Last());

        switch (scenario)
        {
            case "used":
                await ResetAsync(userId, code);
                break;
            case "blocked":
                await ChangeUserAsync((manager, user) => manager.BlockAsync(user));
                break;
            default:
                code = "AAAA" + code[4..];
                break;
        }

        // Act
        OperationResult<string> result = await ResetAsync(userId, code);

        // Assert
        Assert.Equal(["Ссылка недействительна или устарела. Запросите новую."], result.Reasons);
    }

    /*
     * Этот тест проверяет, что слабый и текущий пароли отклоняются, а ссылка после этого ещё действует.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("weak")]
    [InlineData(IdentityServicesFixture.PASSWORD)]
    public async Task Reset_KeepsLinkValid_WhenPasswordIsRejected(string rejectedPassword)
    {
        // Arrange
        await PrepareUserAsync("confirmed");
        await RequestRecoveryAsync(EMAIL);
        (Guid userId, string code) = CapturingMailQueue.ReadLink(_fixture.MailQueue.Letters.Last());
        await ResetAsync(userId, code, rejectedPassword);

        // Act
        OperationResult<string> result = await ResetAsync(userId, code);

        // Assert
        Assert.True(result.IsSuccess);
    }

    /*
     * Этот тест проверяет причину отказа, если новый пароль совпадает с текущим.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Reset_ReturnsReason_WhenPasswordIsCurrent()
    {
        // Arrange
        await PrepareUserAsync("confirmed");
        await RequestRecoveryAsync(EMAIL);
        (Guid userId, string code) = CapturingMailQueue.ReadLink(_fixture.MailQueue.Letters.Last());

        // Act
        OperationResult<string> result = await ResetAsync(userId, code, IdentityServicesFixture.PASSWORD);

        // Assert
        Assert.Equal(["Новый пароль должен отличаться от текущего."], result.IsSuccess ? [] : result.Reasons);
    }

    private static bool IsRecoveryLetter(MailLetter letter)
    {
        return letter.TextBody.Contains("/reset-password?");
    }

    private async Task PrepareUserAsync(string scenario)
    {
        await RegisterAsync();

        if (scenario != "unconfirmed")
        {
            await ConfirmEmailAsync();
        }

        if (scenario == "blocked")
        {
            await ChangeUserAsync((manager, user) => manager.BlockAsync(user));
        }
    }

    private Task<OperationResult<string>> RegisterAsync(string userName = USER_NAME)
    {
        return _fixture.ExecuteAsync((ISelfRegistrationService service) => service.RegisterAsync(
            userName,
            $"{userName}@example.test",
            IdentityServicesFixture.PASSWORD,
            clientAddress: null,
            TestContext.Current.CancellationToken));
    }

    private Task<bool> RequestRecoveryAsync(string email, string address = "203.0.113.7")
    {
        return _fixture.ExecuteAsync((IPasswordRecoveryService service) =>
            service.RequestAsync(email, IPAddress.Parse(address), TestContext.Current.CancellationToken));
    }

    private Task<OperationResult<string>> ResetAsync(Guid userId, string code, string password = NEW_PASSWORD)
    {
        return _fixture.ExecuteAsync((IPasswordRecoveryService service) =>
            service.ResetAsync(userId, code, password, TestContext.Current.CancellationToken));
    }

    private Task<ConfirmationLetterStatus> SendConfirmationAsync(Guid userId)
    {
        return _fixture.ExecuteAsync((IEmailConfirmationService service) =>
            service.SendAsync(userId, TestContext.Current.CancellationToken));
    }

    private Task<SignInOperationResult<Guid>> SignInAsync(string password)
    {
        return _fixture.ExecuteAsync((ISignService service) =>
            service.ValidateCredentialsAsync(USER_NAME, password, rememberMe: false, TestContext.Current.CancellationToken));
    }

    private Task<IdentityResult> ConfirmEmailAsync()
    {
        return ChangeUserAsync(async (manager, user) =>
            await manager.ConfirmEmailAsync(user, await manager.GenerateEmailConfirmationTokenAsync(user)));
    }

    private Task<IdentityUserEntity> FindUserAsync(string userName)
    {
        return _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) => (await manager.FindByNameAsync(userName))!);
    }

    private Task<IdentityResult> ChangeUserAsync(Func<UserManager<IdentityUserEntity>, IdentityUserEntity, Task<IdentityResult>> change)
    {
        return _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
            await change(manager, (await manager.FindByNameAsync(USER_NAME))!));
    }
}
