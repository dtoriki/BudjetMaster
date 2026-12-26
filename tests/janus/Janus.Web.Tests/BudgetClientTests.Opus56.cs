/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс BudgetClient.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Адреса запросов и язык, на котором API называет причину отказа.
 * 2. Результат записи: успех, отказ с причиной и ошибка без причины.
 * 3. Категория по коду MCC: найденная и отсутствующая.
 */

using System.Globalization;
using System.Net;
using System.Text;
using Janus.Budget.Contracts;
using Janus.Web.Services;

namespace Janus.Web.Tests;

public partial class BudgetClientTests
{
    private static readonly Guid _id = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private HttpRequestMessage? _request;

    /*
     * Этот тест проверяет адрес запроса операций: даты не зависят от языка страницы.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task GetOperationsAsync_SendsDates_InInvariantFormat()
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru");
        BudgetClient client = CreateClient(HttpStatusCode.OK, "[]", "application/json");

        // Act
        await client.GetOperationsAsync(DateOnly.MinValue, new DateOnly(2026, 12, 26), oldestFirst: true, TestContext.Current.CancellationToken)
            .ToArrayAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("/api/operations?from=0001-01-01&to=2026-12-26&oldestFirst=true", _request?.RequestUri?.PathAndQuery);
    }

    /*
     * Этот тест проверяет, что пустой ответ API означает отсутствие категории для кода MCC.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(HttpStatusCode.OK, """{"id":"11111111-1111-1111-1111-111111111111","kind":0,"name":"Кафе"}""", "Кафе")]
    [InlineData(HttpStatusCode.NoContent, "", null)]
    public async Task FindCategoryByMccAsync_ReturnsCategory_IfFound(HttpStatusCode status, string body, string? expected)
    {
        // Arrange
        BudgetClient client = CreateClient(status, body, "application/json");

        // Act
        CategoryDetails? category = await client.FindCategoryByMccAsync(OperationKind.Expense, "5812", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, category?.Name);
    }

    /*
     * Этот тест проверяет, что новая запись создаётся, а существующая изменяется по своему адресу.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(false, "POST /api/accounts")]
    [InlineData(true, "PUT /api/accounts/11111111-1111-1111-1111-111111111111")]
    public async Task SaveAccountAsync_ChoosesRequest(bool isExisting, string expected)
    {
        // Arrange
        BudgetClient client = CreateClient(HttpStatusCode.NoContent);

        // Act
        await client.SaveAccountAsync(isExisting ? _id : null, new SaveAccountRequest() { Name = "Карта" });

        // Assert
        Assert.Equal(expected, $"{_request?.Method} {_request?.RequestUri?.PathAndQuery}");
    }

    /*
     * Этот тест проверяет, что причина отказа запрашивается на языке страницы.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task SaveAccountAsync_SendsPageLanguage()
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        BudgetClient client = CreateClient(HttpStatusCode.NoContent);

        // Act
        await client.SaveAccountAsync(null, new SaveAccountRequest() { Name = "Карта" });

        // Assert
        Assert.Equal("en", _request?.Headers.AcceptLanguage.ToString());
    }

    /*
     * Этот тест проверяет, что причина отказа от API доходит до страницы.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task DeleteAccountAsync_ReturnsReason_WhenApiRefuses()
    {
        // Arrange
        BudgetClient client = CreateClient(HttpStatusCode.Conflict, """{"detail":"Есть операции"}""", "application/problem+json");

        // Act
        string? failure = await client.DeleteAccountAsync(_id);

        // Assert
        Assert.Equal("Есть операции", failure);
    }

    /*
     * Этот тест проверяет, что удаление уже удалённой операции считается успехом.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task DeleteOperationAsync_ReturnsNull_WhenOperationIsAlreadyDeleted()
    {
        // Arrange
        BudgetClient client = CreateClient(HttpStatusCode.NotFound);

        // Act
        string? failure = await client.DeleteOperationAsync(_id);

        // Assert
        Assert.Null(failure);
    }

    /*
     * Этот тест проверяет, что ошибка сервера без причины не выглядит как успех.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task DeleteOperationAsync_Throws_WhenReasonIsUnknown()
    {
        // Arrange
        BudgetClient client = CreateClient(HttpStatusCode.BadGateway);

        // Act
        Task<string?> action = client.DeleteOperationAsync(_id);

        // Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => action);
    }

    private BudgetClient CreateClient(HttpStatusCode status, string body = "", string mediaType = "text/plain")
    {
        StubHandler handler = new(request =>
        {
            _request = request;

            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        });

        return new BudgetClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test") });
    }

    // Отвечает вместо API.
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(respond(request));
        }
    }
}
