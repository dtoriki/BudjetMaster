/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс BudgetPeriod.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Границы готовых и своих периодов, их сдвиг и обрезка по сегодняшнему дню.
 * 2. Условия, при которых период можно сдвинуть назад и вперёд.
 */

using System.Globalization;

namespace Janus.Budget.Mud.Tests;

public partial class BudgetPeriodTests
{
    private static readonly DateOnly _today = new(2026, 12, 26);

    /*
     * Этот тест проверяет границы готовых периодов: текущих и сдвинутых назад.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(BudgetPeriodKind.Day, 0, "2026-12-26", "2026-12-26")]
    [InlineData(BudgetPeriodKind.Day, -1, "2026-12-25", "2026-12-25")]
    [InlineData(BudgetPeriodKind.Month, 0, "2026-12-01", "2026-12-26")]
    [InlineData(BudgetPeriodKind.Month, -10, "2026-02-01", "2026-02-28")]
    [InlineData(BudgetPeriodKind.ThreeMonths, 0, "2026-10-01", "2026-12-26")]
    [InlineData(BudgetPeriodKind.ThreeMonths, -1, "2026-07-01", "2026-09-30")]
    [InlineData(BudgetPeriodKind.SixMonths, -1, "2026-01-01", "2026-06-30")]
    [InlineData(BudgetPeriodKind.TwelveMonths, -1, "2025-01-01", "2025-12-31")]
    [InlineData(BudgetPeriodKind.All, -1, "0001-01-01", "2026-12-26")]
    public void GetRange_ReturnsBounds_ForPreset(BudgetPeriodKind kind, int shift, string from, string to)
    {
        // Arrange
        BudgetPeriod period = BudgetPeriod.Create(kind).Shift(shift);

        // Act
        (DateOnly From, DateOnly To) range = period.GetRange(_today);

        // Assert
        Assert.Equal((Parse(from), Parse(to)), range);
    }

    /*
     * Этот тест проверяет, что свой период принимает границы в любом порядке, сдвигается на свою длину
     * и не заходит в будущее.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("2026-12-10", "2026-12-19", 0, "2026-12-10", "2026-12-19")]
    [InlineData("2026-12-19", "2026-12-10", 0, "2026-12-10", "2026-12-19")]
    [InlineData("2026-12-10", "2026-12-19", -1, "2026-11-30", "2026-12-09")]
    [InlineData("2026-12-10", "2026-12-19", 1, "2026-12-20", "2026-12-26")]
    public void GetRange_ReturnsBounds_ForCustom(string first, string second, int shift, string from, string to)
    {
        // Arrange
        BudgetPeriod period = BudgetPeriod.CreateCustom(Parse(first), Parse(second)).Shift(shift);

        // Act
        (DateOnly From, DateOnly To) range = period.GetRange(_today);

        // Assert
        Assert.Equal((Parse(from), Parse(to)), range);
    }

    /*
     * Этот тест проверяет, что назад период сдвигается, только если раньше него есть операции.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(BudgetPeriodKind.Month, "2026-11-30", true)]
    [InlineData(BudgetPeriodKind.Month, "2026-12-01", false)]
    [InlineData(BudgetPeriodKind.Month, null, false)]
    [InlineData(BudgetPeriodKind.All, "2026-11-30", false)]
    public void CanMoveBack_DependsOnFirstOperation(BudgetPeriodKind kind, string? firstDay, bool expected)
    {
        // Arrange
        BudgetPeriod period = BudgetPeriod.Create(kind);

        // Act
        bool canMove = period.CanMoveBack(_today, firstDay is null ? null : Parse(firstDay));

        // Assert
        Assert.Equal(expected, canMove);
    }

    /*
     * Этот тест проверяет, что вперёд сдвигается только прошлый период.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(0, false)]
    [InlineData(-1, true)]
    public void CanMoveForward_DependsOnToday(int shift, bool expected)
    {
        // Arrange
        BudgetPeriod period = BudgetPeriod.CurrentMonth.Shift(shift);

        // Act
        bool canMove = period.CanMoveForward(_today);

        // Assert
        Assert.Equal(expected, canMove);
    }

    private static DateOnly Parse(string date)
    {
        return DateOnly.Parse(date, CultureInfo.InvariantCulture);
    }
}
