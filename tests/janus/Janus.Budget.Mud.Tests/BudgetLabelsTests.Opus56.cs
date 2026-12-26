/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс BudgetLabels.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Названия периодов и дней на русском и английском языках.
 * 2. Прогноз до ближайшего дохода и без него.
 * 3. Операция без названия подписана категорией, видом перевода или отметкой, что категории нет.
 */

using System.Globalization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Janus.Budget.Mud.Tests;

public partial class BudgetLabelsTests
{
    private static readonly DateOnly _today = new(2026, 12, 26);

    /*
     * Этот тест проверяет название периода в шапке «Потока».
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("ru", BudgetPeriodKind.Day, 0, "Сегодня")]
    [InlineData("ru", BudgetPeriodKind.Day, -2, "24 декабря")]
    [InlineData("en", BudgetPeriodKind.Day, -2, "December 24")]
    [InlineData("ru", BudgetPeriodKind.Month, 0, "Декабрь 2026")]
    [InlineData("ru", BudgetPeriodKind.ThreeMonths, 0, "Октябрь – декабрь 2026")]
    [InlineData("ru", BudgetPeriodKind.ThreeMonths, -4, "Октябрь – декабрь 2025")]
    [InlineData("en", BudgetPeriodKind.SixMonths, 0, "July – December 2026")]
    [InlineData("ru", BudgetPeriodKind.All, 0, "Всё время")]
    public void GetPeriod_ReturnsName(string language, BudgetPeriodKind kind, int shift, string expected)
    {
        // Arrange
        IStringLocalizer localizer = CreateLocalizer(language);

        // Act
        string name = BudgetLabels.GetPeriod(localizer, BudgetPeriod.Create(kind).Shift(shift), _today);

        // Assert
        Assert.Equal(expected, name.Replace('\u00a0', ' '));
    }

    /*
     * Этот тест проверяет день операции: ближайшие дни названы словами, год показан, только если он не текущий.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("ru", "2026-12-27", "завтра")]
    [InlineData("ru", "2026-12-25", "вчера")]
    [InlineData("ru", "2027-01-08", "8 января 2027")]
    [InlineData("en", "2027-01-08", "January 8, 2027")]
    public void GetDay_ReturnsDate(string language, string date, string expected)
    {
        // Arrange
        IStringLocalizer localizer = CreateLocalizer(language);

        // Act
        string day = BudgetLabels.GetDay(localizer, DateOnly.Parse(date, CultureInfo.InvariantCulture), _today);

        // Assert
        Assert.Equal(expected, day.Replace('\u00a0', ' '));
    }

    /*
     * Этот тест проверяет прогноз: остаток сегодня 1000 ₽, через два дня запланирован расход, через пять — доход.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(0, 0, "Добавьте операцию с будущей датой, и здесь появится прогноз.")]
    [InlineData(400, 500, "До поступления 31 декабря денег хватит: меньше всего будет 28 декабря, 600 ₽.")]
    [InlineData(1400, 500, "До поступления 31 декабря не хватит 400 ₽.")]
    [InlineData(400, 0, "За две недели меньше всего будет 28 декабря, 600 ₽.")]
    [InlineData(1400, 0, "28 декабря не хватит 400 ₽: запланированы расходы больше остатка.")]
    [InlineData(0, 500, "До поступления 31 декабря денег хватит: меньше всего будет сегодня, 1 000 ₽.")]
    public void GetForecast_DescribesLowestBalance(int expense, int income, string expected)
    {
        // Arrange
        IStringLocalizer localizer = CreateLocalizer("ru");
        OperationDetails[] planned = new[] { CreateOperation(2, OperationKind.Expense, expense), CreateOperation(5, OperationKind.Income, income) }
            .Where(operation => operation.Amount > 0)
            .ToArray();
        DailyBalance[] balances = Enumerable.Range(0, 15)
            .Select(day => new DailyBalance(_today.AddDays(day), 1000 - (day >= 2 ? expense : 0) + (day >= 5 ? income : 0)))
            .ToArray();

        // Act
        string forecast = BudgetLabels.GetForecast(localizer, balances, planned, _today);

        // Assert
        Assert.Equal(expected, forecast.Replace('\u00a0', ' '));
    }

    /*
     * Этот тест проверяет, чем подписана операция: названием, категорией, видом «перевод» или отметкой «без категории».
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(OperationKind.Expense, "Кафе", "Обед", "Обед")]
    [InlineData(OperationKind.Expense, "Кафе", null, "Кафе")]
    [InlineData(OperationKind.Expense, null, null, "Без категории")]
    [InlineData(OperationKind.Transfer, null, null, "Перевод")]
    public void GetOperation_ReturnsLabel(OperationKind kind, string? category, string? title, string expected)
    {
        // Arrange
        IStringLocalizer localizer = CreateLocalizer("ru");
        OperationDetails operation = new(Guid.NewGuid(), kind, _today, 100m, Guid.Empty, null, category, null, title);

        // Act
        string label = BudgetLabels.GetOperation(localizer, operation);

        // Assert
        Assert.Equal(expected, label);
    }

    private static IStringLocalizer CreateLocalizer(string language)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language);
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;

        return new ServiceCollection()
            .AddLogging()
            .AddLocalization()
            .BuildServiceProvider()
            .GetRequiredService<IStringLocalizer<BudgetMudTexts>>();
    }

    private static OperationDetails CreateOperation(int day, OperationKind kind, decimal amount)
    {
        return new OperationDetails(Guid.NewGuid(), kind, _today.AddDays(day), amount, Guid.Empty, null, null, null, null);
    }
}
