using Janus.Budget.Contracts;

namespace Janus.Budget.Mud;

/*
 * Вертикальная шкала графика остатков. Ноль на ней есть всегда, границы и деления — круглые числа.
 */
internal sealed record TimelineScale(decimal Min, decimal Max, IReadOnlyList<decimal> Ticks)
{
    private const decimal EMPTY_MAX = 1000m;
    private static readonly decimal[] _stepFactors = [1m, 2m, 2.5m, 5m, 10m];

    public static TimelineScale Create(IReadOnlyList<DailyBalance> balances)
    {
        decimal lowest = Math.Min(0m, balances.Min(balance => balance.Balance));
        decimal highest = Math.Max(0m, balances.Max(balance => balance.Balance));
        decimal step = GetStep(highest > lowest ? highest - lowest : EMPTY_MAX);
        decimal min = Math.Floor(lowest / step) * step;
        decimal max = highest > lowest ? Math.Ceiling(highest / step) * step : EMPTY_MAX;
        decimal[] ticks = Enumerable.Range(0, (int)((max - min) / step) + 1)
            .Select(index => min + (index * step))
            .ToArray();

        return new TimelineScale(min, max, ticks);
    }

    // Доля высоты от верха шкалы: 0 — наибольшее значение, 1 — наименьшее.
    public decimal GetOffset(decimal value)
    {
        return (Max - value) / (Max - Min);
    }

    // Делений получается от двух до четырёх: больше не нужно, точные суммы есть в подсказке и списках.
    private static decimal GetStep(decimal range)
    {
        decimal rough = range / 2;
        decimal power = 1m;
        while (power * 10 <= rough)
        {
            power *= 10;
        }

        return _stepFactors.Select(factor => factor * power).First(step => step >= rough);
    }
}
