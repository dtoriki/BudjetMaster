using Janus.Budget.Contracts;

namespace Janus.Budget.Mud;

// Линия рисунка: одна категория либо сумма мелких, для которых места не хватило.
internal sealed record FlowLane(string? Category, decimal Amount, bool IsRest = false);

/*
 * Категории, которые помещаются на рисунке. Мелкие складываются в одну линию, и она всегда последняя.
 */
internal static class FlowLanes
{
    public const int MAX_COUNT = 6;

    public static FlowLane[] Create(IReadOnlyList<CategoryTotal> totals)
    {
        FlowLane[] ordered = totals
            .OrderByDescending(total => total.Amount)
            .Select(total => new FlowLane(total.Category, total.Amount))
            .ToArray();

        if (ordered.Length <= MAX_COUNT)
        {
            return ordered;
        }

        FlowLane rest = new(null, ordered.Skip(MAX_COUNT - 1).Sum(lane => lane.Amount), IsRest: true);

        return [.. ordered.Take(MAX_COUNT - 1), rest];
    }
}
