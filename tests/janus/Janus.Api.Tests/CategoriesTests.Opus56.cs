/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются категории пользователя в API бюджета.
 *
 * Тесты покрывают следующие аспекты:
 * 1. У нового пользователя категорий нет, вписанная в операцию категория создаётся один раз.
 * 2. Повторное название, пустое название и вид «перевод» отклоняются.
 * 3. Переименование меняет категорию прежних операций, удаление оставляет операции без неё.
 * 4. Чужую категорию нельзя изменить или удалить.
 */

using System.Net;
using Janus.Budget.Contracts;

namespace Janus.Api.Tests;

public partial class CategoriesTests
{
    private const string OPERATIONS_URI = "/api/operations?from=2026-12-01&to=2026-12-31";

    private static readonly DateOnly _today = new(2026, 12, 20);

    /*
     * Этот тест проверяет, что готовых категорий у пользователя нет.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task GetCategories_ReturnsNothing_ForNewUser()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);

        // Act
        CategoryDetails[] categories = await api.GetAsync<CategoryDetails[]>("/api/categories", cancellationToken);

        // Assert
        Assert.Empty(categories);
    }

    /*
     * Этот тест проверяет, что категория, вписанная в операцию, создаётся один раз независимо от регистра и пробелов,
     * а расходы и доходы с одинаковым названием получают разные категории.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task CreateOperation_CreatesCategory_OnlyOnce()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid accountId = await api.CreateAccountAsync("Карта", 0m, cancellationToken);

        // Act
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Expense, " Подарки "), cancellationToken);
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Expense, "подарки"), cancellationToken);
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Income, "Подарки"), cancellationToken);
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Income, " "), cancellationToken);

        // Assert
        CategoryDetails[] categories = await api.GetAsync<CategoryDetails[]>("/api/categories", cancellationToken);
        Assert.Equal(
            ["Expense Подарки", "Income Подарки"],
            categories.Select(category => $"{category.Kind} {category.Name}").Order());
    }

    /*
     * Этот тест проверяет ответ на создание категории рядом с существующей категорией расходов «Кафе».
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(OperationKind.Expense, "Продукты", HttpStatusCode.OK)]
    [InlineData(OperationKind.Income, "Кафе", HttpStatusCode.OK)]
    [InlineData(OperationKind.Expense, "кафе ", HttpStatusCode.Conflict)]
    [InlineData(OperationKind.Expense, " ", HttpStatusCode.BadRequest)]
    [InlineData(OperationKind.Transfer, "Продукты", HttpStatusCode.BadRequest)]
    public async Task CreateCategory_ReturnsStatus_DependingOnData(OperationKind kind, string name, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        await api.CreateCategoryAsync(OperationKind.Expense, "Кафе", cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            HttpMethod.Post, "/api/categories", cancellationToken, new SaveCategoryRequest() { Kind = kind, Name = name });

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    /*
     * Этот тест проверяет ответ на переименование категории «Кафе», рядом с которой есть «Продукты».
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(OperationKind.Expense, "КАФЕ", HttpStatusCode.NoContent)]
    [InlineData(OperationKind.Expense, "продукты", HttpStatusCode.Conflict)]
    [InlineData(OperationKind.Income, "Обеды", HttpStatusCode.NotFound)]
    public async Task UpdateCategory_ReturnsStatus_DependingOnData(OperationKind kind, string name, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid categoryId = await api.CreateCategoryAsync(OperationKind.Expense, "Кафе", cancellationToken);
        await api.CreateCategoryAsync(OperationKind.Expense, "Продукты", cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            HttpMethod.Put, $"/api/categories/{categoryId}", cancellationToken, new SaveCategoryRequest() { Kind = kind, Name = name });

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    /*
     * Этот тест проверяет категорию прежней операции после переименования и после удаления категории.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("PUT", "Обеды")]
    [InlineData("DELETE", null)]
    public async Task ChangeCategory_IsVisible_InExistingOperation(string method, string? expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid accountId = await api.CreateAccountAsync("Карта", 0m, cancellationToken);
        Guid categoryId = await api.CreateCategoryAsync(OperationKind.Expense, "Кафе", cancellationToken);
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Expense, "Кафе"), cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            new HttpMethod(method), $"/api/categories/{categoryId}", cancellationToken, new SaveCategoryRequest() { Name = "Обеды" });

        // Assert
        OperationDetails[] operations = await api.GetAsync<OperationDetails[]>(OPERATIONS_URI, cancellationToken);
        Assert.Equal([expected], operations.Select(operation => operation.Category));
    }

    /*
     * Этот тест проверяет, что расходы без категории собраны в отчёте отдельной строкой.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task GetFlow_ReturnsSeparateTotal_ForOperationsWithoutCategory()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid accountId = await api.CreateAccountAsync("Карта", 0m, cancellationToken);
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Expense, "Кафе"), cancellationToken);
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Expense, null), cancellationToken);
        await api.CreateOperationAsync(CreateOperation(accountId, OperationKind.Expense, null), cancellationToken);

        // Act
        FlowReport report = await api.GetAsync<FlowReport>("/api/reports/flow?from=2026-12-01&to=2026-12-31", cancellationToken);

        // Assert
        Assert.Equal([new CategoryTotal(null, 10m), new CategoryTotal("Кафе", 5m)], report.Expenses);
    }

    /*
     * Этот тест проверяет, что чужая категория для пользователя не существует.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task ChangeCategory_ReturnsNotFound_ForOtherUser(string method)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        Guid categoryId = await api.CreateCategoryAsync(OperationKind.Expense, "Кафе", cancellationToken, Guid.NewGuid());

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            new HttpMethod(method), $"/api/categories/{categoryId}", cancellationToken, new SaveCategoryRequest() { Name = "Обеды" });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static SaveOperationRequest CreateOperation(Guid accountId, OperationKind kind, string? category)
    {
        return new SaveOperationRequest() { Kind = kind, Date = _today, Amount = 5m, AccountId = accountId, Category = category };
    }
}
