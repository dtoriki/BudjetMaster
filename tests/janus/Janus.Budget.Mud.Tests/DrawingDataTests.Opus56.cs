/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс FlowLanes, TimelineScale и TimelineMark.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Категории, которые не помещаются на рисунке, складываются в одну линию.
 * 2. Шкала остатков включает ноль и состоит из круглых чисел.
 * 3. Подписаны самые крупные операции, которые не мешают друг другу.
 */

using System.Globalization;
using Janus.Budget.Contracts;

namespace Janus.Budget.Mud.Tests;

public partial class DrawingDataTests
{
    private static readonly DateOnly _today = new(2026, 12, 26);

    /*
     * Этот тест проверяет порядок категорий: от большей к меньшей, сумма мелких в конце, не больше шести.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("a=1,b=3", "b=3,a=1")]
    [InlineData("a=6,b=5,c=4,d=3,e=2,f=1", "a=6,b=5,c=4,d=3,e=2,f=1")]
    [InlineData("a=7,b=6,c=5,d=4,e=3,f=2,g=1", "a=7,b=6,c=5,d=4,e=3,rest=3")]
    public void CreateLanes_ReturnsOrderedCategories(string source, string expected)
    {
        // Arrange
        CategoryTotal[] totals = source.Split(',')
            .Select(pair => pair.Split('='))
            .Select(pair => new CategoryTotal(pair[0], decimal.Parse(pair[1], CultureInfo.InvariantCulture)))
            .ToArray();

        // Act
        FlowLane[] lanes = FlowLanes.Create(totals);

        // Assert
        Assert.Equal(expected, string.Join(',', lanes.Select(lane => $"{(lane.IsRest ? "rest" : lane.Category)}={lane.Amount}")));
    }

    /*
     * Этот тест проверяет деления шкалы для обычных, отрицательных и нулевых остатков.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(80000, 190000, "0;100000;200000")]
    [InlineData(-3000, 12000, "-10000;0;10000;20000")]
    [InlineData(-900, -100, "-1000;-500;0")]
    [InlineData(0, 0, "0;500;1000")]
    public void CreateScale_ReturnsRoundTicks_WithZero(int lowest, int highest, string expected)
    {
        // Arrange
        DailyBalance[] balances = [new DailyBalance(_today, lowest), new DailyBalance(_today.AddDays(1), highest)];

        // Act
        TimelineScale scale = TimelineScale.Create(balances);

        // Assert
        Assert.Equal(expected, string.Join(';', scale.Ticks.Select(tick => tick.ToString("0.##", CultureInfo.InvariantCulture))));
    }

    /*
     * Этот тест проверяет, какие операции подписаны на графике: переводы, сегодняшние, крайние
     * и соседние с более крупной операцией дни пропускаются.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void CreateMarks_ReturnsLargestDistantOperations()
    {
        // Arrange
        OperationDetails[] operations =
        [
            CreateOperation(-13, 900, OperationKind.Income),
            CreateOperation(-8, 500, OperationKind.Income),
            CreateOperation(-7, 400, OperationKind.Expense),
            CreateOperation(-3, 100, OperationKind.Expense),
            CreateOperation(0, 800, OperationKind.Expense),
            CreateOperation(5, 700, OperationKind.Transfer),
            CreateOperation(8, 300, OperationKind.Expense),
        ];

        // Act
        TimelineMark[] marks = TimelineMark.Create(operations, _today);

        // Assert
        Assert.Equal("500 main,100 minor,300 main", string.Join(',', marks.Select(mark => $"{mark.Operation.Amount} {(mark.IsMinor ? "minor" : "main")}")));
    }

    private static OperationDetails CreateOperation(int day, decimal amount, OperationKind kind)
    {
        return new OperationDetails(Guid.NewGuid(), kind, _today.AddDays(day), amount, Guid.Empty, null, null, null, null);
    }
}
