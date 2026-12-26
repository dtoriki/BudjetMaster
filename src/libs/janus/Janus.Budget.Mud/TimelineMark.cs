using Janus.Budget.Contracts;

namespace Janus.Budget.Mud;

/*
 * Подпись крупной операции на графике остатков. Второстепенная подпись на узком экране не выводится.
 */
internal sealed record TimelineMark(OperationDetails Operation, bool IsMinor)
{
    private const int MARKS_PER_SIDE = 2;
    private const int NEAREST_DAY = 2;
    private const int FARTHEST_DAY = 11;
    private const int MIN_DAYS_BETWEEN = 3;

    public static TimelineMark[] Create(IReadOnlyList<OperationDetails> operations, DateOnly today)
    {
        return [.. SelectSide(operations, today, -1), .. SelectSide(operations, today, 1)];
    }

    // Рядом с краями и сегодняшним днём подпись обрезалась бы или закрыла отметку «Сегодня».
    private static IEnumerable<TimelineMark> SelectSide(IReadOnlyList<OperationDetails> operations, DateOnly today, int side)
    {
        IEnumerable<OperationDetails> candidates = operations
            .Where(operation => operation.Kind != OperationKind.Transfer
                && side * GetDay(operation, today) is >= NEAREST_DAY and <= FARTHEST_DAY)
            .OrderByDescending(operation => operation.Amount);

        List<OperationDetails> selected = [];
        foreach (OperationDetails candidate in candidates)
        {
            if (selected.Count < MARKS_PER_SIDE
                && selected.All(mark => Math.Abs(GetDay(mark, today) - GetDay(candidate, today)) >= MIN_DAYS_BETWEEN))
            {
                selected.Add(candidate);
            }
        }

        return selected.Select((operation, index) => new TimelineMark(operation, index > 0));
    }

    private static int GetDay(OperationDetails operation, DateOnly today)
    {
        return operation.Date.DayNumber - today.DayNumber;
    }
}
