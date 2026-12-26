/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются остатки и отчёты API бюджета.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Остаток счёта учитывает доходы, расходы и обе стороны перевода.
 * 2. Плановый платёж входит в остаток только с наступлением его даты.
 * 3. Отчёт о движении денег складывает категории и не считает переводы.
 * 4. Остатки по дням, порядок и число операций.
 */

using System.Globalization;
using Janus.Budget.Contracts;

namespace Janus.Api.Tests;

public partial class BudgetReportsTests
{
    private static readonly DateOnly _today = new(2026, 12, 20);

    /*
     * Этот тест проверяет остатки двух счетов: на 1000 ₽ пришло 500 ₽, ушло 200 ₽ и переведено 300 ₽ на второй счёт.
     * Расход в 50 ₽ запланирован на завтра.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("2026-12-20", "Карта", 1000)]
    [InlineData("2026-12-21", "Карта", 950)]
    [InlineData("2026-12-20", "Наличные", 300)]
    public async Task GetAccounts_ReturnsBalance_OnRequestedDay(string on, string accountName, int expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        await FillAsync(api, cancellationToken);

        // Act
        AccountDetails[] accounts = await api.GetAsync<AccountDetails[]>($"/api/accounts?on={on}", cancellationToken);

        // Assert
        Assert.Equal(expected, accounts.Single(account => account.Name == accountName).Balance);
    }

    /*
     * Этот тест проверяет, что перевод между своими счетами не попадает ни в доходы, ни в расходы.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task GetFlow_ReturnsCategoryTotals_WithoutTransfers()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        await FillAsync(api, cancellationToken);

        // Act
        FlowReport report = await api.GetAsync<FlowReport>("/api/reports/flow?from=2026-12-01&to=2026-12-20", cancellationToken);

        // Assert
        Assert.Equal(
            "Зарплата=500|Продукты=150,Кафе=50|1300|2026-12-20",
            string.Join('|', Format(report.Income), Format(report.Expenses), Format(report.ClosingBalance), report.FirstOperationOn?.ToString("yyyy-MM-dd")));
    }

    /*
     * Этот тест проверяет остаток в конце каждого дня: до операций, в день операций и в день планового платежа.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task GetBalance_ReturnsEveryDay_IncludingPlanned()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        await FillAsync(api, cancellationToken);

        // Act
        DailyBalance[] balances = await api.GetAsync<DailyBalance[]>(
            "/api/reports/balance?from=2026-12-19&to=2026-12-22", cancellationToken);

        // Assert
        Assert.Equal("1000,1300,1250,1250", string.Join(',', balances.Select(balance => Format(balance.Balance))));
    }

    /*
     * Этот тест проверяет, что операции приходят в запрошенном порядке и не больше указанного числа.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("true", "Зарплата")]
    [InlineData("false", "Связь")]
    public async Task GetOperations_ReturnsLimitedNumber_InRequestedOrder(string oldestFirst, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);
        await FillAsync(api, cancellationToken);

        // Act
        OperationDetails[] operations = await api.GetAsync<OperationDetails[]>(
            $"/api/operations?from=2026-12-01&to=2026-12-31&limit=1&oldestFirst={oldestFirst}", cancellationToken);

        // Assert
        Assert.Equal(expected, string.Join(',', operations.Select(operation => operation.Category)));
    }

    /*
     * Этот тест проверяет, что перевёрнутый или слишком длинный период отклоняется.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("/api/reports/flow?from=2026-12-02&to=2026-12-01")]
    [InlineData("/api/reports/balance?from=2026-12-02&to=2026-12-01")]
    [InlineData("/api/reports/balance?from=2025-01-01&to=2026-12-01")]
    [InlineData("/api/accounts")]
    public async Task GetReport_ReturnsBadRequest_WhenPeriodIsInvalid(string uri)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ApiFixture api = await ApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(HttpMethod.Get, uri, cancellationToken);

        // Assert
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task FillAsync(ApiFixture api, CancellationToken cancellationToken)
    {
        Guid card = await api.CreateAccountAsync("Карта", 1000m, cancellationToken);
        Guid cash = await api.CreateAccountAsync("Наличные", 0m, cancellationToken);

        SaveOperationRequest[] operations =
        [
            new() { Kind = OperationKind.Income, Date = _today, Amount = 500m, AccountId = card, Category = "Зарплата" },
            new() { Kind = OperationKind.Expense, Date = _today, Amount = 100m, AccountId = card, Category = "Продукты" },
            new() { Kind = OperationKind.Expense, Date = _today, Amount = 50m, AccountId = card, Category = "Продукты" },
            new() { Kind = OperationKind.Expense, Date = _today, Amount = 50m, AccountId = card, Category = "Кафе" },
            new() { Kind = OperationKind.Transfer, Date = _today, Amount = 300m, AccountId = card, TargetAccountId = cash },
            new() { Kind = OperationKind.Expense, Date = _today.AddDays(1), Amount = 50m, AccountId = card, Category = "Связь" },
        ];

        foreach (SaveOperationRequest operation in operations)
        {
            await api.CreateOperationAsync(operation, cancellationToken);
        }
    }

    private static string Format(IReadOnlyList<CategoryTotal> totals)
    {
        return string.Join(',', totals.Select(total => $"{total.Category}={Format(total.Amount)}"));
    }

    private static string Format(decimal amount)
    {
        return amount.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
