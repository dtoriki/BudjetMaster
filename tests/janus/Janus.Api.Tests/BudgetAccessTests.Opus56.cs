/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются доступ к API бюджета и проверка данных.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Токен без нужной области доступа, для другого API или без пользователя не принимается.
 * 2. Чужие счета и операции не видны, их нельзя изменить, удалить или использовать.
 * 3. Неверные данные отклоняются с причиной на языке запроса.
 * 4. Счёт с операциями не удаляется, пустой — удаляется.
 */

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Janus.Budget.Contracts;
using Janus.Identity.Data;

namespace Janus.Api.Tests;

public partial class BudgetAccessTests
{
    private const string SALARY = "Зарплата";
    private const string GROCERIES = "Продукты";

    private static readonly DateOnly _today = new(2026, 12, 20);

    /*
     * Этот тест проверяет ответ на запрос без токена и с неподходящими токенами.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(null, JanusScopes.BUDGET_API, ApiFixture.AUDIENCE, HttpStatusCode.Unauthorized)]
    [InlineData("b6f1a2b4-0f0e-4a51-9a52-0c5d2f6f7a11", JanusScopes.BUDGET_API, "other-api", HttpStatusCode.Unauthorized)]
    [InlineData("b6f1a2b4-0f0e-4a51-9a52-0c5d2f6f7a11", JanusScopes.AUTH_API, ApiFixture.AUDIENCE, HttpStatusCode.Forbidden)]
    [InlineData("some-client", JanusScopes.BUDGET_API, ApiFixture.AUDIENCE, HttpStatusCode.Forbidden)]
    [InlineData("b6f1a2b4-0f0e-4a51-9a52-0c5d2f6f7a11", JanusScopes.BUDGET_API, ApiFixture.AUDIENCE, HttpStatusCode.OK)]
    public async Task GetAccounts_ReturnsStatus_DependingOnToken(string? subject, string scope, string audience, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        string? token = subject is null ? null : api.CreateToken(subject, scope, audience);

        // Act
        using HttpResponseMessage response = await api.SendAsync(HttpMethod.Get, "/api/accounts?on=2026-12-20", token, cancellationToken);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что в списках и отчётах нет данных другого пользователя.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("/api/accounts?on=2026-12-20", "[]")]
    [InlineData("/api/operations?from=2026-12-01&to=2026-12-31", "[]")]
    [InlineData("/api/categories", "[]")]
    [InlineData("/api/reports/flow?from=2026-12-01&to=2026-12-31", """{"income":[],"expenses":[],"closingBalance":0.0,"firstOperationOn":null}""")]
    [InlineData("/api/reports/balance?from=2026-12-20&to=2026-12-20", """[{"date":"2026-12-20","balance":0.0}]""")]
    public async Task Get_ReturnsNothing_AboutOtherUser(string uri, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        await CreateForeignOperationAsync(api, cancellationToken);

        // Act
        JsonElement actual = await api.GetAsync<JsonElement>(uri, cancellationToken);

        // Assert
        Assert.True(JsonElement.DeepEquals(JsonElement.Parse(expected), actual), actual.GetRawText());
    }

    /*
     * Этот тест проверяет, что чужие счёт и операция для пользователя не существуют.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("PUT", "accounts")]
    [InlineData("DELETE", "accounts")]
    [InlineData("PUT", "operations")]
    [InlineData("DELETE", "operations")]
    public async Task Change_ReturnsNotFound_ForOtherUser(string method, string resource)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        (Guid accountId, Guid operationId) = await CreateForeignOperationAsync(api, cancellationToken);
        Guid ownAccountId = await api.CreateAccountAsync("Своя карта", 0m, cancellationToken);
        bool isAccount = resource == "accounts";
        object body = isAccount ? new SaveAccountRequest() { Name = "Карта" } : CreateExpense(ownAccountId);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            new HttpMethod(method), $"/api/{resource}/{(isAccount ? accountId : operationId)}", cancellationToken, body);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что операцию нельзя записать на чужой счёт.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task CreateOperation_ReturnsBadRequest_WhenAccountBelongsToOtherUser()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        (Guid accountId, _) = await CreateForeignOperationAsync(api, cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            HttpMethod.Post, "/api/operations", cancellationToken, CreateExpense(accountId));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /*
     * Этот тест проверяет отказ для операции с неверными суммой, категорией или вторым счётом.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(OperationKind.Expense, "0", GROCERIES, false)]
    [InlineData(OperationKind.Expense, "-5", GROCERIES, false)]
    [InlineData(OperationKind.Expense, "1.234", GROCERIES, false)]
    [InlineData(OperationKind.Expense, "1000000000", GROCERIES, false)]
    [InlineData(OperationKind.Income, "5", SALARY, true)]
    [InlineData(OperationKind.Transfer, "5", null, false)]
    [InlineData(OperationKind.Transfer, "5", null, true)]
    [InlineData(OperationKind.Transfer, "5", GROCERIES, false)]
    public async Task CreateOperation_ReturnsBadRequest_WhenDataIsInvalid(OperationKind kind, string amount, string? category, bool sameTarget)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid accountId = await api.CreateAccountAsync("Карта", 0m, cancellationToken);
        SaveOperationRequest request = new()
        {
            Kind = kind,
            Date = _today,
            Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture),
            AccountId = accountId,
            TargetAccountId = sameTarget ? accountId : null,
            Category = category,
        };

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(HttpMethod.Post, "/api/operations", cancellationToken, request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что удаляется только счёт без операций.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(false, HttpStatusCode.NoContent)]
    [InlineData(true, HttpStatusCode.Conflict)]
    public async Task DeleteAccount_ReturnsStatus_DependingOnOperations(bool hasOperation, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid accountId = await api.CreateAccountAsync("Карта", 0m, cancellationToken);
        if (hasOperation)
        {
            await api.CreateOperationAsync(CreateExpense(accountId), cancellationToken);
        }

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(HttpMethod.Delete, $"/api/accounts/{accountId}", cancellationToken);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что изменённая операция возвращается с новыми данными.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task UpdateOperation_ReplacesData()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid accountId = await api.CreateAccountAsync("Карта", 0m, cancellationToken);
        Guid operationId = await api.CreateOperationAsync(CreateExpense(accountId), cancellationToken);
        SaveOperationRequest request = new()
        {
            Kind = OperationKind.Income,
            Date = _today,
            Amount = 12.34m,
            AccountId = accountId,
            Category = SALARY,
            Mcc = "6012",
            Title = " Аванс ",
        };

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            HttpMethod.Put, $"/api/operations/{operationId}", cancellationToken, request);

        // Assert
        OperationDetails[] operations = await api.GetAsync<OperationDetails[]>("/api/operations?from=2026-12-01&to=2026-12-31", cancellationToken);
        Assert.Equal(
            [new OperationDetails(operationId, OperationKind.Income, _today, 12.34m, accountId, null, SALARY, "6012", "Аванс")],
            operations);
    }

    /*
     * Этот тест проверяет, что причина отказа приходит на языке из заголовка Accept-Language.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(null, "Укажите сумму до 999 999 999,99 ₽ с точностью до копеек.")]
    [InlineData("en-US", "Enter an amount up to 999,999,999.99 ₽ with at most two decimal places.")]
    public async Task CreateAccount_ReturnsReason_InRequestedLanguage(string? acceptLanguage, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        SaveAccountRequest request = new() { Name = "Карта", OpeningBalance = 0.001m };

        // Act
        using HttpResponseMessage response = await api.SendAsync(
            HttpMethod.Post, "/api/accounts", api.CreateToken(api.UserId.ToString()), cancellationToken, request, acceptLanguage);

        // Assert
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.Equal(expected, problem.GetProperty("detail").GetString());
    }

    private static async Task<(Guid AccountId, Guid OperationId)> CreateForeignOperationAsync(ApiFixture api, CancellationToken cancellationToken)
    {
        Guid stranger = Guid.NewGuid();
        Guid accountId = await api.CreateAccountAsync("Чужая карта", 1000m, cancellationToken, stranger);
        Guid operationId = await api.CreateOperationAsync(CreateExpense(accountId), cancellationToken, stranger);

        return (accountId, operationId);
    }

    private static SaveOperationRequest CreateExpense(Guid accountId)
    {
        return new SaveOperationRequest()
        {
            Kind = OperationKind.Expense,
            Date = _today,
            Amount = 5m,
            AccountId = accountId,
            Category = GROCERIES,
        };
    }
}
